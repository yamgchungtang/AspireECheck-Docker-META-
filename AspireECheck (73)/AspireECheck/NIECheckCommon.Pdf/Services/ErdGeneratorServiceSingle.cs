// Ported off Spire.Pdf/Spire.Pdf.Graphics onto twPDF (twSharp.text.pdf, an in-house iText 4 port) — see
// Services/ErdPdfCanvas.cs for the shared drawing helper this relies on and why (Spire.PDF requires a paid
// license and doesn't run on Linux without System.Drawing/GDI+). This is a separate, DI-registered feature
// unrelated to ISpireService/SpireService (the Spire.PDF port done elsewhere in this codebase) — it was never
// part of that interface and has its own direct Spire.Pdf dependency.
//
// GenerateErdSvg/CalculateLayout/GenerateSvg/GetSvgStyles/GenerateEntity/GenerateRelationships/
// GetEntityShortName/GetTypeName/GetDatabaseStatistics are untouched: they're pure C#/LINQ/StringBuilder with
// no Spire dependency at all (the "SVG" here is hand-built XML text, not drawn via any PDF library). Only the
// direct-PDF-drawing methods (GenerateErdPdf, DrawErdDirectlyOnPdf, DrawEntityBox, DrawRelationshipLines,
// DrawArrow, AddPdfFooterDirect, GenerateErrorPdf) and font loading were ported.
//
// Font loading fix: the original GetChineseFontPath() called Environment.GetFolderPath(SpecialFolder.Fonts),
// which is a Windows-only special folder (empty/meaningless on Linux) — this was its own separate Linux
// incompatibility, unrelated to Spire.PDF itself. Replaced with IFontExtra.GetBaseFont(fontFamilyName), the
// same cross-platform (TWPDF_FONT_DIRS-aware) font resolution already used throughout the twPDF port.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back.

using Microsoft.EntityFrameworkCore;
using System.Text;
using Microsoft.EntityFrameworkCore.Metadata;
using twSharp.text;
using twSharp.text.pdf;
using twService;
using Microsoft.Extensions.Logging;

namespace NIECheckCommon.Pdf
{
    /// <summary>
    /// ERD (Entity Relationship Diagram) 生成器服務 - 單一資料庫版本
    /// 從單個 DbContext 讀取實體定義並生成 SVG 或 PDF 格式的實體關聯圖
    /// </summary>
    /// <typeparam name="TDbContext">資料庫內容類型</typeparam>
    public class ErdGeneratorServiceSingle<TDbContext>
        where TDbContext : DbContext
    {
        private readonly TDbContext _dbContext;
        private readonly ILogger<ErdGeneratorServiceSingle<TDbContext>> _logger;
        private readonly IFontExtra _fontExtra = new FontExtra();

        // SVG 配置
        private const int EntityWidth = 200;
        private const int EntityHeaderHeight = 40;
        private const int PropertyHeight = 25;
        private const int HorizontalSpacing = 250;
        private const int VerticalSpacing = 300;
        private const int Padding = 20;

        public ErdGeneratorServiceSingle(
            TDbContext dbContext,
            ILogger<ErdGeneratorServiceSingle<TDbContext>> logger)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// 生成 ERD SVG
        /// </summary>
        public string GenerateErdSvg()
        {
            try
            {
                _logger.LogInformation("開始生成 {DbContextName} 資料庫 ERD...", typeof(TDbContext).Name);

                var model = _dbContext.Model;
                var entityTypes = model.GetEntityTypes().ToList();

                _logger.LogInformation($"發現 {entityTypes.Count} 個實體");

                var layout = CalculateLayout(entityTypes);
                var svg = GenerateSvg(entityTypes, layout);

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
        /// 生成 PDF 格式的 ERD（直接繪製版本）
        /// </summary>
        public byte[] GenerateErdPdf()
        {
            try
            {
                _logger.LogInformation("開始生成 {DbContextName} 資料庫 ERD PDF（直接繪製版本）...", typeof(TDbContext).Name);

                // 載入字型 (see file header: family-name based lookup via IFontExtra, cross-platform)
                BaseFont chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
                BaseFont englishFont = _fontExtra.GetBaseFont("Arial") ?? chineseFont;

                // 取得實體
                var entities = _dbContext.Model.GetEntityTypes().ToList();
                string titleText = $"資料庫實體關聯圖 (ERD) - {typeof(TDbContext).Name}";

                byte[] pdfBytes = DrawErdDirectlyOnPdf(entities, titleText, chineseFont, englishFont);

                _logger.LogInformation("ERD PDF 生成成功，大小: {Size} bytes", pdfBytes.Length);
                return pdfBytes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD PDF 失敗: {Message}", ex.Message);
                return GenerateErrorPdf(ex);
            }
        }

        /// <summary>
        /// 取得資料庫統計資訊
        /// </summary>
        public DatabaseStatistics GetDatabaseStatistics()
        {
            var entities = _dbContext.Model.GetEntityTypes().ToList();

            return new DatabaseStatistics
            {
                ContextName = typeof(TDbContext).Name,
                EntityCount = entities.Count,
                TotalProperties = entities.Sum(e => e.GetProperties().Count()),
                TotalRelationships = entities.Sum(e => e.GetForeignKeys().Count()),
                Entities = entities.Select(e => new EntityInfo
                {
                    Name = GetEntityShortName(e.Name),
                    PropertyCount = e.GetProperties().Count(),
                    PrimaryKeyCount = e.GetProperties().Count(p => p.IsPrimaryKey()),
                    ForeignKeyCount = e.GetProperties().Count(p => p.IsForeignKey())
                }).ToList()
            };
        }

        /// <summary>
        /// 生成錯誤報告 PDF
        /// </summary>
        private byte[] GenerateErrorPdf(Exception ex)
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

                string errorInfo = $"資料庫內容: {typeof(TDbContext).Name}\n\n" +
                                  $"錯誤訊息:\n{ex.Message}\n\n" +
                                  $"錯誤類型: {ex.GetType().Name}\n\n" +
                                  $"時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n" +
                                  $"建議:\n" +
                                  $"1. 檢查資料庫連線是否正常\n" +
                                  $"2. 確認 DbContext 已正確設定\n" +
                                  $"3. 嘗試使用 SVG 格式";

                canvas.DrawMultilineString(errorInfo, bodyFont, 10, ErdPdfCanvas.Black, 50, y, 14);

                document.Close();
                return ms.ToArray();
            }
            catch
            {
                return Array.Empty<byte>();
            }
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

        private string GenerateSvg(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout)
        {
            var sb = new StringBuilder();

            int maxX = layout.Values.Max(v => v.x) + EntityWidth + Padding * 2;
            int maxY = layout.Values.Max(v => v.y) + 400;

            sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{maxX}"" height=""{maxY}"" viewBox=""0 0 {maxX} {maxY}"">");

            sb.AppendLine(GetSvgStyles());

            string title = $"資料庫實體關聯圖 (ERD) - {typeof(TDbContext).Name}";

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

        private byte[] DrawErdDirectlyOnPdf(List<IEntityType> entities, string title, BaseFont chineseFont, BaseFont englishFont)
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
            document.AddTitle($"ERD - {typeof(TDbContext).Name}");
            document.AddAuthor("ERD Generator System");
            document.AddSubject("Database Entity Relationship Diagram");
            document.AddCreator("ErdGeneratorServiceSingle<T>");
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

            AddPdfFooterDirect(canvas, typeof(TDbContext).Name, chineseFont, englishFont);

            document.Close();
            return ms.ToArray();
        }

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

        private void AddPdfFooterDirect(ErdPdfCanvas canvas, string dbName, BaseFont chineseFont, BaseFont englishFont)
        {
            try
            {
                float footerY = canvas.PageHeight - 15;

                string dbText = $"資料庫: {dbName}";
                canvas.DrawString(dbText, chineseFont, 9, ErdPdfCanvas.Gray, 20, footerY);

                string pageText = "第 1 頁 / 共 1 頁"; // single-page document, matching this method's PDF layout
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

    /// <summary>
    /// 資料庫統計資訊
    /// </summary>
    public class DatabaseStatistics
    {
        public string ContextName { get; set; } = string.Empty;
        public int EntityCount { get; set; }
        public int TotalProperties { get; set; }
        public int TotalRelationships { get; set; }
        public List<EntityInfo> Entities { get; set; } = new();
    }

    /// <summary>
    /// 實體資訊
    /// </summary>
    public class EntityInfo
    {
        public string Name { get; set; } = string.Empty;
        public int PropertyCount { get; set; }
        public int PrimaryKeyCount { get; set; }
        public int ForeignKeyCount { get; set; }
    }
}
