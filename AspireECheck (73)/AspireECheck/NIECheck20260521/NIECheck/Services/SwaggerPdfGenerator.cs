#pragma warning disable CA1416 // 平台相容性

using Spire.Pdf;
using Spire.Pdf.Graphics;
using Spire.Pdf.Tables;
using Spire.Pdf.License;
using Spire.Pdf.Actions;
using Spire.Pdf.Annotations;
using Spire.Pdf.General;
using System.Text.Json;
using System.Drawing;
using System.Text;

namespace NIECheck.Services
{
    public class SwaggerPdfGenerator
    {
        private static bool _licenseInitialized = false;
        private static readonly object _licenseLock = new object();

        private static PdfTrueTypeFont? _chineseTitleFont;
        private static PdfTrueTypeFont? _chineseHeaderFont;
        private static PdfTrueTypeFont? _chineseBodyFont;
        private static PdfTrueTypeFont? _chineseSmallFont;

        // ✅ 改用 PdfDestination 物件儲存
        private Dictionary<string, PdfDestination> _schemaDestinations = new Dictionary<string, PdfDestination>();
        private Dictionary<string, PdfDestination> _controllerDestinations = new Dictionary<string, PdfDestination>();
        private Dictionary<string, PdfDestination> _apiEndpointDestinations = new Dictionary<string, PdfDestination>();

        // 在類別中添加新的欄位來儲存文件資訊
        private string _documentTitle = "";
        private string _documentVersion = "";
        private string _currentSection = "";

        // ✅ 新增欄位：儲存目錄頁的目的地
        private PdfDestination? _tocDestination = null;

        public SwaggerPdfGenerator()
        {
            EnsureLicenseInitialized();
            InitializeFonts();
        }

        private static void InitializeFonts()
        {
            try
            {
                string? fontPath = null;
                var fontFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

                fontPath = Path.Combine(fontFolderPath, "kaiu.ttf");
                if (!File.Exists(fontPath))
                {
                    fontPath = Path.Combine(fontFolderPath, "mingliu.ttf");
                }
                if (!File.Exists(fontPath))
                {
                    fontPath = Path.Combine(fontFolderPath, "simsun.ttc");
                }

                if (File.Exists(fontPath) && fontPath.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
                {
                    _chineseTitleFont = new PdfTrueTypeFont(fontPath, 36f);
                    _chineseHeaderFont = new PdfTrueTypeFont(fontPath, 24f);
                    _chineseBodyFont = new PdfTrueTypeFont(fontPath, 10f);
                    _chineseSmallFont = new PdfTrueTypeFont(fontPath, 9f);

                    Console.WriteLine($"✅ 成功載入中文字型: {fontPath}");
                }
                else
                {
                    Console.WriteLine("⚠️ 使用 Font 物件方式載入中文字型");

                    Font? baseFont = null;
                    string[] fontNames = { "Microsoft JhengHei", "PMingLiU", "DFKai-SB", "SimSun", "Arial Unicode MS" };

                    foreach (var fontName in fontNames)
                    {
                        try
                        {
                            baseFont = new Font(fontName, 12);
                            if (baseFont.Name == fontName)
                            {
                                Console.WriteLine($"✅ 找到可用字型: {fontName}");
                                break;
                            }
                        }
                        catch
                        {
                            continue;
                        }
                    }

                    if (baseFont != null)
                    {
                        _chineseTitleFont = new PdfTrueTypeFont(new Font(baseFont.FontFamily, 36, FontStyle.Bold));
                        _chineseHeaderFont = new PdfTrueTypeFont(new Font(baseFont.FontFamily, 24, FontStyle.Bold));
                        _chineseBodyFont = new PdfTrueTypeFont(new Font(baseFont.FontFamily, 10, FontStyle.Regular));
                        _chineseSmallFont = new PdfTrueTypeFont(new Font(baseFont.FontFamily, 9, FontStyle.Regular));

                        Console.WriteLine($"✅ 使用字型家族: {baseFont.FontFamily.Name}");
                    }
                    else
                    {
                        Console.WriteLine("⚠️ 找不到中文字型,使用 Arial");
                        _chineseTitleFont = new PdfTrueTypeFont(new Font("Arial", 36, FontStyle.Bold));
                        _chineseHeaderFont = new PdfTrueTypeFont(new Font("Arial", 24, FontStyle.Bold));
                        _chineseBodyFont = new PdfTrueTypeFont(new Font("Arial", 10, FontStyle.Regular));
                        _chineseSmallFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ 字型初始化失敗: {ex.Message}");

                try
                {
                    _chineseTitleFont = new PdfTrueTypeFont(new Font("Arial", 36, FontStyle.Bold));
                    _chineseHeaderFont = new PdfTrueTypeFont(new Font("Arial", 24, FontStyle.Bold));
                    _chineseBodyFont = new PdfTrueTypeFont(new Font("Arial", 10, FontStyle.Regular));
                    _chineseSmallFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));
                    Console.WriteLine("✅ 降級使用 Arial 字型");
                }
                catch (Exception fallbackEx)
                {
                    Console.WriteLine($"❌ 連降級字型都失敗: {fallbackEx.Message}");
                    throw;
                }
            }
        }

        private static void EnsureLicenseInitialized()
        {
            if (_licenseInitialized) return;

            lock (_licenseLock)
            {
                if (_licenseInitialized) return;

                try
                {
                    LicenseProvider.SetLicenseKey("REDACTED_CONFIGURE_LOCALLY");
                    _licenseInitialized = true;
                    Console.WriteLine("✅ Spire.PDF 授權初始化成功");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Spire.PDF 授權設定失敗: {ex.Message}");
                }
            }
        }

        public async Task<byte[]> GenerateDetailedPdfAsync(string swaggerJsonUrl)
        {
            try
            {
                EnsureLicenseInitialized();
                _schemaDestinations.Clear();
                _controllerDestinations.Clear();
                _apiEndpointDestinations.Clear();

                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
                };
                using var client = new HttpClient(handler);
                client.Timeout = TimeSpan.FromSeconds(30);

                string json = await client.GetStringAsync(swaggerJsonUrl);
                JsonDocument swaggerDoc = JsonDocument.Parse(json);

                PdfDocument pdf = new PdfDocument();
                
                // ✅ 儲存文件資訊供 Header/Footer 使用
                if (swaggerDoc.RootElement.TryGetProperty("info", out var info))
                {
                    if (info.TryGetProperty("title", out var titleProp))
                        _documentTitle = titleProp.GetString() ?? "API Documentation";
                    if (info.TryGetProperty("version", out var versionProp))
                        _documentVersion = versionProp.GetString() ?? "1.0";
                }
                
                pdf.DocumentInformation.Title = _documentTitle;
                pdf.DocumentInformation.Author = "NIBankECheck System";
                pdf.DocumentInformation.Subject = "API Reference";
                pdf.DocumentInformation.Keywords = "API, Swagger, Documentation";

                AddCoverPage(pdf, swaggerDoc);
                AddPlaceholderTableOfContents(pdf, swaggerDoc);
                AddDataModels(pdf, swaggerDoc);
                AddApiEndpointsByController(pdf, swaggerDoc);
                UpdateTableOfContents(pdf, swaggerDoc);
                
                // ✅ 添加頁眉、頁腳和AI助手提示
                AddHeadersFootersAndAssistant(pdf);

                using var ms = new MemoryStream();
                pdf.SaveToStream(ms);
                return ms.ToArray();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ PDF 產生失敗: {ex.Message}");
                throw;
            }
        }

        private void AddSchemaLink(PdfPageBase currentPage, string schemaName, PointF position, string prefix = "")
        {
            try
            {
                float currentX = position.X;

                if (!string.IsNullOrEmpty(prefix))
                {
                    currentPage.Canvas.DrawString(prefix, _chineseSmallFont!,
                        PdfBrushes.Black, new PointF(currentX, position.Y));
                    var prefixSize = _chineseSmallFont!.MeasureString(prefix);
                    currentX += prefixSize.Width;
                }

                // 繪製藍色可點擊文字
                currentPage.Canvas.DrawString(schemaName, _chineseSmallFont!,
                    PdfBrushes.Blue, new PointF(currentX, position.Y));

                var textSize = _chineseSmallFont!.MeasureString(schemaName);
                RectangleF linkRect = new RectangleF(currentX, position.Y, textSize.Width, textSize.Height);

                // 繪製底線
                currentPage.Canvas.DrawLine(new PdfPen(PdfBrushes.Blue, 0.5f),
                    new PointF(linkRect.Left, linkRect.Bottom),
                    new PointF(linkRect.Right, linkRect.Bottom));

                // ✅ 如果有註冊的目的地,建立連結
                if (_schemaDestinations.ContainsKey(schemaName))
                {
                    try
                    {
                        PdfDestination dest = _schemaDestinations[schemaName];
                        PdfGoToAction action = new PdfGoToAction(dest);
                        PdfActionAnnotation linkAnnotation = new PdfActionAnnotation(linkRect, action);
                        linkAnnotation.Border = new PdfAnnotationBorder(0);
                        linkAnnotation.Color = Color.Blue;

                        (currentPage as PdfNewPage)?.Annotations.Add(linkAnnotation);
                        Console.WriteLine($"✅ 成功建立連結: {schemaName}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ 建立連結失敗 {schemaName}: {ex.Message}");
                    }
                }
                else
                {
                    Console.WriteLine($"⚠️ Schema {schemaName} 尚未註冊目的地");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 處理 Schema 連結失敗: {ex.Message}");
                currentPage.Canvas.DrawString($"{prefix}{schemaName}", _chineseSmallFont!,
                    PdfBrushes.Black, position);
            }
        }

        private void AddDataModels(PdfDocument pdf, JsonDocument swaggerDoc)
        {
            try
            {
                if (!swaggerDoc.RootElement.TryGetProperty("components", out var components) ||
                    !components.TryGetProperty("schemas", out var schemas)) return;

                PdfPageBase page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                float y = 40;

                page.Canvas.DrawString("資料模型", _chineseHeaderFont!, PdfBrushes.Black, new PointF(40, y));
                y += 50;

                foreach (var schema in schemas.EnumerateObject())
                {
                    if (y > page.Canvas.ClientSize.Height - 100)
                    {
                        page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                        y = 40;
                    }

                    // ✅ 建立並註冊目的地
                    try
                    {
                        PdfDestination dest = new PdfDestination(page);
                        dest.Location = new PointF(50, y);
                        dest.Mode = PdfDestinationMode.FitH;

                        _schemaDestinations[schema.Name] = dest;
                        Console.WriteLine($"✅ 註冊 Schema 目的地: {schema.Name}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ 註冊目的地失敗 {schema.Name}: {ex.Message}");
                    }

                    PdfBrush modelBrush = new PdfSolidBrush(new PdfRGBColor(155, 89, 182));
                    page.Canvas.DrawRectangle(modelBrush, new RectangleF(50, y,
                        page.Canvas.ClientSize.Width - 100, 30));
                    page.Canvas.DrawString(schema.Name, _chineseBodyFont!,
                        PdfBrushes.White, new PointF(60, y + 7));

                    y += 40;

                    if (schema.Value.TryGetProperty("properties", out var properties))
                    {
                        foreach (var prop in properties.EnumerateObject())
                        {
                            if (y > page.Canvas.ClientSize.Height - 50)
                            {
                                page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                                y = 40;
                            }

                            var propType = prop.Value.TryGetProperty("type", out var t)
                                ? (t.GetString() ?? "object") : "object";

                            var propDesc = prop.Value.TryGetProperty("description", out var d)
                                ? (d.GetString() ?? "") : "";

                            var propLine = $"• {prop.Name}: {propType}";
                            if (!string.IsNullOrEmpty(propDesc))
                            {
                                propLine += $" - {propDesc}";
                            }

                            page.Canvas.DrawString(propLine,
                                _chineseBodyFont!, PdfBrushes.Black, new PointF(70, y));
                            y += 20;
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

        private void AddCoverPage(PdfDocument pdf, JsonDocument swaggerDoc)
        {
            PdfPageBase page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(0));

            PdfBrush backgroundBrush = new PdfSolidBrush(new PdfRGBColor(41, 128, 185));
            page.Canvas.DrawRectangle(backgroundBrush, new RectangleF(0, 0,
                page.Canvas.ClientSize.Width, page.Canvas.ClientSize.Height));

            string title = "API Documentation";
            string version = "1.0";

            if (swaggerDoc.RootElement.TryGetProperty("info", out var info))
            {
                if (info.TryGetProperty("title", out var titleProp))
                    title = titleProp.GetString() ?? title;
                if (info.TryGetProperty("version", out var versionProp))
                    version = versionProp.GetString() ?? version;
            }

            PdfStringFormat centerFormat = new PdfStringFormat
            {
                Alignment = PdfTextAlignment.Center,
                LineAlignment = PdfVerticalAlignment.Middle
            };

            float centerY = page.Canvas.ClientSize.Height / 2;

            page.Canvas.DrawString(title, _chineseTitleFont!,
                PdfBrushes.White, new PointF(page.Canvas.ClientSize.Width / 2, centerY - 50), centerFormat);

            page.Canvas.DrawString($"版本 {version}", _chineseHeaderFont!,
                PdfBrushes.White, new PointF(page.Canvas.ClientSize.Width / 2, centerY + 20), centerFormat);

            page.Canvas.DrawString($"產生日期: {DateTime.Now:yyyy-MM-dd HH:mm}", _chineseBodyFont!,
                PdfBrushes.White, new PointF(page.Canvas.ClientSize.Width / 2, centerY + 60), centerFormat);
        }

        // ✅ 新增方法：建立佔位目錄頁
        private void AddPlaceholderTableOfContents(PdfDocument pdf, JsonDocument swaggerDoc)
        {
            try
            {
                if (!swaggerDoc.RootElement.TryGetProperty("paths", out var paths)) return;

                var controllerGroups = GroupPathsByController(paths);
                
                // 計算需要多少頁目錄
                int estimatedLines = 3; // 標題 + 資料模型
                foreach (var group in controllerGroups)
                {
                    estimatedLines += 2; // Controller 標題 + 間距
                    estimatedLines += group.Value.Count; // API 路徑
                }

                int estimatedPages = (estimatedLines * 20 / 700) + 1; // 每頁約 35 行，每行 20 點高

                // 建立佔位頁面
                for (int i = 0; i < estimatedPages; i++)
                {
                    PdfPageBase page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                    
                    // ✅ 註冊第一頁目錄的目的地
                    if (i == 0 && _tocDestination == null)
                    {
                        _tocDestination = new PdfDestination(page);
                        _tocDestination.Location = new PointF(40, 40);
                        _tocDestination.Mode = PdfDestinationMode.FitH;
                        Console.WriteLine("✅ 註冊目錄頁目的地");
                    }
                    
                    if (i == 0)
                    {
                        page.Canvas.DrawString("目錄", _chineseHeaderFont!, 
                            PdfBrushes.Black, new PointF(40, 40));
                        page.Canvas.DrawString("正在產生...", _chineseSmallFont!, 
                            PdfBrushes.Gray, new PointF(40, 100));
                    }
                }

                Console.WriteLine($"✅ 建立 {estimatedPages} 頁佔位目錄");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 建立佔位目錄失敗: {ex.Message}");
            }
        }

        // ✅ 新增方法：更新目錄內容
        private void UpdateTableOfContents(PdfDocument pdf, JsonDocument swaggerDoc)
        {
            try
            {
                if (!swaggerDoc.RootElement.TryGetProperty("paths", out var paths)) return;

                // 假設目錄從第 2 頁開始（第 1 頁是封面）
                int tocStartIndex = 1;
                int currentPageIndex = tocStartIndex;
                PdfPageBase page = pdf.Pages[currentPageIndex];
                
                // 清除現有內容
                page.Canvas.DrawRectangle(PdfBrushes.White, 
                    new RectangleF(0, 0, page.Canvas.ClientSize.Width, page.Canvas.ClientSize.Height));

                float y = 40;

                page.Canvas.DrawString("目錄", _chineseHeaderFont!, PdfBrushes.Black, new PointF(40, y));
                y += 50;

                // ✅ 添加「資料模型」章節連結
                if (_schemaDestinations.Count > 0)
                {
                    if (y > page.Canvas.ClientSize.Height - 80)
                    {
                        currentPageIndex++;
                        if (currentPageIndex < pdf.Pages.Count)
                        {
                            page = pdf.Pages[currentPageIndex];
                            page.Canvas.DrawRectangle(PdfBrushes.White, 
                                new RectangleF(0, 0, page.Canvas.ClientSize.Width, page.Canvas.ClientSize.Height));
                        }
                        y = 40;
                    }

                    string dataModelText = "▸ 資料模型";
                    var textSize = _chineseBodyFont!.MeasureString(dataModelText);
                    
                    page.Canvas.DrawString(dataModelText, _chineseBodyFont!,
                        PdfBrushes.Blue, new PointF(50, y));

                    var firstSchema = _schemaDestinations.First().Value;
                    RectangleF linkRect = new RectangleF(50, y, textSize.Width, textSize.Height);
                    
                    // ✅ 確保使用與 AddSchemaLink 完全相同的方式
                    PdfGoToAction action = new PdfGoToAction(firstSchema);
                    PdfActionAnnotation linkAnnotation = new PdfActionAnnotation(linkRect, action);
                    linkAnnotation.Border = new PdfAnnotationBorder(0);
                    linkAnnotation.Color = Color.Blue;
                    
                    // ✅ 關鍵：強制轉換為 PdfNewPage
                    if (page is PdfNewPage newPage)
                    {
                        newPage.Annotations.Add(linkAnnotation);
                    }

                    page.Canvas.DrawLine(new PdfPen(PdfBrushes.Blue, 0.5f),
                        new PointF(linkRect.Left, linkRect.Bottom),
                        new PointF(linkRect.Right, linkRect.Bottom));

                    y += 30;
                }

                // ✅ 添加 API 端點章節
                var controllerGroups = GroupPathsByController(paths);

                foreach (var group in controllerGroups.OrderBy(g => g.Key))
                {
                    if (y > page.Canvas.ClientSize.Height - 80)
                    {
                        currentPageIndex++;
                        if (currentPageIndex < pdf.Pages.Count)
                        {
                            page = pdf.Pages[currentPageIndex];
                            page.Canvas.DrawRectangle(PdfBrushes.White, 
                                new RectangleF(0, 0, page.Canvas.ClientSize.Width, page.Canvas.ClientSize.Height));
                        }
                        y = 40;
                    }

                    // Controller 標題
                    string controllerText = $"▸ {group.Key}";
                    var controllerTextSize = _chineseBodyFont!.MeasureString(controllerText);
                    
                    page.Canvas.DrawString(controllerText, _chineseBodyFont!,
                        PdfBrushes.Blue, new PointF(50, y));

                    if (_controllerDestinations.ContainsKey(group.Key))
                    {
                        RectangleF linkRect = new RectangleF(50, y, controllerTextSize.Width, controllerTextSize.Height);
                        
                        PdfDestination dest = _controllerDestinations[group.Key];
                        PdfGoToAction action = new PdfGoToAction(dest);
                        PdfActionAnnotation linkAnnotation = new PdfActionAnnotation(linkRect, action);
                        linkAnnotation.Border = new PdfAnnotationBorder(0);
                        linkAnnotation.Color = Color.Blue;
                        
                        // ✅ 關鍵：強制轉換為 PdfNewPage
                        if (page is PdfNewPage newPage)
                        {
                            newPage.Annotations.Add(linkAnnotation);
                        }

                        page.Canvas.DrawLine(new PdfPen(PdfBrushes.Blue, 0.5f),
                            new PointF(linkRect.Left, linkRect.Bottom),
                            new PointF(linkRect.Right, linkRect.Bottom));

                        Console.WriteLine($"✅ 更新目錄 Controller 連結: {group.Key}, Page Type: {page.GetType().Name}");
                    }

                    y += 25;

                    // API 跪徑
                    foreach (var pathName in group.Value)
                    {
                        if (y > page.Canvas.ClientSize.Height - 80)
                        {
                            currentPageIndex++;
                            if (currentPageIndex < pdf.Pages.Count)
                            {
                                page = pdf.Pages[currentPageIndex];
                                page.Canvas.DrawRectangle(PdfBrushes.White, 
                                    new RectangleF(0, 0, page.Canvas.ClientSize.Width, page.Canvas.ClientSize.Height));
                            }
                            y = 40;
                        }

                        // 取得 summary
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
                        var pathTextSize = _chineseSmallFont!.MeasureString(pathText);

                        page.Canvas.DrawString(pathText, _chineseSmallFont!,
                            PdfBrushes.Blue, new PointF(70, y));

                        string endpointKey = $"{group.Key}|{pathName}";
                        if (_apiEndpointDestinations.ContainsKey(endpointKey))
                        {
                            RectangleF linkRect = new RectangleF(70, y, pathTextSize.Width, pathTextSize.Height);
                            
                            PdfDestination dest = _apiEndpointDestinations[endpointKey];
                            PdfGoToAction action = new PdfGoToAction(dest);
                            PdfActionAnnotation linkAnnotation = new PdfActionAnnotation(linkRect, action);
                            linkAnnotation.Border = new PdfAnnotationBorder(0);
                            linkAnnotation.Color = Color.Blue;
                            
                            // ✅ 關鍵：強制轉換為 PdfNewPage
                            if (page is PdfNewPage newPage)
                            {
                                newPage.Annotations.Add(linkAnnotation);
                            }

                            page.Canvas.DrawLine(new PdfPen(PdfBrushes.Blue, 0.5f),
                                new PointF(linkRect.Left, linkRect.Bottom),
                                new PointF(linkRect.Right, linkRect.Bottom));
                        }

                        // 顯示 summary
                        if (!string.IsNullOrEmpty(summary))
                        {
                            float summaryX = 320;
                            string displaySummary = summary.Length > 35 ? summary.Substring(0, 32) + "..." : summary;
                            
                            page.Canvas.DrawString(displaySummary, _chineseSmallFont!,
                                PdfBrushes.Gray, new PointF(summaryX, y));
                        }

                        y += 20;
                    }

                    y += 10;
                }

                Console.WriteLine("✅ 目錄更新完成");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 更新目錄失敗: {ex.Message}");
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

        private void AddApiEndpointsByController(PdfDocument pdf, JsonDocument swaggerDoc)
        {
            if (!swaggerDoc.RootElement.TryGetProperty("paths", out var paths)) return;

            var methodFont = new PdfTrueTypeFont(new Font("Arial", 12, FontStyle.Bold));
            var controllerGroups = GroupPathsByController(paths);

            foreach (var group in controllerGroups.OrderBy(g => g.Key))
            {
                PdfPageBase page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                float y = 40;

                // ✅ 在繪製 Controller 標題前,註冊目的地
                try
                {
                    PdfDestination dest = new PdfDestination(page);
                    dest.Location = new PointF(40, y);
                    dest.Mode = PdfDestinationMode.FitH;

                    _controllerDestinations[group.Key] = dest;
                    Console.WriteLine($"✅ 註冊 Controller 目的地: {group.Key}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ 註冊 Controller 目的地失敗 {group.Key}: {ex.Message}");
                }

                PdfBrush controllerBrush = new PdfSolidBrush(new PdfRGBColor(142, 68, 173));
                page.Canvas.DrawRectangle(controllerBrush, new RectangleF(40, y,
                    page.Canvas.ClientSize.Width - 80, 40));

                page.Canvas.DrawString($"📁 {group.Key} Controller", _chineseHeaderFont!,
                    PdfBrushes.White, new PointF(50, y + 10));
                y += 55;

                foreach (var pathName in group.Value)
                {
                    if (y > page.Canvas.ClientSize.Height - 150)
                    {
                        page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                        y = 40;
                    }

                    if (!paths.TryGetProperty(pathName, out var pathItem)) continue;

                    // ✅ 在繪製 API 跪前,註冊目的地
                    try
                    {
                        PdfDestination dest = new PdfDestination(page);
                        dest.Location = new PointF(40, y);
                        dest.Mode = PdfDestinationMode.FitH;

                        string endpointKey = $"{group.Key}|{pathName}";
                        _apiEndpointDestinations[endpointKey] = dest;
                        Console.WriteLine($"✅ 註冊 API 端點目的地: {pathName}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ 註冊 API 端點目的地失敗 {pathName}: {ex.Message}");
                    }

                    PdfBrush headerBrush = new PdfSolidBrush(new PdfRGBColor(52, 152, 219));
                    page.Canvas.DrawRectangle(headerBrush, new RectangleF(40, y,
                        page.Canvas.ClientSize.Width - 80, 30));

                    page.Canvas.DrawString(pathName, _chineseBodyFont!,
                        PdfBrushes.White, new PointF(50, y + 8));
                    y += 40;

                    foreach (var method in pathItem.EnumerateObject())
                    {
                        if (y > page.Canvas.ClientSize.Height - 150)
                        {
                            page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                            y = 40;
                        }

                        var methodColor = GetMethodColor(method.Name.ToUpper());
                        PdfBrush methodBrush = new PdfSolidBrush(methodColor);

                        page.Canvas.DrawRectangle(methodBrush, new RectangleF(50, y, 60, 25));
                        page.Canvas.DrawString(method.Name.ToUpper(), methodFont,
                            PdfBrushes.White, new PointF(55, y + 5));

                        if (method.Value.TryGetProperty("summary", out var summary))
                        {
                            var summaryText = summary.GetString() ?? "";
                            if (!string.IsNullOrEmpty(summaryText))
                            {
                                page.Canvas.DrawString(summaryText, _chineseBodyFont!,
                                    PdfBrushes.Black, new PointF(120, y + 5));
                            }
                        }
                        y += 35;

                        if (method.Value.TryGetProperty("description", out var desc))
                        {
                            var descText = desc.GetString() ?? "";
                            if (!string.IsNullOrEmpty(descText))
                            {
                                page.Canvas.DrawString($"描述: {descText}", _chineseSmallFont!,
                                    PdfBrushes.DarkGray, new RectangleF(60, y, 450, 50));
                                y += 25;
                            }
                        }

                        if (method.Value.TryGetProperty("parameters", out var parameters))
                        {
                            if (parameters.ValueKind == JsonValueKind.Array)
                            {
                                var paramCount = parameters.GetArrayLength();
                                if (paramCount > 0)
                                {
                                    (page, y) = AddParametersTable(pdf, page, parameters, y);
                                }
                            }
                        }
                        else if (method.Value.TryGetProperty("requestBody", out var requestBody))
                        {
                            (page, y) = AddRequestBodyInfo(pdf, page, requestBody, y);
                        }

                        if (method.Value.TryGetProperty("responses", out var responses))
                        {
                            if (responses.ValueKind == JsonValueKind.Object)
                            {
                                (page, y) = AddResponsesTable(pdf, page, responses, y);
                            }
                        }

                        y += 20;
                    }

                    y += 10;
                }
            }
        }

        private (PdfPageBase page, float y) AddRequestBodyInfo(PdfDocument pdf, PdfPageBase page, JsonElement requestBody, float y)
        {
            try
            {
                if (y > page.Canvas.ClientSize.Height - 150)
                {
                    page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                    y = 40;
                }

                page.Canvas.DrawString("請求內容:", _chineseBodyFont!, PdfBrushes.Black, new PointF(60, y));
                y += 20;

                if (requestBody.TryGetProperty("description", out var desc))
                {
                    var descText = desc.GetString() ?? "";
                    if (!string.IsNullOrEmpty(descText))
                    {
                        page.Canvas.DrawString($"  {descText}", _chineseSmallFont!,
                            PdfBrushes.DarkGray, new PointF(70, y));
                        y += 20;
                    }
                }

                if (requestBody.TryGetProperty("required", out var required))
                {
                    page.Canvas.DrawString($"  必填: {(required.GetBoolean() ? "是" : "否")}", _chineseSmallFont!,
                        PdfBrushes.Black, new PointF(70, y));
                    y += 20;
                }

                if (requestBody.TryGetProperty("content", out var content))
                {
                    foreach (var contentType in content.EnumerateObject())
                    {
                        if (y > page.Canvas.ClientSize.Height - 50)
                        {
                            page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                            y = 40;
                        }

                        page.Canvas.DrawString($"  Content-Type: {contentType.Name}", _chineseSmallFont!,
                            PdfBrushes.DarkBlue, new PointF(70, y));
                        y += 20;

                        if (contentType.Value.TryGetProperty("schema", out var schema))
                        {
                            if (schema.TryGetProperty("$ref", out var refProp))
                            {
                                var refValue = refProp.GetString() ?? "";
                                var modelName = refValue.Split('/').LastOrDefault() ?? refValue;

                                AddSchemaLink(page, modelName, new PointF(80, y), "    Schema: ");
                                y += 20;
                            }
                        }
                    }
                }

                y += 10;
                return (page, y);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生請求內容資訊失敗: {ex.Message}");
                return (page, y + 20);
            }
        }

        private (PdfPageBase page, float y) AddParametersTable(PdfDocument pdf, PdfPageBase page, JsonElement parameters, float y)
        {
            try
            {
                if (y > page.Canvas.ClientSize.Height - 150)
                {
                    page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                    y = 40;
                }

                page.Canvas.DrawString("參數:", _chineseBodyFont!, PdfBrushes.Black, new PointF(60, y));
                y += 25;

                var paramArray = parameters.EnumerateArray().ToList();

                if (paramArray.Count == 0)
                {
                    page.Canvas.DrawString("  (無參數)", _chineseSmallFont!,
                        PdfBrushes.Gray, new PointF(70, y));
                    return (page, y + 25);
                }

                float tableX = 60;
                float tableWidth = 500;
                float rowHeight = 25;

                page.Canvas.DrawRectangle(PdfBrushes.LightGray,
                    new RectangleF(tableX, y, tableWidth, rowHeight));

                page.Canvas.DrawString("名稱", _chineseBodyFont!, PdfBrushes.Black,
                    new PointF(tableX + 5, y + 5));
                page.Canvas.DrawString("位置", _chineseBodyFont!, PdfBrushes.Black,
                    new PointF(tableX + 105, y + 5));
                page.Canvas.DrawString("類型", _chineseBodyFont!, PdfBrushes.Black,
                    new PointF(tableX + 170, y + 5));
                page.Canvas.DrawString("必填", _chineseBodyFont!, PdfBrushes.Black,
                    new PointF(tableX + 255, y + 5));
                page.Canvas.DrawString("說明", _chineseBodyFont!, PdfBrushes.Black,
                    new PointF(tableX + 310, y + 5));

                page.Canvas.DrawRectangle(new PdfPen(PdfBrushes.Gray, 0.5f),
                    new RectangleF(tableX, y, tableWidth, rowHeight));

                y += rowHeight;

                foreach (var param in paramArray)
                {
                    if (y > page.Canvas.ClientSize.Height - 50)
                    {
                        page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                        y = 40;
                    }

                    string name = param.TryGetProperty("name", out var n) ? (n.GetString() ?? "N/A") : "N/A";
                    string inParam = param.TryGetProperty("in", out var i) ? (i.GetString() ?? "N/A") : "N/A";

                    string paramType = "object";
                    bool isSchemaRef = false;
                    if (param.TryGetProperty("schema", out var schema))
                    {
                        if (schema.TryGetProperty("type", out var t))
                            paramType = t.GetString() ?? "object";
                        else if (schema.TryGetProperty("$ref", out var refProp))
                        {
                            var refValue = refProp.GetString() ?? "";
                            paramType = refValue.Split('/').LastOrDefault() ?? "object";
                            isSchemaRef = true;
                        }
                    }

                    string required = param.TryGetProperty("required", out var req)
                        ? (req.GetBoolean() ? "是" : "否") : "否";

                    string description = param.TryGetProperty("description", out var d)
                        ? (d.GetString() ?? "") : "";

                    page.Canvas.DrawRectangle(new PdfPen(PdfBrushes.Gray, 0.5f),
                        new RectangleF(tableX, y, tableWidth, rowHeight));

                    page.Canvas.DrawString(name.Length > 15 ? name.Substring(0, 12) + "..." : name,
                        _chineseSmallFont!, PdfBrushes.Black, new PointF(tableX + 5, y + 5));
                    page.Canvas.DrawString(inParam, _chineseSmallFont!, PdfBrushes.Black,
                        new PointF(tableX + 105, y + 5));

                    if (isSchemaRef && paramType.Length <= 12)
                    {
                        AddSchemaLink(page, paramType, new PointF(tableX + 170, y + 5));
                    }
                    else
                    {
                        page.Canvas.DrawString(paramType.Length > 12 ? paramType.Substring(0, 10) + "..." : paramType,
                            _chineseSmallFont!, PdfBrushes.Black, new PointF(tableX + 170, y + 5));
                    }

                    page.Canvas.DrawString(required, _chineseSmallFont!, PdfBrushes.Black,
                        new PointF(tableX + 255, y + 5));

                    if (description.Length > 25)
                        description = description.Substring(0, 22) + "...";
                    page.Canvas.DrawString(description, _chineseSmallFont!, PdfBrushes.Black,
                        new PointF(tableX + 310, y + 5));

                    y += rowHeight;
                }

                return (page, y + 20);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生參數表格失敗: {ex.Message}");
                return (page, y + 30);
            }
        }

        private (PdfPageBase page, float y) AddResponsesTable(PdfDocument pdf, PdfPageBase page, JsonElement responses, float y)
        {
            try
            {
                if (y > page.Canvas.ClientSize.Height - 100)
                {
                    page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                    y = 40;
                }

                page.Canvas.DrawString("回應:", _chineseBodyFont!, PdfBrushes.Black, new PointF(60, y));
                y += 25;

                var responseList = responses.EnumerateObject().ToList();

                if (responseList.Count == 0)
                {
                    page.Canvas.DrawString("  (無回應定義)", _chineseSmallFont!,
                        PdfBrushes.Gray, new PointF(70, y));
                    return (page, y + 25);
                }

                foreach (var response in responseList)
                {
                    if (y > page.Canvas.ClientSize.Height - 100)
                    {
                        page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                        y = 40;
                    }

                    PdfBrush statusBrush = response.Name.StartsWith("2")
                        ? new PdfSolidBrush(new PdfRGBColor(46, 204, 113))
                        : response.Name.StartsWith("4")
                        ? new PdfSolidBrush(new PdfRGBColor(243, 156, 18))
                        : new PdfSolidBrush(new PdfRGBColor(231, 76, 60));

                    page.Canvas.DrawRectangle(statusBrush, new RectangleF(70, y, 60, 20));
                    page.Canvas.DrawString(response.Name, _chineseSmallFont!,
                        PdfBrushes.White, new PointF(75, y + 4));

                    string description = "";
                    if (response.Value.TryGetProperty("description", out var desc))
                    {
                        description = desc.GetString() ?? "";
                    }

                    if (!string.IsNullOrEmpty(description))
                    {
                        page.Canvas.DrawString(description, _chineseSmallFont!,
                            PdfBrushes.Black, new PointF(140, y + 4));
                    }

                    y += 25;

                    if (response.Value.TryGetProperty("content", out var content))
                    {
                        foreach (var contentType in content.EnumerateObject())
                        {
                            if (y > page.Canvas.ClientSize.Height - 50)
                            {
                                page = pdf.Pages.Add(PdfPageSize.A4, new PdfMargins(40));
                                y = 40;
                            }

                            page.Canvas.DrawString($"    Content-Type: {contentType.Name}", _chineseSmallFont!,
                                PdfBrushes.DarkBlue, new PointF(80, y));
                            y += 18;

                            if (contentType.Value.TryGetProperty("schema", out var schema))
                            {
                                if (schema.TryGetProperty("$ref", out var refProp))
                                {
                                    var refValue = refProp.GetString() ?? "";
                                    var modelName = refValue.Split('/').LastOrDefault() ?? refValue;

                                    AddSchemaLink(page, modelName, new PointF(90, y), "      Schema: ");
                                    y += 18;
                                }
                                else if (schema.TryGetProperty("type", out var typeProp))
                                {
                                    page.Canvas.DrawString($"      Type: {typeProp.GetString()}", _chineseSmallFont!,
                                        PdfBrushes.Black, new PointF(90, y));
                                    y += 18;
                                }
                            }
                        }
                    }

                    y += 5;
                }

                return (page, y + 10);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 產生回應表格失敗: {ex.Message}");
                return (page, y + 30);
            }
        }

        private PdfRGBColor GetMethodColor(string method) => method switch
        {
            "GET" => new PdfRGBColor(39, 174, 96),
            "POST" => new PdfRGBColor(52, 152, 219),
            "PUT" => new PdfRGBColor(243, 156, 18),
            "DELETE" => new PdfRGBColor(231, 76, 60),
            "PATCH" => new PdfRGBColor(155, 89, 182),
            _ => new PdfRGBColor(127, 140, 141)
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

        private float MeasureTextHeight(string text, PdfTrueTypeFont font, float width)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            var lines = text.Split('\n').Length;
            return lines * (font.Height + 2);
        }

        // ✅ 新增方法: 為所有頁面添加頁碼
        private void AddPageNumbers(PdfDocument pdf)
        {
            try
            {
                int totalPages = pdf.Pages.Count;

                for (int i = 0; i < totalPages; i++)
                {
                    PdfPageBase page = pdf.Pages[i];

                    // ✅ 跳過封面頁（第一頁）
                    if (i == 0) continue;

                    // ✅ 計算頁碼文字
                    string pageNumberText = $"第 {i} 頁，共 {totalPages - 1} 頁";

                    // ✅ 測量文字大小以便置中對齊
                    var textSize = _chineseSmallFont!.MeasureString(pageNumberText);

                    // ✅ 計算頁碼位置（底部置中）
                    float pageWidth = page.Canvas.ClientSize.Width;
                    float pageHeight = page.Canvas.ClientSize.Height;
                    float x = (pageWidth - textSize.Width) / 2;
                    float y = pageHeight - 20; // 距離底部 20 點

                    // ✅ 繪製頁碼
                    page.Canvas.DrawString(pageNumberText, _chineseSmallFont!,
                        PdfBrushes.Gray, new PointF(x, y));

                    Console.WriteLine($"✅ 添加頁碼到第 {i} 頁");
                }

                Console.WriteLine($"✅ 完成添加頁碼，共處理 {totalPages - 1} 頁");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 添加頁碼失敗: {ex.Message}");
            }
        }

        // ✅ 添加頁眉
        private void AddPageHeader(PdfPageBase page, string sectionName, int pageNumber)
        {
            try
            {
                float pageWidth = page.Canvas.ClientSize.Width;
                float headerHeight = 25;
                float headerY = 10;

                // 繪製頁眉背景（淡藍色漸層）
                PdfLinearGradientBrush headerBrush = new PdfLinearGradientBrush(
                    new PointF(0, headerY),
                    new PointF(pageWidth, headerY),
                    new PdfRGBColor(240, 248, 255),
                    new PdfRGBColor(220, 235, 250)
                );
                page.Canvas.DrawRectangle(headerBrush, new RectangleF(40, headerY, pageWidth - 80, headerHeight));

                // 繪製頁眉邊框
                page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(180, 200, 220), 0.5f),
                    new RectangleF(40, headerY, pageWidth - 80, headerHeight));

                // 左側：文件標題
                page.Canvas.DrawString(_documentTitle, _chineseSmallFont!,
                    new PdfSolidBrush(new PdfRGBColor(60, 80, 100)),
                    new PointF(50, headerY + 7));

                // 右側：章節名稱
                var sectionSize = _chineseSmallFont!.MeasureString(sectionName);
                page.Canvas.DrawString(sectionName, _chineseSmallFont!,
                    new PdfSolidBrush(new PdfRGBColor(100, 120, 140)),
                    new PointF(pageWidth - 50 - sectionSize.Width, headerY + 7));

                // 繪製分隔線
                page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(180, 200, 220), 1f),
                    new PointF(40, headerY + headerHeight + 2),
                    new PointF(pageWidth - 40, headerY + headerHeight + 2));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ 添加頁眉失敗: {ex.Message}");
            }
        }

        // ✅ 改進的頁腳
private void AddPageFooter(PdfPageBase page, int pageNumber, int totalPages)
{
    try
    {
        float pageWidth = page.Canvas.ClientSize.Width;
        float pageHeight = page.Canvas.ClientSize.Height;
        float footerY = pageHeight - 30;
        float footerHeight = 25;

        // 繪製頁腳背景
        PdfLinearGradientBrush footerBrush = new PdfLinearGradientBrush(
            new PointF(0, footerY),
            new PointF(pageWidth, footerY),
            new PdfRGBColor(220, 235, 250),
            new PdfRGBColor(240, 248, 255)
        );
        page.Canvas.DrawRectangle(footerBrush, new RectangleF(40, footerY, pageWidth - 80, footerHeight));

        // 繪製頁腳邊框
        page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(180, 200, 220), 0.5f),
            new RectangleF(40, footerY, pageWidth - 80, footerHeight));

        // 繪製分隔線
        page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(180, 200, 220), 1f),
            new PointF(40, footerY - 2),
            new PointF(pageWidth - 40, footerY - 2));

        // 左側：產生日期
        string dateText = $"產生日期: {DateTime.Now:yyyy-MM-dd}";
        page.Canvas.DrawString(dateText, _chineseSmallFont!,
            new PdfSolidBrush(new PdfRGBColor(100, 120, 140)),
            new PointF(50, footerY + 6));

        // 中間：頁碼
        string pageNumberText = $"第 {pageNumber} 頁 / 共 {totalPages - 1} 頁";
        var pageNumSize = _chineseSmallFont!.MeasureString(pageNumberText);
        float centerX = (pageWidth - pageNumSize.Width) / 2;
        page.Canvas.DrawString(pageNumberText, _chineseSmallFont!,
            new PdfSolidBrush(new PdfRGBColor(60, 80, 100)),
            new PointF(centerX, footerY + 6));

        // 右側：版本號
        string versionText = $"v{_documentVersion}";
        var versionSize = _chineseSmallFont!.MeasureString(versionText);
        page.Canvas.DrawString(versionText, _chineseSmallFont!,
            new PdfSolidBrush(new PdfRGBColor(100, 120, 140)),
            new PointF(pageWidth - 50 - versionSize.Width, footerY + 6));
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ 添加頁腳失敗: {ex.Message}");
    }
}

// ✅ 添加 AI 助手提示框
private void AddAIAssistantTip(PdfPageBase page, string sectionName)
{
    try
    {
        float pageWidth = page.Canvas.ClientSize.Width;
        float tipWidth = 250;
        float tipHeight = 80;
        float tipX = pageWidth - tipWidth - 50;
        float tipY = 50;

        // 提示框背景（淡黃色）
        PdfSolidBrush tipBgBrush = new PdfSolidBrush(new PdfRGBColor(255, 251, 230));
        page.Canvas.DrawRectangle(tipBgBrush, new RectangleF(tipX, tipY, tipWidth, tipHeight));

        // 提示框邊框
        PdfPen tipBorderPen = new PdfPen(new PdfRGBColor(255, 200, 100), 2f);
        page.Canvas.DrawRectangle(tipBorderPen, new RectangleF(tipX, tipY, tipWidth, tipHeight));

        // 圖標（💡）
        page.Canvas.DrawString("💡", _chineseBodyFont!,
            new PdfSolidBrush(new PdfRGBColor(255, 165, 0)),
            new PointF(tipX + 10, tipY + 8));

        // 標題
        page.Canvas.DrawString("AI 助手提示", _chineseBodyFont!,
            new PdfSolidBrush(new PdfRGBColor(200, 100, 0)),
            new PointF(tipX + 40, tipY + 8));

        // 提示內容
        string tipText = GetAssistantTip(sectionName);
        page.Canvas.DrawString(tipText, _chineseSmallFont!,
            new PdfSolidBrush(new PdfRGBColor(80, 80, 80)),
            new RectangleF(tipX + 10, tipY + 30, tipWidth - 20, tipHeight - 35));
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ 添加 AI 助手提示失敗: {ex.Message}");
    }
}

// ✅ 添加浮水印
private void AddWatermark(PdfPageBase page, bool isDraft = false)
{
    try
    {
        if (!isDraft) return; // 非草稿不顯示浮水印

        float pageWidth = page.Canvas.ClientSize.Width;
        float pageHeight = page.Canvas.ClientSize.Height;

        // 設定浮水印文字
        string watermarkText = "DRAFT";
        PdfTrueTypeFont watermarkFont = new PdfTrueTypeFont(new Font("Arial", 80, FontStyle.Bold));

        // 計算文字大小
        var textSize = watermarkFont.MeasureString(watermarkText);

        // 保存畫布狀態
        page.Canvas.Save();

        // 移動到頁面中心
        page.Canvas.TranslateTransform(pageWidth / 2, pageHeight / 2);

        // 旋轉 45 度
        page.Canvas.RotateTransform(-45);

        // 繪製半透明浮水印
        PdfBrush watermarkBrush = new PdfSolidBrush(Color.FromArgb(30, 200, 200, 200));
        page.Canvas.DrawString(watermarkText, watermarkFont, watermarkBrush,
            new PointF(-textSize.Width / 2, -textSize.Height / 2));

        // 恢復畫布狀態
        page.Canvas.Restore();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ 添加浮水印失敗: {ex.Message}");
    }
}

// ✅ 輔助方法：判斷章節名稱
private string DetermineSectionName(int pageIndex, int totalPages)
{
    // 簡化邏輯：根據頁面索引估算章節
    if (pageIndex == 1) return "目錄";
    
    int estimatedTocPages = 2; // 估計目錄頁數
    int dataModelsStartPage = 1 + estimatedTocPages;
    
    // 可以根據實際情況調整
    if (pageIndex < dataModelsStartPage + 5)
        return "資料模型";
    else
        return "API 端點";
}

// ✅ 輔助方法：是否顯示 AI 助手
private bool ShouldShowAssistant(int pageIndex, string sectionName)
{
    // 在目錄頁和第一個內容頁顯示助手
    return pageIndex == 1 || pageIndex == 3;
}

// ✅ 輔助方法：取得 AI 助手提示內容
private string GetAssistantTip(string sectionName)
{
    return sectionName switch
    {
        "目錄" => "點擊藍色連結可快速跳轉到對應章節。使用 Alt+← 返回上一個位置。",
        "資料模型" => "此處列出所有 API 使用的數據模型結構。點擊藍色模型名稱可查看詳細定義。",
        "API 端點" => "每個端點都標示了 HTTP 方法、參數和回應格式。點擊連結可跳轉到相關資料模型。",
        _ => "使用目錄快速導航文件。所有藍色文字都可點擊跳轉。"
    };
}

// ✅ 新增方法：添加返回目錄按鈕
private void AddBackToTocButton(PdfPageBase page)
{
    try
    {
        if (_tocDestination == null) return;

        float pageWidth = page.Canvas.ClientSize.Width;
        float buttonWidth = 80;
        float buttonHeight = 25;
        float buttonX = pageWidth - buttonWidth - 50;
        float buttonY = 45;

        // 繪製按鈕背景（橙色漸層）
        PdfLinearGradientBrush buttonBrush = new PdfLinearGradientBrush(
            new PointF(buttonX, buttonY),
            new PointF(buttonX + buttonWidth, buttonY),
            new PdfRGBColor(255, 165, 0),
            new PdfRGBColor(255, 140, 0)
        );
        page.Canvas.DrawRectangle(buttonBrush, new RectangleF(buttonX, buttonY, buttonWidth, buttonHeight));

        // 繪製按鈕邊框
        PdfPen buttonBorder = new PdfPen(new PdfRGBColor(200, 100, 0), 1.5f);
        page.Canvas.DrawRectangle(buttonBorder, new RectangleF(buttonX, buttonY, buttonWidth, buttonHeight));

        // 繪製按鈕文字
        string buttonText = "↩ 返回目錄";
        var textSize = _chineseSmallFont!.MeasureString(buttonText);
        float textX = buttonX + (buttonWidth - textSize.Width) / 2;
        float textY = buttonY + (buttonHeight - textSize.Height) / 2;
        
        page.Canvas.DrawString(buttonText, _chineseSmallFont!,
            PdfBrushes.White, new PointF(textX, textY));

        // ✅ 建立可點擊區域
        RectangleF buttonRect = new RectangleF(buttonX, buttonY, buttonWidth, buttonHeight);
        PdfGoToAction action = new PdfGoToAction(_tocDestination);
        PdfActionAnnotation buttonAnnotation = new PdfActionAnnotation(buttonRect, action);
        buttonAnnotation.Border = new PdfAnnotationBorder(0);
        buttonAnnotation.Color = Color.Orange;

        if (page is PdfNewPage newPage)
        {
            newPage.Annotations.Add(buttonAnnotation);
            Console.WriteLine("✅ 添加返回目錄按鈕");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ 添加返回目錄按鈕失敗: {ex.Message}");
    }
}

// ✅ 修改 AddHeadersFootersAndAssistant 方法，添加返回按鈕
private void AddHeadersFootersAndAssistant(PdfDocument pdf)
{
    try
    {
        int totalPages = pdf.Pages.Count;

        for (int i = 0; i < totalPages; i++)
        {
            PdfPageBase page = pdf.Pages[i];

            // ✅ 跳過封面頁和目錄頁
            if (i == 0)
            {
                AddWatermark(page, isDraft: false);
                continue;
            }

            // ✅ 在目錄頁也跳過（目錄頁不需要返回按鈕）
            if (i <= 2) // 假設目錄佔 1-2 頁
            {
                continue;
            }

            string sectionName = DetermineSectionName(i, totalPages);

            AddPageHeader(page, sectionName, i);
            AddPageFooter(page, i, totalPages);

            // ✅ 添加返回目錄按鈕
            AddBackToTocButton(page);

            if (ShouldShowAssistant(i, sectionName))
            {
                AddAIAssistantTip(page, sectionName);
            }

            Console.WriteLine($"✅ 完成美化第 {i} 頁");
        }

        Console.WriteLine($"✅ 完成所有頁面美化，共處理 {totalPages} 頁");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ 頁面美化失敗: {ex.Message}");
    }
}
    }
}

#pragma warning restore CA1416