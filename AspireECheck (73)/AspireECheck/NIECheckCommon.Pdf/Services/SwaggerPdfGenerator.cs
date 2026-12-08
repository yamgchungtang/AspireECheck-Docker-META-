// Ported off Spire.Pdf/Spire.Pdf.Graphics onto twPDF (twSharp.text.pdf) — see ErdGeneratorServiceSingle.cs's
// header for the general rationale and ErdPdfCanvas.cs for the shared top-down-Y drawing wrapper used here.
// This is the largest and most structurally different port in this batch, so the design decisions get their
// own explanation:
//
// 1. DEAD CODE DROPPED: AddDataModels__, AddApiEndpointsByController___, AddParametersTable___, and the old
//    duplicate AddRequestBodyInfo (all double/triple-underscore-suffixed) were confirmed unused (never called
//    from GenerateDetailedPdfAsync, which only calls the plain-named versions) and are not carried over.
//    AddPageNumbers and MeasureTextHeight were likewise declared but never called anywhere — dropped.
//
// 2. TABLE OF CONTENTS — the single biggest redesign. Spire's version worked by reserving a guessed number of
//    blank "placeholder" pages for the TOC up front (AddPlaceholderTableOfContents, `estimatedPages =
//    estimatedLines * 20 / 700`), writing the real content afterward, then going *back* and overwriting those
//    placeholder pages with the final TOC + working links (UpdateTableOfContents) — only possible because
//    Spire's PdfDocument.Pages is a random-access, freely-redrawable collection. twSharp/classic-iText's
//    PdfWriter is forward-only: once you move past a page there is no "page.Canvas.DrawRectangle(white, ...)
//    and redraw" mechanism available, and there's no need to guess a page count in advance either — the
//    TOC's *text* (schema names, controller names, path names, summaries) is fully known from the parsed
//    swagger JSON before any drawing starts, it just needs its *links* to resolve to content that hasn't been
//    drawn yet. Classic iText solves exactly this with named local destinations (PdfContentByte.LocalGoto /
//    LocalDestination, confirmed present in twSharp's PdfContentByte.cs and PdfDocument.cs): a LocalGoto link
//    references a destination *by string name*; the matching LocalDestination call can happen anywhere later
//    in the document (even on the very last page) and is resolved automatically when the file is closed —
//    order doesn't matter, and referencing a name that never gets declared is a harmless no-op link rather
//    than an error (confirmed via PdfDocument.GetLocalGotoAction's lazy-indirect-reference implementation).
//    So the TOC here is written exactly once, in natural document order, right after the cover page, using
//    LocalGoto("schemas"/"ctrl_X"/"endpoint_X|Y", ...) links; DrawDataModelsSection/DrawApiEndpointsSection
//    declare the matching LocalDestination calls when they draw those headers later on. This eliminates the
//    placeholder-page guessing entirely — the TOC now paginates by however many pages it actually needs.
//    The _schemaDestinations/_controllerDestinations/_apiEndpointDestinations/_tocDestination dictionaries
//    Spire's version needed to track PdfDestination objects tied to specific page instances are gone; named
//    destinations need no such bookkeeping.
//
// 3. PER-PAGE HEADER/FOOTER/BACK-TO-TOC-BUTTON/AI-TIP — Spire's AddHeadersFootersAndAssistant looped over
//    every already-finished page (`pdf.Pages[i]`) *after* the whole document was built and drew more content
//    on top of each one. That's the same random-access assumption as above and doesn't work with a
//    forward-only writer either. Ported using twSharp.text.pdf.IPdfPageEvent (SectionPageEvents, nested
//    below), which draws the header/footer/back-button/tip once automatically as each page finishes — same
//    approach already used for ErdGeneratorServiceTableView.cs's and ErdGeneratorServiceCombined.cs's
//    footers. One correction along the way: Spire's per-page section-name/should-show-tip logic
//    (DetermineSectionName, ShouldShowAssistant) *guessed* which section a page belonged to from its index
//    after the fact ("簡估邏輯：根據頁面索引估算章節"/estimated TOC page count, etc.) — and, on inspection, its
//    `i <= 2` skip-decoration check for the cover+TOC pages ran *before* the AI-tip check ever got a chance to
//    fire for the TOC page, so in practice the tip only ever appeared once, on the first Data-Models page.
//    Generating forward-only, this port tracks the actual current section exactly (SectionPageEvents.
//    SectionName / ShowAssistantTip are updated at the precise moment each section starts, immediately after
//    the NewPage() call that begins it — so OnEndPage always sees the state that page truly belonged to) and
//    reproduces that same actually-observed behavior (tip only on the first Data-Models page) deliberately,
//    without needing page-index guesswork.
//
// 4. DROPPED: AddWatermark's DRAFT-mode rotated text was only ever invoked with `isDraft: false` (which
//    returns immediately) — genuinely dead in practice — so it isn't ported, and Save/TranslateTransform/
//    RotateTransform/Restore usage isn't needed anywhere else in this file. PdfLinearGradientBrush header/
//    footer/button backgrounds are simplified to flat colors (ErdPdfCanvas has no gradient-fill primitive);
//    cosmetic-only, consistent with simplifications made elsewhere in this port. Spire.Pdf.License's
//    EnsureLicenseInitialized/LicenseProvider.SetLicenseKey is removed along with the rest of Spire.
//
// 5. Fonts: the four PdfTrueTypeFont sizes (_chineseTitleFont 36 / _chineseHeaderFont 24 / _chineseBodyFont
//    10 / _chineseSmallFont 9) collapse to one BaseFont (_chineseFont) with the size passed explicitly per
//    call, plus _englishFont (Arial) for the HTTP-method badge text, matching this whole porting batch's
//    established approach.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back.

using System.Text.Json;
using System.Text;
using twSharp.text;
using twSharp.text.pdf;
using twService;

namespace NIECheckCommon.Pdf
{
    public class SwaggerPdfGenerator
    {
        private readonly IFontExtra _fontExtra = new FontExtra();
        private readonly BaseFont? _chineseFont;
        private readonly BaseFont? _englishFont;
        // Was hardcoded to "NIBankECheck System" even in NIECheck's own pre-shared copy (a copy/paste leftover
        // from whichever project this file originated in) - now a constructor parameter so each consuming
        // project supplies its own correct name via DI (see Program.cs in each project).
        private readonly string _systemName;

        // 儲存文件資訊供 Header/Footer 使用
        private string _documentTitle = "";
        private string _documentVersion = "";

        public SwaggerPdfGenerator(string systemName = "System")
        {
            _systemName = systemName;
            _chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
            _englishFont = _fontExtra.GetBaseFont("Arial") ?? _chineseFont;
        }

        public async Task<byte[]> GenerateDetailedPdfAsync(string swaggerJsonUrl)
        {
            try
            {
                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
                };
                using var client = new HttpClient(handler);
                client.Timeout = TimeSpan.FromSeconds(30);

                string json = await client.GetStringAsync(swaggerJsonUrl);
                JsonDocument swaggerDoc = JsonDocument.Parse(json);

                _documentTitle = "API Documentation";
                _documentVersion = "1.0";
                if (swaggerDoc.RootElement.TryGetProperty("info", out var info))
                {
                    if (info.TryGetProperty("title", out var titleProp))
                        _documentTitle = titleProp.GetString() ?? _documentTitle;
                    if (info.TryGetProperty("version", out var versionProp))
                        _documentVersion = versionProp.GetString() ?? _documentVersion;
                }

                return BuildDetailedPdf(swaggerDoc);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ PDF 產生失敗: {ex.Message}");
                throw;
            }
        }

        private byte[] BuildDetailedPdf(JsonDocument swaggerDoc)
        {
            float pageWidth = 595, pageHeight = 842; // A4，本檔案全程使用同一頁面大小

            using MemoryStream ms = new MemoryStream();
            Document document = new Document(new Rectangle(pageWidth, pageHeight), 40, 40, 40, 40);
            PdfWriter writer = PdfWriter.GetInstance(document, ms);
            document.AddTitle(_documentTitle);
            document.AddAuthor($"{_systemName} System");
            document.AddSubject("API Reference");
            document.AddKeywords("API, Swagger, Documentation");
            document.AddCreator("SwaggerPdfGenerator");

            var pageEvents = new SectionPageEvents(_documentTitle, _documentVersion, _chineseFont!);
            writer.PageEvent = pageEvents;

            document.Open();
            PdfContentByte cb = writer.DirectContent;
            ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);

            // 封面（不裝飾頁首/頁尾）
            DrawCoverPage(canvas, swaggerDoc);

            // 目錄（不裝飾；實際頁數視內容而定，不像原 Spire 版本用估算值預留頁面 — 見檔案開頭註解 #2）
            document.NewPage();
            DrawTableOfContents(document, canvas, cb, swaggerDoc);

            bool hasSchemas = swaggerDoc.RootElement.TryGetProperty("components", out var components)
                && components.TryGetProperty("schemas", out var schemasCheck)
                && schemasCheck.EnumerateObject().Any();

            if (hasSchemas)
            {
                document.NewPage();
                pageEvents.Decorate = true;
                pageEvents.SectionName = "資料模型";
                pageEvents.ShowAssistantTip = true;
                DrawDataModelsSection(document, canvas, cb, swaggerDoc, pageEvents);
            }

            if (swaggerDoc.RootElement.TryGetProperty("paths", out _))
            {
                document.NewPage();
                pageEvents.Decorate = true;
                pageEvents.SectionName = "API 端點";
                pageEvents.ShowAssistantTip = false;
                DrawApiEndpointsSection(document, canvas, cb, swaggerDoc);
            }

            document.Close();
            return ms.ToArray();
        }

        private void DrawCoverPage(ErdPdfCanvas canvas, JsonDocument swaggerDoc)
        {
            canvas.FillRectangle(new Color(41, 128, 185), 0, 0, canvas.PageWidth, canvas.PageHeight);

            string title = "API Documentation";
            string version = "1.0";

            if (swaggerDoc.RootElement.TryGetProperty("info", out var info))
            {
                if (info.TryGetProperty("title", out var titleProp))
                    title = titleProp.GetString() ?? title;
                if (info.TryGetProperty("version", out var versionProp))
                    version = versionProp.GetString() ?? version;
            }

            float centerY = canvas.PageHeight / 2;

            float titleWidth = canvas.MeasureWidth(title, _chineseFont!, 36);
            canvas.DrawString(title, _chineseFont!, 36, ErdPdfCanvas.White, (canvas.PageWidth - titleWidth) / 2, centerY - 50);

            string versionText = $"版本 {version}";
            float versionWidth = canvas.MeasureWidth(versionText, _chineseFont!, 24);
            canvas.DrawString(versionText, _chineseFont!, 24, ErdPdfCanvas.White, (canvas.PageWidth - versionWidth) / 2, centerY + 20);

            string dateText = $"產生日期: {DateTime.Now:yyyy-MM-dd HH:mm}";
            float dateWidth = canvas.MeasureWidth(dateText, _chineseFont!, 10);
            canvas.DrawString(dateText, _chineseFont!, 10, ErdPdfCanvas.White, (canvas.PageWidth - dateWidth) / 2, centerY + 60);
        }

        /// <summary>
        /// 目錄：合併原本 AddPlaceholderTableOfContents + UpdateTableOfContents 的兩階段設計為一次正向產生
        /// （見檔案開頭註解 #2）。連結一律用 LocalGoto 指向對應章節稍後才會宣告的 LocalDestination 名稱。
        /// </summary>
        private void DrawTableOfContents(Document document, ErdPdfCanvas canvas, PdfContentByte cb, JsonDocument swaggerDoc)
        {
            try
            {
                float y = 40;

                cb.LocalDestination("toc", new PdfDestination(PdfDestination.FITH, canvas.FlipY(y)));

                canvas.DrawString("目錄", _chineseFont!, 24, ErdPdfCanvas.Black, 40, y);
                y += 50;

                bool hasSchemas = swaggerDoc.RootElement.TryGetProperty("components", out var components)
                    && components.TryGetProperty("schemas", out var schemas)
                    && schemas.EnumerateObject().Any();

                if (hasSchemas)
                {
                    if (y > canvas.PageHeight - 80)
                    {
                        document.NewPage();
                        y = 40;
                    }

                    string dataModelText = "▸ 資料模型";
                    float textWidth = canvas.MeasureWidth(dataModelText, _chineseFont!, 10);
                    canvas.DrawString(dataModelText, _chineseFont!, 10, new Color(0, 0, 255), 50, y);
                    cb.LocalGoto("schemas", 50, canvas.FlipY(y + 10), 50 + textWidth, canvas.FlipY(y));
                    canvas.DrawLine(new Color(0, 0, 255), 0.5f, 50, y + 10, 50 + textWidth, y + 10);

                    y += 30;
                }

                if (swaggerDoc.RootElement.TryGetProperty("paths", out var paths))
                {
                    var controllerGroups = GroupPathsByController(paths);

                    foreach (var group in controllerGroups.OrderBy(g => g.Key))
                    {
                        if (y > canvas.PageHeight - 80)
                        {
                            document.NewPage();
                            y = 40;
                        }

                        string controllerText = $"▸ {group.Key}";
                        float controllerWidth = canvas.MeasureWidth(controllerText, _chineseFont!, 10);
                        canvas.DrawString(controllerText, _chineseFont!, 10, new Color(0, 0, 255), 50, y);
                        cb.LocalGoto($"ctrl_{group.Key}", 50, canvas.FlipY(y + 10), 50 + controllerWidth, canvas.FlipY(y));
                        canvas.DrawLine(new Color(0, 0, 255), 0.5f, 50, y + 10, 50 + controllerWidth, y + 10);

                        y += 25;

                        foreach (var pathName in group.Value)
                        {
                            if (y > canvas.PageHeight - 80)
                            {
                                document.NewPage();
                                y = 40;
                            }

                            string summary = "";
                            if (paths.TryGetProperty(pathName, out var pathItem))
                            {
                                foreach (var method in pathItem.EnumerateObject())
                                {
                                    if (method.Value.TryGetProperty("summary", out var summaryProp))
                                    {
                                        summary = summaryProp.GetString() ?? "";
                                        break;
                                    }
                                }
                            }

                            string displayPath = pathName.Length > 45 ? pathName.Substring(0, 42) + "..." : pathName;
                            string pathText = $"  • {displayPath}";
                            float pathTextWidth = canvas.MeasureWidth(pathText, _chineseFont!, 9);

                            canvas.DrawString(pathText, _chineseFont!, 9, new Color(0, 0, 255), 70, y);
                            cb.LocalGoto($"endpoint_{group.Key}|{pathName}", 70, canvas.FlipY(y + 9), 70 + pathTextWidth, canvas.FlipY(y));
                            canvas.DrawLine(new Color(0, 0, 255), 0.5f, 70, y + 9, 70 + pathTextWidth, y + 9);

                            if (!string.IsNullOrEmpty(summary))
                            {
                                string displaySummary = summary.Length > 35 ? summary.Substring(0, 32) + "..." : summary;
                                canvas.DrawString(displaySummary, _chineseFont!, 9, ErdPdfCanvas.Gray, 320, y);
                            }

                            y += 20;
                        }

                        y += 10;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生目錄失敗: {ex.Message}");
            }
        }

        private Dictionary<string, List<string>> GroupPathsByController(JsonElement paths)
        {
            var groups = new Dictionary<string, List<string>>();

            foreach (var path in paths.EnumerateObject())
            {
                string controllerName = "Other";

                foreach (var method in path.Value.EnumerateObject())
                {
                    if (method.Value.TryGetProperty("tags", out var tags) && tags.ValueKind == JsonValueKind.Array)
                    {
                        var firstTag = tags.EnumerateArray().FirstOrDefault();
                        if (firstTag.ValueKind == JsonValueKind.String)
                        {
                            controllerName = firstTag.GetString() ?? "Other";
                            break;
                        }
                    }
                }

                if (controllerName == "Other")
                {
                    var pathParts = path.Name.Split('/', StringSplitOptions.RemoveEmptyEntries);
                    if (pathParts.Length >= 2)
                    {
                        controllerName = pathParts[1];
                    }
                }

                if (!groups.ContainsKey(controllerName))
                {
                    groups[controllerName] = new List<string>();
                }

                groups[controllerName].Add(path.Name);
            }

            return groups;
        }

        private void DrawDataModelsSection(Document document, ErdPdfCanvas canvas, PdfContentByte cb, JsonDocument swaggerDoc, SectionPageEvents pageEvents)
        {
            try
            {
                if (!swaggerDoc.RootElement.TryGetProperty("components", out var components) ||
                    !components.TryGetProperty("schemas", out var schemas)) return;

                float y = 40;
                const int charsPerLine = 80;
                const float lineHeight = 15f;
                bool first = true;

                canvas.DrawString("資料模型", _chineseFont!, 24, ErdPdfCanvas.Black, 40, y);
                y += 50;

                foreach (var schema in schemas.EnumerateObject())
                {
                    if (y > canvas.PageHeight - 80)
                    {
                        pageEvents.ShowAssistantTip = false;
                        document.NewPage();
                        y = 40;
                    }

                    if (first)
                    {
                        cb.LocalDestination("schemas", new PdfDestination(PdfDestination.FITH, canvas.FlipY(y)));
                        first = false;
                    }
                    cb.LocalDestination($"schema_{schema.Name}", new PdfDestination(PdfDestination.FITH, canvas.FlipY(y)));

                    canvas.FillRectangle(new Color(155, 89, 182), 50, y, canvas.PageWidth - 100, 30);
                    canvas.DrawString(schema.Name, _chineseFont!, 10, ErdPdfCanvas.White, 60, y + 7);
                    y += 40;

                    if (schema.Value.TryGetProperty("properties", out var properties))
                    {
                        foreach (var prop in properties.EnumerateObject())
                        {
                            var propType = prop.Value.TryGetProperty("type", out var t)
                                ? (t.GetString() ?? "object") : "object";

                            var propDesc = prop.Value.TryGetProperty("description", out var d)
                                ? (d.GetString() ?? "") : "";

                            int descLines = 0;
                            string wrappedDesc = "";
                            if (!string.IsNullOrEmpty(propDesc))
                            {
                                wrappedDesc = WrapText(propDesc, charsPerLine);
                                descLines = wrappedDesc.Split('\n').Length;
                            }
                            float blockHeight = lineHeight
                                              + (descLines > 0 ? descLines * lineHeight + 4 : 0)
                                              + 6;

                            if (y + blockHeight > canvas.PageHeight - 30)
                            {
                                pageEvents.ShowAssistantTip = false;
                                document.NewPage();
                                y = 40;
                            }

                            canvas.DrawString($"• {prop.Name}: {propType}", _chineseFont!, 10, new Color(44, 62, 80), 70, y);
                            y += lineHeight;

                            if (!string.IsNullOrEmpty(wrappedDesc))
                            {
                                foreach (var descLine in wrappedDesc.Split('\n'))
                                {
                                    if (y + lineHeight > canvas.PageHeight - 30)
                                    {
                                        pageEvents.ShowAssistantTip = false;
                                        document.NewPage();
                                        y = 40;
                                    }
                                    canvas.DrawString($"  {descLine}", _chineseFont!, 9, new Color(80, 80, 80), 80, y);
                                    y += lineHeight;
                                }
                                y += 4;
                            }

                            y += 6;
                        }
                    }

                    y += 20;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生資料模型失敗: {ex.Message}");
            }
        }

        private void DrawApiEndpointsSection(Document document, ErdPdfCanvas canvas, PdfContentByte cb, JsonDocument swaggerDoc)
        {
            if (!swaggerDoc.RootElement.TryGetProperty("paths", out var paths)) return;

            var controllerGroups = GroupPathsByController(paths);
            bool firstGroup = true;

            foreach (var group in controllerGroups.OrderBy(g => g.Key))
            {
                if (!firstGroup)
                {
                    document.NewPage();
                }
                firstGroup = false;

                float y = 40;

                cb.LocalDestination($"ctrl_{group.Key}", new PdfDestination(PdfDestination.FITH, canvas.FlipY(y)));

                canvas.FillRectangle(new Color(142, 68, 173), 40, y, canvas.PageWidth - 80, 40);
                canvas.DrawString($"📁 {group.Key} Controller", _chineseFont!, 24, ErdPdfCanvas.White, 50, y + 10);
                y += 55;

                foreach (var pathName in group.Value)
                {
                    if (y > canvas.PageHeight - 150)
                    {
                        document.NewPage();
                        y = 40;
                    }

                    if (!paths.TryGetProperty(pathName, out var pathItem)) continue;

                    cb.LocalDestination($"endpoint_{group.Key}|{pathName}", new PdfDestination(PdfDestination.FITH, canvas.FlipY(y)));

                    canvas.FillRectangle(new Color(52, 152, 219), 40, y, canvas.PageWidth - 80, 30);
                    canvas.DrawString(pathName, _chineseFont!, 10, ErdPdfCanvas.White, 50, y + 8);
                    y += 40;

                    foreach (var method in pathItem.EnumerateObject())
                    {
                        if (y > canvas.PageHeight - 150)
                        {
                            document.NewPage();
                            y = 40;
                        }

                        var methodColor = GetMethodColor(method.Name.ToUpper());
                        canvas.FillRectangle(methodColor, 50, y, 60, 25);
                        canvas.DrawString(method.Name.ToUpper(), _englishFont!, 12, ErdPdfCanvas.White, 55, y + 5);

                        if (method.Value.TryGetProperty("summary", out var summary))
                        {
                            var summaryText = summary.GetString() ?? "";
                            if (!string.IsNullOrEmpty(summaryText))
                                canvas.DrawString(summaryText, _chineseFont!, 10, ErdPdfCanvas.Black, 120, y + 5);
                        }
                        y += 35;

                        if (method.Value.TryGetProperty("description", out var desc))
                        {
                            var descText = desc.GetString() ?? "";
                            if (!string.IsNullOrEmpty(descText))
                            {
                                y = DrawWrappedText(document, canvas, $"描述: {descText}", 9, new Color(169, 169, 169), 60, y, canvas.PageWidth - 100);
                                y += 5;
                            }
                        }

                        bool hasParams = method.Value.TryGetProperty("parameters", out var parameters)
                            && parameters.ValueKind == JsonValueKind.Array
                            && parameters.GetArrayLength() > 0;

                        bool hasBody = method.Value.TryGetProperty("requestBody", out var requestBody);

                        if (hasParams)
                            y = AddParametersTable(document, canvas, cb, parameters, y);

                        if (hasBody)
                            y = AddRequestBodyInfo(document, canvas, cb, requestBody, y);

                        if (!hasParams && !hasBody)
                        {
                            canvas.DrawString("  (無輸入參數)", _chineseFont!, 9, ErdPdfCanvas.Gray, 60, y);
                            y += 20;
                        }

                        if (method.Value.TryGetProperty("responses", out var responses)
                            && responses.ValueKind == JsonValueKind.Object)
                        {
                            y = AddResponsesTable(document, canvas, cb, responses, y);
                        }

                        y += 20;
                    }

                    y += 10;
                }
            }
        }

        /// <summary>增強版：完整顯示參數說明，支援 enum / default / example / format。</summary>
        private float AddParametersTable(Document document, ErdPdfCanvas canvas, PdfContentByte cb, JsonElement parameters, float y)
        {
            try
            {
                if (y > canvas.PageHeight - 150)
                {
                    document.NewPage();
                    y = 40;
                }

                canvas.FillRectangle(new Color(44, 62, 80), 60, y, 480, 22);
                canvas.DrawString("▶ 路徑 / 查詢 / 標頭參數 (Parameters)", _chineseFont!, 9, ErdPdfCanvas.White, 65, y + 4);
                y += 28;

                var paramArray = parameters.EnumerateArray().ToList();
                if (paramArray.Count == 0)
                {
                    canvas.DrawString("  (無參數)", _chineseFont!, 9, ErdPdfCanvas.Gray, 70, y);
                    return y + 25;
                }

                float tableX = 60;
                float tableWidth = canvas.PageWidth - 100;
                float rowH = 22;

                canvas.FillRectangle(new Color(211, 211, 211), tableX, y, tableWidth, rowH);
                canvas.DrawString("名稱", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 4, y + 4);
                canvas.DrawString("位置", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 110, y + 4);
                canvas.DrawString("類型", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 165, y + 4);
                canvas.DrawString("必填", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 235, y + 4);
                canvas.DrawString("說明 / 範例 / 預設值", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 270, y + 4);
                canvas.StrokeRectangle(ErdPdfCanvas.Gray, 0.5f, tableX, y, tableWidth, rowH);
                y += rowH;

                for (int idx = 0; idx < paramArray.Count; idx++)
                {
                    var param = paramArray[idx];

                    if (y > canvas.PageHeight - 60)
                    {
                        document.NewPage();
                        y = 40;
                    }

                    string name = param.TryGetProperty("name", out var n) ? (n.GetString() ?? "N/A") : "N/A";
                    string inParam = param.TryGetProperty("in", out var ip) ? (ip.GetString() ?? "N/A") : "N/A";
                    string required = param.TryGetProperty("required", out var req) ? (req.GetBoolean() ? "✓" : "") : "";

                    string paramType = "object";
                    bool isRef = false;
                    string format = "";
                    List<string> enumValues = new();
                    bool hasSchema = param.TryGetProperty("schema", out var schema);

                    if (hasSchema)
                    {
                        if (schema.TryGetProperty("type", out var t)) paramType = t.GetString() ?? "object";
                        if (schema.TryGetProperty("format", out var f)) format = f.GetString() ?? "";
                        if (schema.TryGetProperty("$ref", out var r))
                        {
                            paramType = r.GetString()?.Split('/').LastOrDefault() ?? "object";
                            isRef = true;
                        }
                        if (schema.TryGetProperty("enum", out var enm) && enm.ValueKind == JsonValueKind.Array)
                        {
                            enumValues = enm.EnumerateArray().Select(e => e.ToString()).ToList();
                        }
                    }

                    string description = param.TryGetProperty("description", out var d) ? (d.GetString() ?? "") : "";

                    string example = "";
                    if (param.TryGetProperty("example", out var ex2)) example = ex2.ToString();
                    else if (hasSchema && schema.TryGetProperty("example", out var se)) example = se.ToString();

                    string defaultVal = "";
                    if (hasSchema && schema.TryGetProperty("default", out var dv)) defaultVal = dv.ToString();

                    var infoLines = new List<string>();
                    if (!string.IsNullOrEmpty(description)) infoLines.Add(description);
                    if (!string.IsNullOrEmpty(format)) infoLines.Add($"格式: {format}");
                    if (!string.IsNullOrEmpty(defaultVal)) infoLines.Add($"預設: {defaultVal}");
                    if (!string.IsNullOrEmpty(example)) infoLines.Add($"範例: {example}");
                    if (enumValues.Count > 0) infoLines.Add($"允許值: {string.Join(", ", enumValues)}");

                    string infoText = string.Join(" | ", infoLines);

                    int infoLineCount = Math.Max(1, (int)Math.Ceiling(infoText.Length / 55.0));
                    float thisRowH = Math.Max(rowH, infoLineCount * 14f + 10);

                    if (y + thisRowH > canvas.PageHeight - 40)
                    {
                        document.NewPage();
                        y = 40;
                    }

                    bool isEven = idx % 2 == 0;
                    if (isEven)
                        canvas.FillRectangle(new Color(245, 245, 245), tableX, y, tableWidth, thisRowH);

                    canvas.StrokeRectangle(new Color(211, 211, 211), 0.5f, tableX, y, tableWidth, thisRowH);

                    Color nameColor = required == "✓" ? new Color(139, 0, 0) : ErdPdfCanvas.Black;
                    canvas.DrawString(name, _chineseFont!, 9, nameColor, tableX + 4, y + 4);

                    Color inColor = inParam switch
                    {
                        "path" => new Color(231, 76, 60),
                        "query" => new Color(39, 174, 96),
                        "header" => new Color(155, 89, 182),
                        _ => new Color(169, 169, 169)
                    };
                    canvas.DrawString(inParam, _chineseFont!, 9, inColor, tableX + 110, y + 4);

                    if (isRef)
                        AddSchemaLink(canvas, cb, paramType, tableX + 165, y + 4);
                    else
                        canvas.DrawString(paramType, _chineseFont!, 9, new Color(0, 0, 139), tableX + 165, y + 4);

                    canvas.DrawString(required, _chineseFont!, 9,
                        required == "✓" ? new Color(139, 0, 0) : ErdPdfCanvas.Gray, tableX + 235, y + 4);

                    if (!string.IsNullOrEmpty(infoText))
                    {
                        canvas.DrawMultilineString(WrapText(infoText, 45), _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 270, y + 4, 14);
                    }

                    y += thisRowH;
                }

                return y + 15;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生參數表格失敗: {ex.Message}");
                return y + 30;
            }
        }

        /// <summary>增強版 RequestBody：展開 Schema 屬性，顯示每個欄位說明。</summary>
        private float AddRequestBodyInfo(Document document, ErdPdfCanvas canvas, PdfContentByte cb, JsonElement requestBody, float y)
        {
            try
            {
                if (y > canvas.PageHeight - 150)
                {
                    document.NewPage();
                    y = 40;
                }

                canvas.FillRectangle(new Color(44, 62, 80), 60, y, 480, 22);
                canvas.DrawString("▶ 請求主體 (Request Body)", _chineseFont!, 9, ErdPdfCanvas.White, 65, y + 4);
                y += 28;

                if (requestBody.TryGetProperty("description", out var desc))
                {
                    var descText = desc.GetString() ?? "";
                    if (!string.IsNullOrEmpty(descText))
                    {
                        y = DrawWrappedText(document, canvas, descText, 9, new Color(169, 169, 169), 65, y, 450);
                        y += 5;
                    }
                }

                bool isRequired = requestBody.TryGetProperty("required", out var req) && req.GetBoolean();
                canvas.DrawString(isRequired ? "必填: 是" : "必填: 否", _chineseFont!, 9,
                    isRequired ? new Color(139, 0, 0) : ErdPdfCanvas.Gray, 65, y);
                y += 18;

                if (!requestBody.TryGetProperty("content", out var content)) return y + 10;

                foreach (var contentType in content.EnumerateObject())
                {
                    if (y > canvas.PageHeight - 60)
                    {
                        document.NewPage();
                        y = 40;
                    }

                    canvas.DrawString($"Content-Type: {contentType.Name}", _chineseFont!, 9, new Color(41, 128, 185), 65, y);
                    y += 18;

                    if (!contentType.Value.TryGetProperty("schema", out var schema)) continue;

                    if (schema.TryGetProperty("$ref", out var refProp))
                    {
                        var modelName = refProp.GetString()?.Split('/').LastOrDefault() ?? "";
                        AddSchemaLink(canvas, cb, modelName, 75, y, "Schema: ");
                        y += 20;
                    }
                    else if (schema.TryGetProperty("properties", out var props))
                    {
                        y = DrawInlineSchemaProperties(document, canvas, cb, props, y, 75);
                    }
                    else if (schema.TryGetProperty("type", out var tp) && tp.GetString() == "array")
                    {
                        canvas.DrawString("Type: array", _chineseFont!, 9, ErdPdfCanvas.Black, 75, y);
                        y += 18;
                        if (schema.TryGetProperty("items", out var items))
                        {
                            if (items.TryGetProperty("$ref", out var itemRef))
                            {
                                var itemModel = itemRef.GetString()?.Split('/').LastOrDefault() ?? "";
                                AddSchemaLink(canvas, cb, itemModel, 85, y, "Items: ");
                                y += 18;
                            }
                        }
                    }
                }

                return y + 10;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生請求主體資訊失敗: {ex.Message}");
                return y + 20;
            }
        }

        /// <summary>展開 Schema properties 為詳細表格（用於內嵌 object schema）。</summary>
        private float DrawInlineSchemaProperties(Document document, ErdPdfCanvas canvas, PdfContentByte cb, JsonElement properties, float y, float indent)
        {
            float tableX = indent;
            float tableWidth = canvas.PageWidth - indent - 40;
            float rowH = 22;

            canvas.FillRectangle(new Color(211, 211, 211), tableX, y, tableWidth, rowH);
            canvas.DrawString("欄位名稱", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 4, y + 4);
            canvas.DrawString("類型", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 130, y + 4);
            canvas.DrawString("格式", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 195, y + 4);
            canvas.DrawString("說明", _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 250, y + 4);
            canvas.StrokeRectangle(ErdPdfCanvas.Gray, 0.5f, tableX, y, tableWidth, rowH);
            y += rowH;

            int idx = 0;
            foreach (var prop in properties.EnumerateObject())
            {
                if (y > canvas.PageHeight - 40)
                {
                    document.NewPage();
                    y = 40;
                }

                string propType = prop.Value.TryGetProperty("type", out var t) ? (t.GetString() ?? "object") : "object";
                string propFormat = prop.Value.TryGetProperty("format", out var f) ? (f.GetString() ?? "") : "";
                string propDesc = prop.Value.TryGetProperty("description", out var d) ? (d.GetString() ?? "") : "";
                string propExample = "";
                if (prop.Value.TryGetProperty("example", out var ex)) propExample = $" 例: {ex}";

                bool isRef = false;
                if (prop.Value.TryGetProperty("$ref", out var r))
                {
                    propType = r.GetString()?.Split('/').LastOrDefault() ?? "object";
                    isRef = true;
                }
                if (propType == "array" && prop.Value.TryGetProperty("items", out var items))
                {
                    if (items.TryGetProperty("$ref", out var ir))
                        propType = "array<" + (ir.GetString()?.Split('/').LastOrDefault() ?? "object") + ">";
                    else if (items.TryGetProperty("type", out var it))
                        propType = $"array<{it.GetString()}>";
                }

                string enumStr = "";
                if (prop.Value.TryGetProperty("enum", out var enm) && enm.ValueKind == JsonValueKind.Array)
                    enumStr = " [" + string.Join("|", enm.EnumerateArray().Select(e => e.ToString())) + "]";

                string descFull = propDesc + propExample + enumStr;
                int descLines = Math.Max(1, (int)Math.Ceiling(descFull.Length / 48.0));
                float thisRowH = Math.Max(rowH, descLines * 14f + 8);

                if (idx % 2 == 0)
                    canvas.FillRectangle(new Color(245, 245, 245), tableX, y, tableWidth, thisRowH);

                canvas.StrokeRectangle(new Color(211, 211, 211), 0.5f, tableX, y, tableWidth, thisRowH);

                canvas.DrawString(prop.Name, _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 4, y + 4);

                if (isRef)
                    AddSchemaLink(canvas, cb, propType, tableX + 130, y + 4);
                else
                    canvas.DrawString(propType, _chineseFont!, 9, new Color(0, 0, 139), tableX + 130, y + 4);

                canvas.DrawString(propFormat, _chineseFont!, 9, ErdPdfCanvas.Gray, tableX + 195, y + 4);

                if (!string.IsNullOrEmpty(descFull))
                    canvas.DrawMultilineString(WrapText(descFull, 40), _chineseFont!, 9, ErdPdfCanvas.Black, tableX + 250, y + 4, 14);

                y += thisRowH;
                idx++;
            }

            return y + 10;
        }

        private float AddResponsesTable(Document document, ErdPdfCanvas canvas, PdfContentByte cb, JsonElement responses, float y)
        {
            try
            {
                if (y > canvas.PageHeight - 100)
                {
                    document.NewPage();
                    y = 40;
                }

                canvas.DrawString("回應:", _chineseFont!, 10, ErdPdfCanvas.Black, 60, y);
                y += 25;

                var responseList = responses.EnumerateObject().ToList();

                if (responseList.Count == 0)
                {
                    canvas.DrawString("  (無回應定義)", _chineseFont!, 9, ErdPdfCanvas.Gray, 70, y);
                    return y + 25;
                }

                foreach (var response in responseList)
                {
                    if (y > canvas.PageHeight - 100)
                    {
                        document.NewPage();
                        y = 40;
                    }

                    Color statusColor = response.Name.StartsWith("2")
                        ? new Color(46, 204, 113)
                        : response.Name.StartsWith("4")
                        ? new Color(243, 156, 18)
                        : new Color(231, 76, 60);

                    canvas.FillRectangle(statusColor, 70, y, 60, 20);
                    canvas.DrawString(response.Name, _chineseFont!, 9, ErdPdfCanvas.White, 75, y + 4);

                    string description = "";
                    if (response.Value.TryGetProperty("description", out var desc))
                    {
                        description = desc.GetString() ?? "";
                    }

                    if (!string.IsNullOrEmpty(description))
                    {
                        canvas.DrawString(description, _chineseFont!, 9, ErdPdfCanvas.Black, 140, y + 4);
                    }

                    y += 25;

                    if (response.Value.TryGetProperty("content", out var content))
                    {
                        foreach (var contentType in content.EnumerateObject())
                        {
                            if (y > canvas.PageHeight - 50)
                            {
                                document.NewPage();
                                y = 40;
                            }

                            canvas.DrawString($"    Content-Type: {contentType.Name}", _chineseFont!, 9, new Color(0, 0, 139), 80, y);
                            y += 18;

                            if (contentType.Value.TryGetProperty("schema", out var schema))
                            {
                                if (schema.TryGetProperty("$ref", out var refProp))
                                {
                                    var refValue = refProp.GetString() ?? "";
                                    var modelName = refValue.Split('/').LastOrDefault() ?? refValue;

                                    AddSchemaLink(canvas, cb, modelName, 90, y, "      Schema: ");
                                    y += 18;
                                }
                                else if (schema.TryGetProperty("type", out var typeProp))
                                {
                                    canvas.DrawString($"      Type: {typeProp.GetString()}", _chineseFont!, 9, ErdPdfCanvas.Black, 90, y);
                                    y += 18;
                                }
                            }
                        }
                    }

                    y += 5;
                }

                return y + 10;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生回應表格失敗: {ex.Message}");
                return y + 30;
            }
        }

        /// <summary>繪製可點擊的藍色 Schema 連結，指向 DrawDataModelsSection 稍後宣告的 "schema_{name}" 具名目的地。</summary>
        private void AddSchemaLink(ErdPdfCanvas canvas, PdfContentByte cb, string schemaName, float x, float y, string prefix = "")
        {
            float currentX = x;

            if (!string.IsNullOrEmpty(prefix))
            {
                canvas.DrawString(prefix, _chineseFont!, 9, ErdPdfCanvas.Black, currentX, y);
                currentX += canvas.MeasureWidth(prefix, _chineseFont!, 9);
            }

            canvas.DrawString(schemaName, _chineseFont!, 9, new Color(0, 0, 255), currentX, y);
            float textWidth = canvas.MeasureWidth(schemaName, _chineseFont!, 9);

            canvas.DrawLine(new Color(0, 0, 255), 0.5f, currentX, y + 9, currentX + textWidth, y + 9);

            cb.LocalGoto($"schema_{schemaName}", currentX, canvas.FlipY(y + 9), currentX + textWidth, canvas.FlipY(y));
        }

        /// <summary>簡易自動換行文字繪製，依需要換頁（字元寬度估算與原 Spire 版本相同：寬度/7.5）。</summary>
        private float DrawWrappedText(Document document, ErdPdfCanvas canvas, string text, float fontSize, Color color, float x, float y, float width)
        {
            if (string.IsNullOrEmpty(text)) return y;

            if (y > canvas.PageHeight - 60)
            {
                document.NewPage();
                y = 40;
            }

            int charsPerLine = Math.Max(1, (int)(width / 7.5f));
            var lines = new List<string>();
            for (int i = 0; i < text.Length; i += charsPerLine)
            {
                lines.Add(text.Substring(i, Math.Min(charsPerLine, text.Length - i)));
            }

            foreach (var line in lines)
            {
                if (y > canvas.PageHeight - 30)
                {
                    document.NewPage();
                    y = 40;
                }
                canvas.DrawString(line, _chineseFont!, fontSize, color, x, y);
                y += 15;
            }

            return y;
        }

        private Color GetMethodColor(string method) => method switch
        {
            "GET" => new Color(39, 174, 96),
            "POST" => new Color(52, 152, 219),
            "PUT" => new Color(243, 156, 18),
            "DELETE" => new Color(231, 76, 60),
            "PATCH" => new Color(155, 89, 182),
            _ => new Color(127, 140, 141)
        };

        private string WrapText(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxChars) return text;

            var words = text.Split(' ');
            var lines = new List<string>();
            var currentLine = "";

            foreach (var word in words)
            {
                if ((currentLine + " " + word).Length > maxChars)
                {
                    if (!string.IsNullOrEmpty(currentLine))
                        lines.Add(currentLine);
                    currentLine = word;
                }
                else
                {
                    currentLine = string.IsNullOrEmpty(currentLine) ? word : currentLine + " " + word;
                }
            }

            if (!string.IsNullOrEmpty(currentLine))
                lines.Add(currentLine);

            return string.Join("\n", lines);
        }

        /// <summary>
        /// 每頁結束時自動繪製頁首/頁尾/返回目錄按鈕/AI 助手提示（見檔案開頭註解 #3）。封面與目錄頁不裝飾
        /// （<see cref="Decorate"/> 維持 false）；AI 提示只在資料模型章節的第一頁顯示，對應原 Spire 版本
        /// 在其自身邏輯下實際會發生的行為。
        /// </summary>
        private sealed class SectionPageEvents : PdfPageEventHelper
        {
            private readonly string _documentTitle;
            private readonly string _documentVersion;
            private readonly BaseFont _chineseFont;

            public bool Decorate = false;
            public string SectionName = "";
            public bool ShowAssistantTip = false;

            public SectionPageEvents(string documentTitle, string documentVersion, BaseFont chineseFont)
            {
                _documentTitle = documentTitle;
                _documentVersion = documentVersion;
                _chineseFont = chineseFont;
            }

            public override void OnEndPage(PdfWriter writer, Document document)
            {
                if (!Decorate) return;

                PdfContentByte cb = writer.DirectContent;
                float pageWidth = document.PageSize.Width;
                float pageHeight = document.PageSize.Height;
                ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);

                // 頁首
                float headerY = 10, headerHeight = 25;
                canvas.FillRectangle(new Color(230, 242, 255), 40, headerY, pageWidth - 80, headerHeight);
                canvas.StrokeRectangle(new Color(180, 200, 220), 0.5f, 40, headerY, pageWidth - 80, headerHeight);
                canvas.DrawString(_documentTitle, _chineseFont, 9, new Color(60, 80, 100), 50, headerY + 7);
                float sectionWidth = canvas.MeasureWidth(SectionName, _chineseFont, 9);
                canvas.DrawString(SectionName, _chineseFont, 9, new Color(100, 120, 140), pageWidth - 50 - sectionWidth, headerY + 7);
                canvas.DrawLine(new Color(180, 200, 220), 1, 40, headerY + headerHeight + 2, pageWidth - 40, headerY + headerHeight + 2);

                // 頁尾
                float footerHeight = 25;
                float footerY = pageHeight - 30;
                canvas.FillRectangle(new Color(230, 242, 255), 40, footerY, pageWidth - 80, footerHeight);
                canvas.StrokeRectangle(new Color(180, 200, 220), 0.5f, 40, footerY, pageWidth - 80, footerHeight);
                canvas.DrawLine(new Color(180, 200, 220), 1, 40, footerY - 2, pageWidth - 40, footerY - 2);

                string dateText = $"產生日期: {DateTime.Now:yyyy-MM-dd}";
                canvas.DrawString(dateText, _chineseFont, 9, new Color(100, 120, 140), 50, footerY + 6);

                string pageNumberText = $"第 {writer.PageNumber} 頁";
                float pageNumWidth = canvas.MeasureWidth(pageNumberText, _chineseFont, 9);
                canvas.DrawString(pageNumberText, _chineseFont, 9, new Color(60, 80, 100), (pageWidth - pageNumWidth) / 2, footerY + 6);

                string versionText = $"v{_documentVersion}";
                float versionWidth = canvas.MeasureWidth(versionText, _chineseFont, 9);
                canvas.DrawString(versionText, _chineseFont, 9, new Color(100, 120, 140), pageWidth - 50 - versionWidth, footerY + 6);

                // 返回目錄按鈕
                float buttonWidth = 80, buttonHeight = 25;
                float buttonX = pageWidth - buttonWidth - 50;
                float buttonY = 45;
                canvas.FillRectangle(new Color(255, 150, 0), buttonX, buttonY, buttonWidth, buttonHeight);
                canvas.StrokeRectangle(new Color(200, 100, 0), 1.5f, buttonX, buttonY, buttonWidth, buttonHeight);
                string buttonText = "↩ 返回目錄";
                float buttonTextWidth = canvas.MeasureWidth(buttonText, _chineseFont, 9);
                canvas.DrawString(buttonText, _chineseFont, 9, ErdPdfCanvas.White,
                    buttonX + (buttonWidth - buttonTextWidth) / 2, buttonY + (buttonHeight - 9) / 2 + 2);
                cb.LocalGoto("toc", buttonX, canvas.FlipY(buttonY + buttonHeight), buttonX + buttonWidth, canvas.FlipY(buttonY));

                // AI 助手提示
                if (ShowAssistantTip)
                {
                    float tipWidth = 250, tipHeight = 80;
                    float tipX = pageWidth - tipWidth - 50, tipY = 50;
                    canvas.FillRectangle(new Color(255, 251, 230), tipX, tipY, tipWidth, tipHeight);
                    canvas.StrokeRectangle(new Color(255, 200, 100), 2, tipX, tipY, tipWidth, tipHeight);
                    canvas.DrawString("💡", _chineseFont, 10, new Color(255, 165, 0), tipX + 10, tipY + 8);
                    canvas.DrawString("AI 助手提示", _chineseFont, 10, new Color(200, 100, 0), tipX + 40, tipY + 8);
                    string tip = GetAssistantTip(SectionName);
                    canvas.DrawMultilineString(tip, _chineseFont, 9, new Color(80, 80, 80), tipX + 10, tipY + 30, 12);
                }
            }

            private static string GetAssistantTip(string sectionName) => sectionName switch
            {
                "目錄" => "點擊藍色連結可快速跳轉到對應章節。",
                "資料模型" => "此處列出所有 API 使用的數據模型結構。點擊藍色模型名稱可查看詳細定義。",
                "API 端點" => "每個端點都標示了 HTTP 方法、參數和回應格式。點擊連結可跳轉到相關資料模型。",
                _ => "使用目錄快速導航文件。所有藍色文字都可點擊跳轉。"
            };
        }
    }
}
