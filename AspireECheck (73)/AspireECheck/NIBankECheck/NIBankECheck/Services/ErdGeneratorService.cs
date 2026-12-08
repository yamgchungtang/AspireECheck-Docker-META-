// Ported off Spire.Pdf/Spire.Pdf.Graphics onto twPDF (twSharp.text.pdf) — see ErdGeneratorServiceSingle.cs's
// header for the full rationale (Spire.PDF requires a paid license and doesn't run on Linux without
// System.Drawing/GDI+) and ErdPdfCanvas.cs for the shared top-down-Y drawing wrapper used by GenerateErdPdf's
// direct-draw path below.
//
// GenerateErdSvg/GenerateCombinedErdSvg/CalculateLayout/GenerateCombinedSvg/GenerateSvg/GetSvgStyles/
// GenerateEntity/GenerateRelationships/GetEntityShortName/GetTypeName/ParseSvgDimensions are untouched: pure
// C#/LINQ/StringBuilder/regex, no Spire dependency.
//
// GenerateErdPdf (the direct-draw version, actually called by ErdController) was ported the same way as
// ErdGeneratorServiceSingle.cs's GenerateErdPdf: font-role variables (title/header/body/small x chinese/
// english = 8 PdfTrueTypeFont instances) collapsed down to two BaseFont instances (chineseFont/englishFont),
// with the original per-role point sizes (20/14/10/9) now passed explicitly at each draw call instead of
// baked into a dedicated font object — same visual sizes, fewer moving parts. chineseHeaderFont/
// chineseBodyFont were dead parameters in the original DrawErdDirectlyOnPdf (accepted but never read), so
// they have no equivalent here.
//
// GenerateErdPdf00 (the SVG-embedding version) is NOT called anywhere by ErdController (confirmed via grep —
// only GenerateErdPdf/GenerateErdSvg/GenerateCombinedErdSvg are), but it's still public API on a live
// DI-registered class, so it's ported too rather than dropped. Spire's PdfImage.FromStream(svgStream) has no
// twSharp equivalent; this uses the same twGraphics.SvgReader + twService.twCanvas + PdfTemplate technique
// TwPdfSvgAttachmentService.cs's DrawSVGOnPDF family already established for embedding SVG content into a
// PDF page. twCanvas's pdfStamper/pdfReader properties are only read for gradient brushes (see
// twPDFService.cs's InitialBrush) — this file's own hand-built SVG (see GetSvgStyles) only ever uses flat
// fills, so leaving them unset (null) here is safe. One behavioral simplification: the original's page-
// overflow fallback (AddSvgInfoAndEntityList) drew a running footer via a loop over every finished
// PdfDocument page after the fact; twSharp/iText-style writers only expose "the current page" as you go, so
// the footer here is drawn once, on whichever page is current when GenerateErdPdf00 finishes. Since the
// primary SVG-embed path essentially always succeeds (no gradients to trip up twCanvas) and this method isn't
// even wired to a controller endpoint, that only matters for the rare multi-page fallback case.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back.

using Microsoft.EntityFrameworkCore;
using System.Text;
using NIGateV3._1.Identity;
using Microsoft.EntityFrameworkCore.Metadata;
using twSharp.text;
using twSharp.text.pdf;
using twService;
using NIECheckCommon.Pdf; // ErdPdfCanvas moved here - see NIECheckCommon.Pdf.csproj header comment

namespace NIECheck.Services
{
    /// <summary>
    /// ERD (Entity Relationship Diagram) 生成器服務
    /// 從 DbContext 讀取實體定義並生成 SVG 或 PDF 格式的實體關聯圖
    /// </summary>
    public class ErdGeneratorService
    {
        private readonly Identity_DbContext _dbContext;
        private readonly Identity_DbContext _dbContextOut;
        private readonly ILogger<ErdGeneratorService> _logger;
        private readonly IFontExtra _fontExtra = new FontExtra();

        // SVG 配置
        private const int EntityWidth = 200;
        private const int EntityHeaderHeight = 40;
        private const int PropertyHeight = 25;
        private const int HorizontalSpacing = 250;
        private const int VerticalSpacing = 300;
        private const int Padding = 20;

        public ErdGeneratorService(
            Identity_DbContext dbContext,
            Identity_DbContext dbContextOut,
            ILogger<ErdGeneratorService> logger)
        {
            _dbContext = dbContext;
            _dbContextOut = dbContextOut;
            _logger = logger;
        }

        /// <summary>
        /// 生成 ERD SVG（預設進站資料庫）
        /// </summary>
        public string GenerateErdSvg()
        {
            return GenerateErdSvg("In");
        }

        /// <summary>
        /// 生成指定資料庫的 ERD SVG
        /// </summary>
        /// <param name="dbName">資料庫名稱：In（進站）或 Out（出站）</param>
        public string GenerateErdSvg(string dbName)
        {
            try
            {
                _logger.LogInformation("開始生成 {DbName} 資料庫 ERD...", dbName);

                DbContext context = dbName.ToLower() == "out" ? _dbContextOut : _dbContext;
                var model = context.Model;
                var entityTypes = model.GetEntityTypes().ToList();

                _logger.LogInformation($"發現 {entityTypes.Count} 個實體");

                var layout = CalculateLayout(entityTypes);
                var svg = GenerateSvg(entityTypes, layout, dbName);

                _logger.LogInformation("ERD SVG 生成成功");
                return svg;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD SVG 失敗");
                throw;
            }
        }

        /// <summary>
        /// 生成合併兩個資料庫的 ERD SVG
        /// </summary>
        public string GenerateCombinedErdSvg()
        {
            try
            {
                _logger.LogInformation("開始生成合併 ERD...");

                var inEntities = _dbContext.Model.GetEntityTypes().ToList();
                var outEntities = _dbContextOut.Model.GetEntityTypes().ToList();

                _logger.LogInformation($"進站資料庫: {inEntities.Count} 個實體, 出站資料庫: {outEntities.Count} 個實體");

                var svg = GenerateCombinedSvg(inEntities, outEntities);

                _logger.LogInformation("合併 ERD SVG 生成成功");
                return svg;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成合併 ERD SVG 失敗");
                throw;
            }
        }

        /// <summary>
        /// 生成 PDF 格式的 ERD（直接繪製版本）
        /// </summary>
        /// <param name="dbName">資料庫名稱：In（進站）、Out（出站）或 Combined（合併）</param>
        public byte[] GenerateErdPdf(string dbName = "In")
        {
            try
            {
                _logger.LogInformation("開始生成 {DbName} 資料庫 ERD PDF（直接繪製版本）...", dbName);

                BaseFont chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
                BaseFont englishFont = _fontExtra.GetBaseFont("Arial") ?? chineseFont;

                List<IEntityType> entities;
                string titleText;

                if (dbName.ToLower() == "combined")
                {
                    entities = new List<IEntityType>();
                    entities.AddRange(_dbContext.Model.GetEntityTypes());
                    entities.AddRange(_dbContextOut.Model.GetEntityTypes());
                    titleText = "NIECheck 完整資料庫實體關聯圖 (ERD)";
                }
                else if (dbName.ToLower() == "out")
                {
                    entities = _dbContextOut.Model.GetEntityTypes().ToList();
                    titleText = "NIECheck 出站資料庫實體關聯圖 (ERD)";
                }
                else
                {
                    entities = _dbContext.Model.GetEntityTypes().ToList();
                    titleText = "NIECheck 進站資料庫實體關聯圖 (ERD)";
                }

                byte[] pdfBytes = DrawErdDirectlyOnPdf(entities, titleText, dbName, chineseFont, englishFont);

                _logger.LogInformation("ERD PDF 生成成功，大小: {Size} bytes", pdfBytes.Length);
                return pdfBytes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD PDF 失敗: {Message}", ex.Message);
                return GenerateErrorPdf(dbName, ex);
            }
        }

        /// <summary>
        /// 從 SVG 內容解析寬度和高度
        /// </summary>
        private (float width, float height) ParseSvgDimensions(string svgContent)
        {
            try
            {
                var widthMatch = System.Text.RegularExpressions.Regex.Match(svgContent, @"width=""(\d+)""");
                var heightMatch = System.Text.RegularExpressions.Regex.Match(svgContent, @"height=""(\d+)""");

                if (widthMatch.Success && heightMatch.Success)
                {
                    float width = float.Parse(widthMatch.Groups[1].Value);
                    float height = float.Parse(heightMatch.Groups[1].Value);
                    return (width, height);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "解析 SVG 尺寸失敗");
            }

            return (800f, 600f);
        }

        /// <summary>
        /// 添加 SVG 資訊和實體列表（備用方案，用於 GenerateErdPdf00 的 SVG 嵌入失敗時）
        /// </summary>
        private void AddSvgInfoAndEntityList(Document document, ErdPdfCanvas canvas, string dbName, BaseFont chineseFont, BaseFont englishFont)
        {
            float y = 30;

            string title = dbName.ToLower() switch
            {
                "combined" => "NIBankECheck 完整資料庫 ERD",
                "out" => "NIBankECheck 出站資料庫 ERD",
                _ => "NIBankECheck 進站資料庫 ERD"
            };

            canvas.DrawString(title, chineseFont, 20, ErdPdfCanvas.DarkBlue, 30, y);
            y += 40;

            canvas.DrawString("此文件包含資料庫實體關聯圖", chineseFont, 10, ErdPdfCanvas.Black, 30, y);
            y += 25;

            canvas.DrawString("提示：", chineseFont, 14, ErdPdfCanvas.DarkBlue, 30, y);
            y += 25;

            canvas.DrawString("• 建議使用 SVG 版本以獲得最佳視覺化效果", chineseFont, 10, ErdPdfCanvas.Black, 40, y);
            y += 20;

            string svgLink = $"• 訪問 /api/erd/download-svg?db={dbName} 下載向量圖";
            canvas.DrawString(svgLink, chineseFont, 10, ErdPdfCanvas.Black, 40, y);
            y += 20;

            string previewLink = $"• 訪問 /api/erd/preview?db={dbName} 在瀏覽器預覽";
            canvas.DrawString(previewLink, chineseFont, 10, ErdPdfCanvas.Black, 40, y);
            y += 40;

            canvas.DrawString("資料庫實體清單", chineseFont, 14, ErdPdfCanvas.DarkBlue, 30, y);
            y += 30;

            List<IEntityType> entities = new List<IEntityType>();
            if (dbName.ToLower() == "combined")
            {
                entities.AddRange(_dbContext.Model.GetEntityTypes());
                entities.AddRange(_dbContextOut.Model.GetEntityTypes());
            }
            else
            {
                DbContext context = dbName.ToLower() == "out" ? _dbContextOut : _dbContext;
                entities = context.Model.GetEntityTypes().ToList();
            }

            float columnX = 30;
            float columnWidth = (canvas.PageWidth - 90) / 2;
            int columnCount = 0;

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                if (y > canvas.PageHeight - 60)
                {
                    document.NewPage();
                    y = 30;
                    columnCount = 0;
                    columnX = 30;
                }

                if (columnCount >= 20)
                {
                    columnX += columnWidth + 30;
                    columnCount = 0;
                    y = 30;
                }

                string entityName = GetEntityShortName(entity.Name);
                var properties = entity.GetProperties();
                var pkCount = properties.Count(p => p.IsPrimaryKey());
                var fkCount = properties.Count(p => p.IsForeignKey());

                canvas.DrawString($"• {entityName}", englishFont, 10, ErdPdfCanvas.Black, columnX, y);

                string stats = $"  ({properties.Count()} 欄位, {pkCount} PK, {fkCount} FK)";
                canvas.DrawString(stats, chineseFont, 10, ErdPdfCanvas.Gray, columnX + 120, y);

                y += 25;
                columnCount++;
            }
        }

        /// <summary>
        /// 添加 PDF 頁尾（支援中文，用於 GenerateErdPdf00）
        /// </summary>
        private void AddPdfFooterWithFont(ErdPdfCanvas canvas, string dbName, BaseFont chineseFont)
        {
            try
            {
                float footerY = canvas.PageHeight - 20;

                string dbText = $"資料庫: {dbName}";
                canvas.DrawString(dbText, chineseFont, 8, ErdPdfCanvas.Gray, 30, footerY);

                string pageText = "第 1 頁";
                float pageTextWidth = canvas.MeasureWidth(pageText, chineseFont, 8);
                canvas.DrawString(pageText, chineseFont, 8, ErdPdfCanvas.Gray, (canvas.PageWidth - pageTextWidth) / 2, footerY);

                string dateText = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                float dateTextWidth = canvas.MeasureWidth(dateText, chineseFont, 8);
                canvas.DrawString(dateText, chineseFont, 8, ErdPdfCanvas.Gray, canvas.PageWidth - dateTextWidth - 30, footerY);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "添加 PDF 頁尾失敗");
            }
        }

        /// <summary>
        /// 生成錯誤報告 PDF
        /// </summary>
        private byte[] GenerateErrorPdf(string dbName, Exception ex)
        {
            try
            {
                float pageWidth = 612, pageHeight = 792; // US Letter, matches Spire's implicit default page size

                using MemoryStream ms = new MemoryStream();
                Document document = new Document(new Rectangle(pageWidth, pageHeight), 0, 0, 0, 0);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);
                document.Open();

                PdfContentByte cb = writer.DirectContent;
                ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);

                BaseFont titleFont = _fontExtra.GetBaseFont("Arial");
                BaseFont bodyFont = _fontExtra.GetBaseFont("Arial");

                float y = 50;
                canvas.DrawString("❌ ERD 生成失敗", titleFont, 16, ErdPdfCanvas.Red, 50, y);
                y += 40;

                string errorInfo = $"資料庫: {dbName}\n\n" +
                                  $"錯誤訊息:\n{ex.Message}\n\n" +
                                  $"錯誤類型: {ex.GetType().Name}\n\n" +
                                  $"時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n" +
                                  $"建議:\n" +
                                  $"1. 檢查資料庫連線是否正常\n" +
                                  $"2. 確認 DbContext 已正確設定\n" +
                                  $"3. 嘗試使用 SVG 格式: /api/erd/download-svg?db={dbName}";

                canvas.DrawMultilineString(errorInfo, bodyFont, 10, ErdPdfCanvas.Black, 50, y, 14);

                document.Close();
                return ms.ToArray();
            }
            catch
            {
                return Array.Empty<byte>();
            }
        }

        /// <summary>
        /// 生成合併的 SVG（左右分欄顯示兩個資料庫）
        /// </summary>
        private string GenerateCombinedSvg(List<IEntityType> inEntities, List<IEntityType> outEntities)
        {
            var sb = new StringBuilder();

            var inLayout = CalculateLayout(inEntities);
            var outLayout = CalculateLayout(outEntities);

            int inMaxX = inLayout.Any() ? inLayout.Values.Max(v => v.x) + EntityWidth + Padding * 2 : 0;
            int outMaxX = outLayout.Any() ? outLayout.Values.Max(v => v.x) + EntityWidth + Padding * 2 : 0;
            int totalWidth = inMaxX + outMaxX + 100;

            int maxY = Math.Max(
                inLayout.Any() ? inLayout.Values.Max(v => v.y) + 400 : 0,
                outLayout.Any() ? outLayout.Values.Max(v => v.y) + 400 : 0
            );

            var adjustedOutLayout = outLayout.ToDictionary(
                kvp => kvp.Key,
                kvp => (x: kvp.Value.x + inMaxX + 50, y: kvp.Value.y)
            );

            sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{totalWidth}"" height=""{maxY}"" viewBox=""0 0 {totalWidth} {maxY}"">");

            sb.AppendLine(GetSvgStyles());

            sb.AppendLine($@"<text x=""{totalWidth / 2}"" y=""30"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 20px; font-weight: bold; fill: #333;"">NIBankECheck 完整資料庫實體關聯圖 (ERD)</text>");

            sb.AppendLine($@"<text x=""{inMaxX / 2}"" y=""70"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 16px; font-weight: bold; fill: #2196F3;"">進站資料庫 (In)</text>");
            sb.AppendLine($@"<line x1=""20"" y1=""80"" x2=""{inMaxX - 20}"" y2=""80"" stroke=""#2196F3"" stroke-width=""2"" />");

            sb.AppendLine($@"<text x=""{inMaxX + 50 + outMaxX / 2}"" y=""70"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 16px; font-weight: bold; fill: #FF9800;"">出站資料庫 (Out)</text>");
            sb.AppendLine($@"<line x1=""{inMaxX + 70}"" y1=""80"" x2=""{totalWidth - 20}"" y2=""80"" stroke=""#FF9800"" stroke-width=""2"" />");

            sb.AppendLine(GenerateRelationships(inEntities, inLayout));
            sb.AppendLine(GenerateRelationships(outEntities, adjustedOutLayout));

            foreach (var entityType in inEntities.OrderBy(e => e.Name))
            {
                if (inLayout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateEntity(entityType, position.x, position.y + 100));
                }
            }

            foreach (var entityType in outEntities.OrderBy(e => e.Name))
            {
                if (adjustedOutLayout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateEntity(entityType, position.x, position.y + 100));
                }
            }

            sb.AppendLine("</svg>");

            return sb.ToString();
        }

        private Dictionary<string, (int x, int y)> CalculateLayout(List<IEntityType> entityTypes)
        {
            var layout = new Dictionary<string, (int x, int y)>();
            int columns = (int)Math.Ceiling(Math.Sqrt(entityTypes.Count));
            int currentColumn = 0;
            int currentRow = 0;

            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                int x = Padding + currentColumn * HorizontalSpacing;
                int y = Padding + currentRow * VerticalSpacing;

                layout[entityType.Name] = (x, y);

                currentColumn++;
                if (currentColumn >= columns)
                {
                    currentColumn = 0;
                    currentRow++;
                }
            }

            return layout;
        }

        private string GenerateSvg(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout, string dbName)
        {
            var sb = new StringBuilder();

            int maxX = layout.Values.Max(v => v.x) + EntityWidth + Padding * 2;
            int maxY = layout.Values.Max(v => v.y) + 400;

            sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{maxX}"" height=""{maxY}"" viewBox=""0 0 {maxX} {maxY}"">");

            sb.AppendLine(GetSvgStyles());

            string title = dbName.ToLower() == "out"
                ? "NIECheck 出站資料庫實體關聯圖 (ERD)"
                : "NIBankECheck 進站資料庫實體關聯圖 (ERD)";

            sb.AppendLine($@"<text x=""{maxX / 2}"" y=""30"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 20px; font-weight: bold; fill: #333;"">{title}</text>");

            sb.AppendLine(GenerateRelationships(entityTypes, layout));

            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateEntity(entityType, position.x, position.y));
                }
            }

            sb.AppendLine("</svg>");

            return sb.ToString();
        }

        private string GetSvgStyles()
        {
            return @"<defs>
    <style>
        .entity-box { fill: #f0f8ff; stroke: #4682b4; stroke-width: 2; }
        .entity-header { fill: #4682b4; }
        .entity-name { fill: white; font-family: 'Microsoft JhengHei', Arial, sans-serif; font-size: 14px; font-weight: bold; }
        .property-text { fill: #333; font-family: 'Microsoft JhengHei', 'Courier New', monospace; font-size: 11px; }
        .pk-property { fill: #ff6b6b; font-weight: bold; }
        .fk-property { fill: #4ecdc4; }
        .relationship-line { stroke: #666; stroke-width: 1.5; fill: none; marker-end: url(#arrowhead); }
        .relationship-label { fill: #666; font-family: Arial, sans-serif; font-size: 10px; }
    </style>
    <marker id=""arrowhead"" markerWidth=""10"" markerHeight=""10"" refX=""9"" refY=""3"" orient=""auto"">
        <polygon points=""0 0, 10 3, 0 6"" fill=""#666"" />
    </marker>
</defs>";
        }

        private string GenerateEntity(IEntityType entityType, int x, int y)
        {
            var sb = new StringBuilder();
            var properties = entityType.GetProperties().ToList();

            int entityHeight = EntityHeaderHeight + properties.Count * PropertyHeight + 10;

            sb.AppendLine($@"<g id=""{GetEntityShortName(entityType.Name)}"" transform=""translate({x}, {y})"">");

            sb.AppendLine($@"<rect class=""entity-box"" width=""{EntityWidth}"" height=""{entityHeight}"" rx=""5"" />");

            sb.AppendLine($@"<rect class=""entity-header"" width=""{EntityWidth}"" height=""{EntityHeaderHeight}"" rx=""5"" />");
            sb.AppendLine($@"<rect class=""entity-header"" width=""{EntityWidth}"" height=""{EntityHeaderHeight / 2}"" />");

            string entityName = GetEntityShortName(entityType.Name);
            sb.AppendLine($@"<text class=""entity-name"" x=""{EntityWidth / 2}"" y=""{EntityHeaderHeight / 2 + 5}"" text-anchor=""middle"">{entityName}</text>");

            int currentY = EntityHeaderHeight + 5;
            foreach (var property in properties)
            {
                string propertyClass = "property-text";
                string icon = "○";

                if (property.IsPrimaryKey())
                {
                    propertyClass = "pk-property";
                    icon = "🔑";
                }
                else if (property.IsForeignKey())
                {
                    propertyClass = "fk-property";
                    icon = "🔗";
                }

                string propertyText = $"{icon} {property.Name}: {GetTypeName(property.ClrType)}";
                if (!property.IsNullable && !property.IsPrimaryKey())
                {
                    propertyText += " *";
                }

                sb.AppendLine($@"<text class=""{propertyClass}"" x=""10"" y=""{currentY + 15}"">{propertyText}</text>");
                currentY += PropertyHeight;
            }

            sb.AppendLine("</g>");

            return sb.ToString();
        }

        private string GenerateRelationships(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout)
        {
            var sb = new StringBuilder();
            var processedRelationships = new HashSet<string>();

            foreach (var entityType in entityTypes)
            {
                var foreignKeys = entityType.GetForeignKeys();

                foreach (var fk in foreignKeys)
                {
                    string relationshipKey = $"{fk.DeclaringEntityType.Name}->{fk.PrincipalEntityType.Name}";

                    if (processedRelationships.Contains(relationshipKey))
                        continue;

                    processedRelationships.Add(relationshipKey);

                    if (layout.TryGetValue(fk.DeclaringEntityType.Name, out var fromPos) &&
                        layout.TryGetValue(fk.PrincipalEntityType.Name, out var toPos))
                    {
                        int fromX = fromPos.x + EntityWidth / 2;
                        int fromY = fromPos.y + EntityHeaderHeight + 50;

                        int toX = toPos.x + EntityWidth / 2;
                        int toY = toPos.y + EntityHeaderHeight + 50;

                        sb.AppendLine($@"<line class=""relationship-line"" x1=""{fromX}"" y1=""{fromY}"" x2=""{toX}"" y2=""{toY}"" />");

                        int labelX = (fromX + toX) / 2;
                        int labelY = (fromY + toY) / 2 - 5;
                        string cardinality = fk.IsUnique ? "1:1" : "N:1";

                        sb.AppendLine($@"<text class=""relationship-label"" x=""{labelX}"" y=""{labelY}"" text-anchor=""middle"">{cardinality}</text>");
                    }
                }
            }

            return sb.ToString();
        }

        private string GetEntityShortName(string fullName)
        {
            var parts = fullName.Split('.');
            return parts[parts.Length - 1];
        }

        private string GetTypeName(Type type)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                return GetTypeName(Nullable.GetUnderlyingType(type)!) + "?";
            }

            return type.Name switch
            {
                "String" => "string",
                "Int32" => "int",
                "Int64" => "long",
                "Boolean" => "bool",
                "DateTime" => "DateTime",
                "DateTimeOffset" => "DateTimeOffset",
                "Decimal" => "decimal",
                "Double" => "double",
                "Guid" => "Guid",
                "Byte[]" => "byte[]",
                _ => type.Name
            };
        }

        /// <summary>
        /// 生成 PDF 格式的 ERD（使用 SVG 嵌入）— 未被 ErdController 呼叫（見檔案開頭註解），但仍為公開 API，故一併移植。
        /// </summary>
        /// <param name="dbName">資料庫名稱：In（進站）、Out（出站）或 Combined（合併）</param>
        public byte[] GenerateErdPdf00(string dbName = "In")
        {
            try
            {
                _logger.LogInformation("開始生成 {DbName} 資料庫 ERD PDF...", dbName);

                string svgContent = dbName.ToLower() == "combined"
                    ? GenerateCombinedErdSvg()
                    : GenerateErdSvg(dbName);

                BaseFont chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
                BaseFont englishFont = _fontExtra.GetBaseFont("Arial") ?? chineseFont;

                var (svgWidth, svgHeight) = ParseSvgDimensions(svgContent);
                bool isLandscape = svgWidth > svgHeight;

                float pageWidth, pageHeight;
                if (svgWidth > 2000 || svgHeight > 2000)
                {
                    pageWidth = isLandscape ? 1684 : 1190; pageHeight = isLandscape ? 1190 : 1684; // A2
                }
                else if (svgWidth > 1200 || svgHeight > 1200)
                {
                    pageWidth = isLandscape ? 1190 : 842; pageHeight = isLandscape ? 842 : 1190; // A3
                }
                else
                {
                    pageWidth = isLandscape ? 842 : 595; pageHeight = isLandscape ? 595 : 842; // A4
                }

                using MemoryStream ms = new MemoryStream();
                Document document = new Document(new Rectangle(pageWidth, pageHeight), 20, 20, 20, 20);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);
                document.AddTitle($"NIBankECheck ERD - {dbName}");
                document.AddAuthor("NIBankECheck System");
                document.AddSubject("Database Entity Relationship Diagram");
                document.AddCreator("ErdGeneratorService");
                document.Open();

                PdfContentByte cb = writer.DirectContent;
                ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);

                try
                {
                    using MemoryStream svgStream = new MemoryStream(Encoding.UTF8.GetBytes(svgContent));
                    var svgReader = new twGraphics.SvgReader(svgStream, 200.0, null, null);
                    var graphic = svgReader.Graphic;
                    var graphicSize = graphic.Size;
                    if (graphicSize.Width <= 0 || graphicSize.Height <= 0)
                        throw new InvalidOperationException("Parsed SVG has no intrinsic size");

                    float availableWidth = pageWidth - 40;
                    float availableHeight = pageHeight - 40;
                    float scaleX = availableWidth / (float)graphicSize.Width;
                    float scaleY = availableHeight / (float)graphicSize.Height;
                    float scale = Math.Min(scaleX, scaleY);

                    float drawWidth = (float)graphicSize.Width * scale;
                    float drawHeight = (float)graphicSize.Height * scale;
                    float x = (pageWidth - drawWidth) / 2;
                    float y = (pageHeight - drawHeight) / 2;

                    PdfTemplate template = cb.CreateTemplate((float)graphicSize.Width, (float)graphicSize.Height);
                    twCanvas svgCanvas = new twCanvas(_fontExtra)
                    {
                        pdfTemplate = template,
                        pageSize = new Rectangle(0, 0, template.Width - 1, template.Height - 1),
                        nPage = 1
                    };
                    graphic.Draw(svgCanvas);
                    cb.AddTemplate(template, scale, 0, 0, scale, x, y);

                    _logger.LogInformation("SVG 成功嵌入 PDF，縮放比例: {Scale:P0}", scale);
                }
                catch (Exception svgEx)
                {
                    _logger.LogWarning(svgEx, "嵌入 SVG 失敗，使用備用方法");
                    AddSvgInfoAndEntityList(document, canvas, dbName, chineseFont, englishFont);
                }

                AddPdfFooterWithFont(canvas, dbName, chineseFont);

                document.Close();
                var pdfBytes = ms.ToArray();

                _logger.LogInformation("ERD PDF 生成成功，大小: {Size} bytes", pdfBytes.Length);
                return pdfBytes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD PDF 失敗: {Message}", ex.Message);
                return GenerateErrorPdf(dbName, ex);
            }
        }

        /// <summary>
        /// 直接在 PDF 上繪製 ERD（類似 SVG 的視覺效果）— 建立文件、繪製內容、加上頁尾並回傳完成的 PDF 位元組。
        /// </summary>
        private byte[] DrawErdDirectlyOnPdf(List<IEntityType> entities, string title, string dbName, BaseFont chineseFont, BaseFont englishFont)
        {
            var layout = CalculateLayout(entities);

            int maxX = layout.Any() ? layout.Values.Max(v => v.x) + EntityWidth + Padding * 2 : 800;
            int maxY = layout.Any() ? layout.Values.Max(v => v.y) + 400 : 600;

            float headerFooterSpace = 150;
            float pageWidth = Math.Min(maxX + 40, 3000);
            float pageHeight = Math.Min(maxY + headerFooterSpace, 3000);

            using MemoryStream ms = new MemoryStream();
            Document document = new Document(new Rectangle(pageWidth, pageHeight), 20, 20, 20, 20);
            PdfWriter writer = PdfWriter.GetInstance(document, ms);
            document.AddTitle($"NIECheck ERD - {dbName}");
            document.AddAuthor("NIECheck System");
            document.AddSubject("Database Entity Relationship Diagram");
            document.AddCreator("ErdGeneratorService");
            document.Open();

            PdfContentByte cb = writer.DirectContent;
            ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);

            float startY = 20;

            float titleWidth = canvas.MeasureWidth(title, chineseFont, 20);
            float titleX = (pageWidth - titleWidth) / 2;
            canvas.DrawString(title, chineseFont, 20, ErdPdfCanvas.DarkBlue, titleX, startY);
            startY += 40;

            string info = $"共 {entities.Count} 個實體 | 產生時間: {DateTime.Now:yyyy-MM-dd HH:mm}";
            float infoWidth = canvas.MeasureWidth(info, chineseFont, 9);
            float infoX = (pageWidth - infoWidth) / 2;
            canvas.DrawString(info, chineseFont, 9, ErdPdfCanvas.Gray, infoX, startY);
            startY += 30;

            canvas.DrawLine(new Color(180, 180, 180), 1, 20, startY, pageWidth - 20, startY);
            startY += 20;

            DrawRelationshipLines(canvas, entities, layout, (int)startY);

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entity.Name, out var position))
                {
                    DrawEntityBox(canvas, entity, position.x, position.y + (int)startY, englishFont, chineseFont);
                }
            }

            AddPdfFooterDirect(canvas, dbName, chineseFont, englishFont);

            document.Close();
            return ms.ToArray();
        }

        /// <summary>
        /// 繪製單個實體框（類似 SVG 的樣式）
        /// </summary>
        private void DrawEntityBox(ErdPdfCanvas canvas, IEntityType entity, int x, int y, BaseFont englishFont, BaseFont chineseFont)
        {
            var properties = entity.GetProperties().ToList();
            int entityHeight = EntityHeaderHeight + Math.Min(properties.Count, 10) * PropertyHeight + 10;

            canvas.FillRectangle(new Color(240, 248, 255), x, y, EntityWidth, entityHeight);
            canvas.StrokeRectangle(new Color(70, 130, 180), 2, x, y, EntityWidth, entityHeight);
            canvas.FillRectangle(new Color(70, 130, 180), x, y, EntityWidth, EntityHeaderHeight);

            string entityName = GetEntityShortName(entity.Name);
            float nameWidth = canvas.MeasureWidth(entityName, englishFont, 12);
            float nameX = x + (EntityWidth - nameWidth) / 2;
            canvas.DrawString(entityName, englishFont, 12, ErdPdfCanvas.White, nameX, y + 12);

            int currentY = y + EntityHeaderHeight + 5;

            foreach (var property in properties.Take(10))
            {
                string icon = property.IsPrimaryKey() ? "PK" : property.IsForeignKey() ? "FK" : "";
                Color textColor = property.IsPrimaryKey()
                    ? new Color(255, 107, 107)
                    : property.IsForeignKey()
                    ? new Color(78, 205, 196)
                    : ErdPdfCanvas.Black;

                string propertyText = $"{icon} {property.Name}: {GetTypeName(property.ClrType)}";
                if (propertyText.Length > 25)
                {
                    propertyText = propertyText.Substring(0, 22) + "...";
                }

                canvas.DrawString(propertyText, englishFont, 9, textColor, x + 5, currentY);

                currentY += PropertyHeight;
            }

            if (properties.Count > 10)
            {
                canvas.DrawString($"... 及其他 {properties.Count - 10} 個欄位", chineseFont, 9, ErdPdfCanvas.Gray, x + 5, currentY);
            }
        }

        /// <summary>
        /// 繪製關聯線
        /// </summary>
        private void DrawRelationshipLines(ErdPdfCanvas canvas, List<IEntityType> entities,
            Dictionary<string, (int x, int y)> layout, int offsetY)
        {
            var processedRelationships = new HashSet<string>();

            foreach (var entity in entities)
            {
                var foreignKeys = entity.GetForeignKeys();

                foreach (var fk in foreignKeys)
                {
                    string relationshipKey = $"{fk.DeclaringEntityType.Name}->{fk.PrincipalEntityType.Name}";

                    if (processedRelationships.Contains(relationshipKey))
                        continue;

                    processedRelationships.Add(relationshipKey);

                    if (layout.TryGetValue(fk.DeclaringEntityType.Name, out var fromPos) &&
                        layout.TryGetValue(fk.PrincipalEntityType.Name, out var toPos))
                    {
                        int fromX = fromPos.x + EntityWidth / 2;
                        int fromY = fromPos.y + offsetY + EntityHeaderHeight;

                        int toX = toPos.x + EntityWidth / 2;
                        int toY = toPos.y + offsetY + EntityHeaderHeight;

                        canvas.DrawLine(new Color(100, 100, 100), 1.5f, fromX, fromY, toX, toY);

                        DrawArrow(canvas, fromX, fromY, toX, toY);

                        int labelX = (fromX + toX) / 2;
                        int labelY = (fromY + toY) / 2 - 10;
                        string cardinality = fk.IsUnique ? "1:1" : "N:1";

                        BaseFont labelFont = _fontExtra.GetBaseFont("Arial");
                        float labelWidth = canvas.MeasureWidth(cardinality, labelFont, 9);

                        canvas.FillRectangle(ErdPdfCanvas.White, labelX - labelWidth / 2 - 2, labelY - 2, labelWidth + 4, 9 + 4);
                        canvas.DrawString(cardinality, labelFont, 9, new Color(100, 100, 100), labelX - labelWidth / 2, labelY);
                    }
                }
            }
        }

        /// <summary>
        /// 繪製箭頭
        /// </summary>
        private void DrawArrow(ErdPdfCanvas canvas, int fromX, int fromY, int toX, int toY)
        {
            double angle = Math.Atan2(toY - fromY, toX - fromX);
            int arrowSize = 8;

            float arrowPoint1X = (float)(toX - arrowSize * Math.Cos(angle - Math.PI / 6));
            float arrowPoint1Y = (float)(toY - arrowSize * Math.Sin(angle - Math.PI / 6));

            float arrowPoint2X = (float)(toX - arrowSize * Math.Cos(angle + Math.PI / 6));
            float arrowPoint2Y = (float)(toY - arrowSize * Math.Sin(angle + Math.PI / 6));

            canvas.FillPolygon(new Color(100, 100, 100),
                (toX, toY),
                (arrowPoint1X, arrowPoint1Y),
                (arrowPoint2X, arrowPoint2Y));
        }

        /// <summary>
        /// 添加 PDF 頁尾（直接版本，用於 GenerateErdPdf；此方法只產生單一頁面，故頁碼固定為 1/1）
        /// </summary>
        private void AddPdfFooterDirect(ErdPdfCanvas canvas, string dbName, BaseFont chineseFont, BaseFont englishFont)
        {
            try
            {
                float footerY = canvas.PageHeight - 15;

                string dbText = $"資料庫: {dbName}";
                canvas.DrawString(dbText, chineseFont, 9, ErdPdfCanvas.Gray, 20, footerY);

                string pageText = "第 1 頁 / 共 1 頁";
                float pageTextWidth = canvas.MeasureWidth(pageText, chineseFont, 9);
                canvas.DrawString(pageText, chineseFont, 9, ErdPdfCanvas.Gray, (canvas.PageWidth - pageTextWidth) / 2, footerY);

                string dateText = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                float dateTextWidth = canvas.MeasureWidth(dateText, englishFont, 9);
                canvas.DrawString(dateText, englishFont, 9, ErdPdfCanvas.Gray, canvas.PageWidth - dateTextWidth - 20, footerY);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "添加 PDF 頁尾失敗");
            }
        }
    }
}
