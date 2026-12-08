using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Metadata;
using Spire.Pdf;
using Spire.Pdf.Graphics;
using System.Drawing;

namespace NIECheck.Services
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

                // 創建 PDF 文件
                PdfDocument pdf = new PdfDocument();

                // 設定文件資訊
                pdf.DocumentInformation.Title = $"ERD - {typeof(TDbContext).Name}";
                pdf.DocumentInformation.Author = "ERD Generator System";
                pdf.DocumentInformation.Subject = "Database Entity Relationship Diagram";
                pdf.DocumentInformation.Creator = "ErdGeneratorServiceSingle<T>";

                // 載入字型
                string fontPath = GetChineseFontPath();
                PdfTrueTypeFont chineseTitleFont, chineseHeaderFont, chineseBodyFont, chineseSmallFont;
                PdfTrueTypeFont englishTitleFont, englishHeaderFont, englishBodyFont, englishSmallFont;

                if (!string.IsNullOrEmpty(fontPath) && File.Exists(fontPath))
                {
                    chineseTitleFont = new PdfTrueTypeFont(fontPath, 20f);
                    chineseHeaderFont = new PdfTrueTypeFont(fontPath, 14f);
                    chineseBodyFont = new PdfTrueTypeFont(fontPath, 10f);
                    chineseSmallFont = new PdfTrueTypeFont(fontPath, 9f);

                    _logger.LogInformation("使用中文字型文件: {FontPath}", fontPath);
                }
                else
                {
                    chineseTitleFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 20, FontStyle.Bold));
                    chineseHeaderFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 14, FontStyle.Bold));
                    chineseBodyFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 10, FontStyle.Regular));
                    chineseSmallFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 9, FontStyle.Regular));

                    _logger.LogInformation("使用系統中文字型");
                }

                englishTitleFont = new PdfTrueTypeFont(new Font("Arial", 20, FontStyle.Bold));
                englishHeaderFont = new PdfTrueTypeFont(new Font("Arial", 14, FontStyle.Bold));
                englishBodyFont = new PdfTrueTypeFont(new Font("Arial", 10, FontStyle.Regular));
                englishSmallFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));

                // 取得實體
                var entities = _dbContext.Model.GetEntityTypes().ToList();
                string titleText = $"資料庫實體關聯圖 (ERD) - {typeof(TDbContext).Name}";

                // 直接在 PDF 上繪製 ERD
                DrawErdDirectlyOnPdf(pdf, entities, titleText, chineseTitleFont, chineseHeaderFont,
                    chineseBodyFont, chineseSmallFont, englishBodyFont, englishSmallFont);

                // 添加頁尾
                AddPdfFooterDirect(pdf, typeof(TDbContext).Name, chineseSmallFont, englishSmallFont);

                // 轉換為位元組陣列
                using var ms = new MemoryStream();
                pdf.SaveToStream(ms);
                var pdfBytes = ms.ToArray();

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
        /// 取得中文字型路徑
        /// </summary>
        private string GetChineseFontPath()
        {
            var fontFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

            string[] fontFiles = {
                "kaiu.ttf",
                "mingliu.ttf",
                "msjh.ttc",
                "msyh.ttc",
                "simsun.ttc"
            };

            foreach (var fontFile in fontFiles)
            {
                string fullPath = Path.Combine(fontFolderPath, fontFile);
                if (File.Exists(fullPath))
                {
                    _logger.LogInformation("找到中文字型: {Font}", fontFile);
                    return fullPath;
                }
            }

            _logger.LogWarning("未找到 TTF 中文字型，將使用系統字型");
            return string.Empty;
        }

        /// <summary>
        /// 生成錯誤報告 PDF
        /// </summary>
        private byte[] GenerateErrorPdf(Exception ex)
        {
            try
            {
                PdfDocument errorPdf = new PdfDocument();
                PdfPageBase errorPage = errorPdf.Pages.Add();

                var titleFont = new PdfTrueTypeFont(new Font("Arial", 16, FontStyle.Bold));
                var bodyFont = new PdfTrueTypeFont(new Font("Arial", 10, FontStyle.Regular));

                float y = 50;

                errorPage.Canvas.DrawString("❌ ERD 生成失敗", titleFont, PdfBrushes.Red,
                    new PointF(50, y));
                y += 40;

                string errorInfo = $"資料庫內容: {typeof(TDbContext).Name}\n\n" +
                                  $"錯誤訊息:\n{ex.Message}\n\n" +
                                  $"錯誤類型: {ex.GetType().Name}\n\n" +
                                  $"時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n" +
                                  $"建議:\n" +
                                  $"1. 檢查資料庫連線是否正常\n" +
                                  $"2. 確認 DbContext 已正確設定\n" +
                                  $"3. 嘗試使用 SVG 格式";

                errorPage.Canvas.DrawString(errorInfo, bodyFont, PdfBrushes.Black,
                    new RectangleF(50, y, 500, 600));

                using var ms = new MemoryStream();
                errorPdf.SaveToStream(ms);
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

        private void DrawErdDirectlyOnPdf(PdfDocument pdf, List<IEntityType> entities, string title,
            PdfTrueTypeFont chineseTitleFont, PdfTrueTypeFont chineseHeaderFont,
            PdfTrueTypeFont chineseBodyFont, PdfTrueTypeFont chineseSmallFont,
            PdfTrueTypeFont englishBodyFont, PdfTrueTypeFont englishSmallFont)
        {
            var layout = CalculateLayout(entities);

            int maxX = layout.Any() ? layout.Values.Max(v => v.x) + EntityWidth + Padding * 2 : 800;
            int maxY = layout.Any() ? layout.Values.Max(v => v.y) + 400 : 600;

            float headerFooterSpace = 150;
            float pageWidth = maxX + 40;
            float pageHeight = maxY + headerFooterSpace;

            if (pageWidth > 3000) pageWidth = 3000;
            if (pageHeight > 3000) pageHeight = 3000;

            SizeF pageSize = new SizeF(pageWidth, pageHeight);
            PdfPageBase page = pdf.Pages.Add(pageSize, new PdfMargins(20));

            float startY = 20;

            var titleSize = chineseTitleFont.MeasureString(title);
            float titleX = (page.Canvas.ClientSize.Width - titleSize.Width) / 2;
            page.Canvas.DrawString(title, chineseTitleFont, PdfBrushes.DarkBlue, new PointF(titleX, startY));
            startY += 40;

            string info = $"共 {entities.Count} 個實體 | 產生時間: {DateTime.Now:yyyy-MM-dd HH:mm}";
            var infoSize = chineseSmallFont.MeasureString(info);
            float infoX = (page.Canvas.ClientSize.Width - infoSize.Width) / 2;
            page.Canvas.DrawString(info, chineseSmallFont, PdfBrushes.Gray, new PointF(infoX, startY));
            startY += 30;

            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(180, 180, 180), 1),
                new PointF(20, startY), new PointF(page.Canvas.ClientSize.Width - 20, startY));
            startY += 20;

            DrawRelationshipLines(page, entities, layout, (int)startY);

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entity.Name, out var position))
                {
                    DrawEntityBox(page, entity, position.x, position.y + (int)startY,
                        englishBodyFont, englishSmallFont, chineseSmallFont);
                }
            }
        }

        private void DrawEntityBox(PdfPageBase page, IEntityType entity, int x, int y,
            PdfTrueTypeFont englishBodyFont, PdfTrueTypeFont englishSmallFont, PdfTrueTypeFont chineseSmallFont)
        {
            var properties = entity.GetProperties().ToList();
            int entityHeight = EntityHeaderHeight + Math.Min(properties.Count, 10) * PropertyHeight + 10;

            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(240, 248, 255)),
                new RectangleF(x, y, EntityWidth, entityHeight));

            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(70, 130, 180), 2),
                new RectangleF(x, y, EntityWidth, entityHeight));

            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(70, 130, 180)),
                new RectangleF(x, y, EntityWidth, EntityHeaderHeight));

            string entityName = GetEntityShortName(entity.Name);
            var nameSize = englishBodyFont.MeasureString(entityName);
            float nameX = x + (EntityWidth - nameSize.Width) / 2;
            page.Canvas.DrawString(entityName, englishBodyFont, PdfBrushes.White,
                new PointF(nameX, y + 12));

            int currentY = y + EntityHeaderHeight + 5;

            foreach (var property in properties.Take(10))
            {
                string icon = property.IsPrimaryKey() ? "PK" : property.IsForeignKey() ? "FK" : "";
                PdfBrush textBrush = property.IsPrimaryKey()
                    ? new PdfSolidBrush(new PdfRGBColor(255, 107, 107))
                    : property.IsForeignKey()
                    ? new PdfSolidBrush(new PdfRGBColor(78, 205, 196))
                    : PdfBrushes.Black;

                string propertyText = $"{icon} {property.Name}: {GetTypeName(property.ClrType)}";
                if (propertyText.Length > 25)
                {
                    propertyText = propertyText.Substring(0, 22) + "...";
                }

                page.Canvas.DrawString(propertyText, englishSmallFont, textBrush,
                    new PointF(x + 5, currentY));

                currentY += PropertyHeight;
            }

            if (properties.Count > 10)
            {
                page.Canvas.DrawString($"... 及其他 {properties.Count - 10} 個欄位", chineseSmallFont,
                    PdfBrushes.Gray, new PointF(x + 5, currentY));
            }
        }

        private void DrawRelationshipLines(PdfPageBase page, List<IEntityType> entities,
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

                        page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(100, 100, 100), 1.5f),
                            new PointF(fromX, fromY), new PointF(toX, toY));

                        DrawArrow(page, fromX, fromY, toX, toY);

                        int labelX = (fromX + toX) / 2;
                        int labelY = (fromY + toY) / 2 - 10;
                        string cardinality = fk.IsUnique ? "1:1" : "N:1";

                        var labelFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));
                        var labelSize = labelFont.MeasureString(cardinality);
                        page.Canvas.DrawRectangle(PdfBrushes.White,
                            new RectangleF(labelX - labelSize.Width / 2 - 2, labelY - 2,
                                           labelSize.Width + 4, labelSize.Height + 4));

                        page.Canvas.DrawString(cardinality, labelFont,
                            new PdfSolidBrush(new PdfRGBColor(100, 100, 100)),
                            new PointF(labelX - labelSize.Width / 2, labelY));
                    }
                }
            }
        }

        private void DrawArrow(PdfPageBase page, int fromX, int fromY, int toX, int toY)
        {
            double angle = Math.Atan2(toY - fromY, toX - fromX);
            int arrowSize = 8;

            PointF arrowPoint1 = new PointF(
                (float)(toX - arrowSize * Math.Cos(angle - Math.PI / 6)),
                (float)(toY - arrowSize * Math.Sin(angle - Math.PI / 6))
            );

            PointF arrowPoint2 = new PointF(
                (float)(toX - arrowSize * Math.Cos(angle + Math.PI / 6)),
                (float)(toY - arrowSize * Math.Sin(angle + Math.PI / 6))
            );

            PointF[] arrowPoints = { new PointF(toX, toY), arrowPoint1, arrowPoint2 };

            page.Canvas.DrawPolygon(new PdfSolidBrush(new PdfRGBColor(100, 100, 100)), arrowPoints);
        }

        private void AddPdfFooterDirect(PdfDocument pdf, string dbName,
            PdfTrueTypeFont chineseFont, PdfTrueTypeFont englishFont)
        {
            try
            {
                for (int i = 0; i < pdf.Pages.Count; i++)
                {
                    var page = pdf.Pages[i];
                    float footerY = page.Canvas.ClientSize.Height - 15;

                    string dbText = $"資料庫: {dbName}";
                    page.Canvas.DrawString(dbText, chineseFont, PdfBrushes.Gray, new PointF(20, footerY));

                    string pageText = $"第 {i + 1} 頁 / 共 {pdf.Pages.Count} 頁";
                    var pageSize = chineseFont.MeasureString(pageText);
                    page.Canvas.DrawString(pageText, chineseFont, PdfBrushes.Gray,
                        new PointF((page.Canvas.ClientSize.Width - pageSize.Width) / 2, footerY));

                    string dateText = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    var dateSize = englishFont.MeasureString(dateText);
                    page.Canvas.DrawString(dateText, englishFont, PdfBrushes.Gray,
                        new PointF(page.Canvas.ClientSize.Width - dateSize.Width - 20, footerY));
                }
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
