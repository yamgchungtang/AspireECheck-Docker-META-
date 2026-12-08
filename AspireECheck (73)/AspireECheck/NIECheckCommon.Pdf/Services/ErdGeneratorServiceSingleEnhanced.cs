// Ported off Spire.Pdf/Spire.Pdf.Graphics onto twPDF (twSharp.text.pdf) — see ErdGeneratorServiceSingle.cs's
// header for the full rationale and ErdPdfCanvas.cs for the shared top-down-Y drawing wrapper used here.
//
// GenerateErdSvg/CalculateLayout/GenerateSvg/GetSvgStyles/GenerateEntity/GenerateRelationships/
// GetEntityShortName/GetTypeName/GetDatabaseStatistics/GetDisplayName/GetEntityDisplayName/
// GetDesignTimeModel are untouched: pure C#/LINQ/StringBuilder/reflection, no Spire dependency (this file's
// "SVG" is hand-built XML text, not drawn via any PDF library).
//
// Only GenerateErdPdf, DrawErdDirectlyOnPdf, DrawEntityBox, DrawRelationshipLines, DrawArrow,
// AddPdfFooterDirect, GenerateErrorPdf, and font loading were ported — same approach as
// ErdGeneratorService.cs/ErdGeneratorServiceSingle.cs: the eight Spire PdfTrueTypeFont role-variables
// collapsed to two BaseFont instances (chineseFont/englishFont), with the original per-role point sizes
// passed explicitly at each draw call.
//
// NOT YET BUILD-VERIFIED: no .NET SDK is available in the environment this was written in. Please build in
// Visual Studio 2026 and report any compiler errors back.

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text;
using System.Reflection;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using twSharp.text;
using twSharp.text.pdf;
using twService;
using Microsoft.Extensions.Logging;

namespace NIECheckCommon.Pdf
{
    /// <summary>
    /// ERD (Entity Relationship Diagram) 生成器服務 - 單一資料庫增強版
    /// 支援顯示欄位的 Display Name 和說明，並標示截斷指示器
    /// </summary>
    /// <typeparam name="TDbContext">資料庫內容類型</typeparam>
    public class ErdGeneratorServiceSingleEnhanced<TDbContext>
        where TDbContext : DbContext
    {
        private readonly TDbContext _dbContext;
        private readonly ILogger<ErdGeneratorServiceSingleEnhanced<TDbContext>> _logger;
        private readonly IFontExtra _fontExtra = new FontExtra();

        // SVG 配置
        private const int EntityWidth = 280;
        private const int EntityHeaderHeight = 40;
        private const int PropertyHeight = 30;
        private const int HorizontalSpacing = 320;
        private const int VerticalSpacing = 350;
        private const int Padding = 20;

        // 截斷配置
        private const int MaxPropertiesDisplayed = 12;
        private const int MaxPropertyTextLength = 30;
        private const int MaxDisplayNameLength = 35;

        public ErdGeneratorServiceSingleEnhanced(
            TDbContext dbContext,
            ILogger<ErdGeneratorServiceSingleEnhanced<TDbContext>> logger)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// 取得設計時模型（用於讀取完整的 metadata）
        /// </summary>
        private IModel GetDesignTimeModel()
        {
            try
            {
                var designTimeModel = _dbContext.GetService<IDesignTimeModel>();
                if (designTimeModel != null)
                {
                    return designTimeModel.Model;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "無法取得 DesignTimeModel，將使用運行時模型");
            }

            return _dbContext.Model;
        }

        /// <summary>
        /// 生成 ERD SVG（顯示 Display Name）
        /// </summary>
        public string GenerateErdSvg()
        {
            try
            {
                _logger.LogInformation("開始生成 {DbContextName} 資料庫 ERD（含顯示名稱）...", typeof(TDbContext).Name);

                var model = GetDesignTimeModel();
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
        /// 生成 PDF 格式的 ERD（含顯示名稱）
        /// </summary>
        public byte[] GenerateErdPdf()
        {
            try
            {
                _logger.LogInformation("開始生成 {DbContextName} 資料庫 ERD PDF（含顯示名稱）...", typeof(TDbContext).Name);

                BaseFont chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
                BaseFont englishFont = _fontExtra.GetBaseFont("Arial") ?? chineseFont;

                var model = GetDesignTimeModel();
                var entities = model.GetEntityTypes().ToList();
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
        /// 取得屬性的顯示名稱（從 DisplayAttribute 或 DisplayNameAttribute）
        /// </summary>
        private string GetDisplayName(IProperty property)
        {
            try
            {
                var clrProperty = property.PropertyInfo;
                if (clrProperty == null)
                {
                    var entityClrType = property.DeclaringEntityType.ClrType;
                    clrProperty = entityClrType.GetProperty(property.Name);

                    if (clrProperty == null)
                        return string.Empty;
                }

                var displayAttr = clrProperty.GetCustomAttribute<DisplayAttribute>();
                if (displayAttr != null && !string.IsNullOrEmpty(displayAttr.Name))
                    return displayAttr.Name;

                var displayNameAttr = clrProperty.GetCustomAttribute<DisplayNameAttribute>();
                if (displayNameAttr != null && !string.IsNullOrEmpty(displayNameAttr.DisplayName))
                    return displayNameAttr.DisplayName;

                try
                {
                    var comment = property.GetComment();
                    if (!string.IsNullOrEmpty(comment))
                        return comment;
                }
                catch
                {
                    // Ignore if comment is not available
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "無法取得屬性 {PropertyName} 的顯示名稱", property.Name);
            }

            return string.Empty;
        }

        /// <summary>
        /// 取得實體的顯示名稱
        /// </summary>
        private string GetEntityDisplayName(IEntityType entityType)
        {
            try
            {
                var clrType = entityType.ClrType;

                var displayAttr = clrType.GetCustomAttribute<DisplayAttribute>();
                if (displayAttr != null && !string.IsNullOrEmpty(displayAttr.Name))
                    return displayAttr.Name;

                var displayNameAttr = clrType.GetCustomAttribute<DisplayNameAttribute>();
                if (displayNameAttr != null && !string.IsNullOrEmpty(displayNameAttr.DisplayName))
                    return displayNameAttr.DisplayName;

                try
                {
                    var comment = entityType.GetComment();
                    if (!string.IsNullOrEmpty(comment))
                        return comment;
                }
                catch
                {
                    // Ignore if comment is not available
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "無法取得實體 {EntityName} 的顯示名稱", entityType.Name);
            }

            return string.Empty;
        }

        /// <summary>
        /// 取得資料庫統計資訊（含顯示名稱和截斷資訊）
        /// </summary>
        public DatabaseStatisticsEnhanced GetDatabaseStatistics()
        {
            var model = GetDesignTimeModel();
            var entities = model.GetEntityTypes().ToList();

            return new DatabaseStatisticsEnhanced
            {
                ContextName = typeof(TDbContext).Name,
                EntityCount = entities.Count,
                TotalProperties = entities.Sum(e => e.GetProperties().Count()),
                TotalRelationships = entities.Sum(e => e.GetForeignKeys().Count()),
                TruncationSettings = new TruncationSettings
                {
                    MaxPropertiesDisplayed = MaxPropertiesDisplayed,
                    MaxPropertyTextLength = MaxPropertyTextLength,
                    MaxDisplayNameLength = MaxDisplayNameLength
                },
                Entities = entities.Select(e => new EntityInfoEnhanced
                {
                    Name = GetEntityShortName(e.Name),
                    DisplayName = GetEntityDisplayName(e),
                    PropertyCount = e.GetProperties().Count(),
                    IsTruncated = e.GetProperties().Count() > MaxPropertiesDisplayed,
                    HiddenPropertyCount = Math.Max(0, e.GetProperties().Count() - MaxPropertiesDisplayed),
                    PrimaryKeyCount = e.GetProperties().Count(p => p.IsPrimaryKey()),
                    ForeignKeyCount = e.GetProperties().Count(p => p.IsForeignKey()),
                    Properties = e.GetProperties().Select(p => new PropertyInfoEnhanced
                    {
                        Name = p.Name,
                        DisplayName = GetDisplayName(p),
                        Type = GetTypeName(p.ClrType),
                        IsPrimaryKey = p.IsPrimaryKey(),
                        IsForeignKey = p.IsForeignKey(),
                        IsNullable = p.IsNullable
                    }).ToList()
                }).ToList()
            };
        }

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
                                  $"時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";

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

        private string GenerateEntity(IEntityType entityType, int x, int y)
        {
            var sb = new StringBuilder();
            var properties = entityType.GetProperties().ToList();
            bool isTruncated = properties.Count > MaxPropertiesDisplayed;
            int hiddenCount = Math.Max(0, properties.Count - MaxPropertiesDisplayed);

            int displayedPropertyCount = Math.Min(properties.Count, MaxPropertiesDisplayed);
            int entityHeight = EntityHeaderHeight + displayedPropertyCount * PropertyHeight +
                               (isTruncated ? 35 : 10);

            string entityShortName = GetEntityShortName(entityType.Name);
            string entityDisplayName = GetEntityDisplayName(entityType);

            string entityNameWithIndicator = isTruncated ? $"🔽 {entityShortName}" : entityShortName;

            sb.AppendLine($@"<g id=""{entityShortName}"" transform=""translate({x}, {y})"">");

            sb.AppendLine($@"<rect class=""entity-box"" width=""{EntityWidth}"" height=""{entityHeight}"" rx=""5"" />");

            string headerColor = isTruncated ? "#FF9800" : "#4682b4";
            sb.AppendLine($@"<rect class=""entity-header"" style=""fill: {headerColor};"" width=""{EntityWidth}"" height=""{EntityHeaderHeight}"" rx=""5"" />");
            sb.AppendLine($@"<rect class=""entity-header"" style=""fill: {headerColor};"" width=""{EntityWidth}"" height=""{EntityHeaderHeight / 2}"" />");

            if (!string.IsNullOrEmpty(entityDisplayName))
            {
                sb.AppendLine($@"<text class=""entity-name"" x=""{EntityWidth / 2}"" y=""15"" text-anchor=""middle"">{entityNameWithIndicator}</text>");
                sb.AppendLine($@"<text class=""entity-display-name"" x=""{EntityWidth / 2}"" y=""30"" text-anchor=""middle"">({entityDisplayName})</text>");
            }
            else
            {
                sb.AppendLine($@"<text class=""entity-name"" x=""{EntityWidth / 2}"" y=""{EntityHeaderHeight / 2 + 5}"" text-anchor=""middle"">{entityNameWithIndicator}</text>");
            }

            int currentY = EntityHeaderHeight + 5;

            foreach (var property in properties.Take(MaxPropertiesDisplayed))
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
                bool propertyTextTruncated = false;

                if (propertyText.Length > MaxPropertyTextLength)
                {
                    propertyText = propertyText.Substring(0, MaxPropertyTextLength - 4) + "...";
                    propertyTextTruncated = true;
                }

                if (!property.IsNullable && !property.IsPrimaryKey())
                {
                    propertyText += " *";
                }

                if (propertyTextTruncated)
                {
                    propertyText = "✂️ " + propertyText;
                }

                sb.AppendLine($@"<text class=""{propertyClass}"" x=""10"" y=""{currentY + 12}"">{System.Security.SecurityElement.Escape(propertyText)}</text>");

                string displayName = GetDisplayName(property);
                if (!string.IsNullOrEmpty(displayName))
                {
                    bool displayNameTruncated = false;

                    if (displayName.Length > MaxDisplayNameLength)
                    {
                        displayName = displayName.Substring(0, MaxDisplayNameLength - 4) + "...";
                        displayNameTruncated = true;
                    }

                    string displayPrefix = displayNameTruncated ? "✂️ └ " : "└ ";
                    sb.AppendLine($@"<text class=""property-display"" x=""15"" y=""{currentY + 24}"">  {System.Security.SecurityElement.Escape(displayPrefix + displayName)}</text>");
                }

                currentY += PropertyHeight;
            }

            if (isTruncated)
            {
                currentY += 5;

                sb.AppendLine($@"<rect x=""{x + 5}"" y=""{currentY - 2}"" width=""{EntityWidth - 10}"" height=""22""
                    rx=""3"" style=""fill: #FFF3E0; stroke: #FF9800; stroke-width: 1;"" />");

                sb.AppendLine($@"<text class=""truncated-text"" x=""{x + 10}"" y=""{currentY + 12}"">🔽 已隱藏 {hiddenCount} 個欄位 (共 {properties.Count} 個)</text>");
            }

            sb.AppendLine("</g>");

            return sb.ToString();
        }

        private string GetSvgStyles()
        {
            return @"<defs>
    <style>
        .entity-box { fill: #f0f8ff; stroke: #4682b4; stroke-width: 2; }
        .entity-header { fill: #4682b4; }
        .entity-name { fill: white; font-family: 'Microsoft JhengHei', Arial, sans-serif; font-size: 14px; font-weight: bold; }
        .entity-display-name { fill: white; font-family: 'Microsoft JhengHei', Arial, sans-serif; font-size: 10px; opacity: 0.9; }
        .property-text { fill: #333; font-family: 'Microsoft JhengHei', 'Courier New', monospace; font-size: 10px; }
        .property-display { fill: #666; font-family: 'Microsoft JhengHei', Arial, sans-serif; font-size: 9px; font-style: italic; }
        .pk-property { fill: #ff6b6b; font-weight: bold; }
        .fk-property { fill: #4ecdc4; }
        .truncated-text { fill: #E65100; font-family: 'Microsoft JhengHei', Arial, sans-serif; font-size: 9px; font-weight: bold; }
        .relationship-line { stroke: #666; stroke-width: 1.5; fill: none; marker-end: url(#arrowhead); }
        .relationship-label { fill: #666; font-family: Arial, sans-serif; font-size: 10px; }
    </style>
    <marker id=""arrowhead"" markerWidth=""10"" markerHeight=""10"" refX=""9"" refY=""3"" orient=""auto"">
        <polygon points=""0 0, 10 3, 0 6"" fill=""#666"" />
    </marker>
</defs>";
        }

        private string GenerateSvg(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout)
        {
            var sb = new StringBuilder();

            int maxX = layout.Values.Max(v => v.x) + EntityWidth + Padding * 2;
            int maxY = layout.Values.Max(v => v.y) + 600;

            sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{maxX}"" height=""{maxY}"" viewBox=""0 0 {maxX} {maxY}"">");

            sb.AppendLine(GetSvgStyles());

            string title = $"資料庫實體關聯圖 (ERD) - {typeof(TDbContext).Name}";

            sb.AppendLine($@"<text x=""{maxX / 2}"" y=""30"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 20px; font-weight: bold; fill: #333;"">{System.Security.SecurityElement.Escape(title)}</text>");
            sb.AppendLine($@"<text x=""{maxX / 2}"" y=""55"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 12px; fill: #666;"">✨ 含欄位顯示名稱 | 🔽 超過 {MaxPropertiesDisplayed} 個欄位時會顯示截斷標記</text>");

            sb.AppendLine(GenerateRelationships(entityTypes, layout));

            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateEntity(entityType, position.x, position.y + 70));
                }
            }

            int legendX = 20;
            int legendY = maxY - 80;

            sb.AppendLine($@"<g id=""legend"">");
            sb.AppendLine($@"<rect x=""{legendX}"" y=""{legendY}"" width=""250"" height=""70"" rx=""5"" style=""fill: #f5f5f5; stroke: #999; stroke-width: 1;"" />");
            sb.AppendLine($@"<text x=""{legendX + 10}"" y=""{legendY + 18}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 11px; font-weight: bold; fill: #333;"">圖例說明：</text>");
            sb.AppendLine($@"<text x=""{legendX + 10}"" y=""{legendY + 35}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 10px; fill: #666;"">🔽 = 實體有截斷欄位</text>");
            sb.AppendLine($@"<text x=""{legendX + 10}"" y=""{legendY + 50}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 10px; fill: #666;"">✂️ = 文字已截斷</text>");
            sb.AppendLine($@"<rect x=""{legendX + 10}"" y=""{legendY + 55}"" width=""15"" height=""10"" style=""fill: #FF9800;"" />");
            sb.AppendLine($@"<text x=""{legendX + 30}"" y=""{legendY + 64}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 10px; fill: #666;"">= 橙色標題表示有截斷</text>");
            sb.AppendLine($@"</g>");

            sb.AppendLine("</svg>");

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
                        int fromY = fromPos.y + EntityHeaderHeight + 120;

                        int toX = toPos.x + EntityWidth / 2;
                        int toY = toPos.y + EntityHeaderHeight + 120;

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
            int maxY = layout.Any() ? layout.Values.Max(v => v.y) + 600 : 800;

            float headerFooterSpace = 150;
            float pageWidth = Math.Min(maxX + 40, 3000);
            float pageHeight = Math.Min(maxY + headerFooterSpace, 3000);

            using MemoryStream ms = new MemoryStream();
            Document document = new Document(new Rectangle(pageWidth, pageHeight), 20, 20, 20, 20);
            PdfWriter writer = PdfWriter.GetInstance(document, ms);
            document.AddTitle($"ERD - {typeof(TDbContext).Name} (Enhanced)");
            document.AddAuthor("ERD Generator System");
            document.AddSubject("Database Entity Relationship Diagram with Display Names");
            document.AddCreator("ErdGeneratorServiceSingleEnhanced<T>");
            document.Open();

            PdfContentByte cb = writer.DirectContent;
            ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);

            float startY = 20;

            float titleWidth = canvas.MeasureWidth(title, chineseFont, 20);
            float titleX = (pageWidth - titleWidth) / 2;
            canvas.DrawString(title, chineseFont, 20, ErdPdfCanvas.DarkBlue, titleX, startY);
            startY += 35;

            string subtitle = $"✨ 含欄位顯示名稱 | 🔽 超過 {MaxPropertiesDisplayed} 個欄位時會顯示截斷標記";
            float subtitleWidth = canvas.MeasureWidth(subtitle, chineseFont, 8);
            float subtitleX = (pageWidth - subtitleWidth) / 2;
            canvas.DrawString(subtitle, chineseFont, 8, ErdPdfCanvas.Gray, subtitleX, startY);
            startY += 25;

            string info = $"共 {entities.Count} 個實體 | 產生時間: {DateTime.Now:yyyy-MM-dd HH:mm}";
            float infoWidth = canvas.MeasureWidth(info, chineseFont, 8);
            float infoX = (pageWidth - infoWidth) / 2;
            canvas.DrawString(info, chineseFont, 8, ErdPdfCanvas.Gray, infoX, startY);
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
            bool isTruncated = properties.Count > MaxPropertiesDisplayed;
            int hiddenCount = Math.Max(0, properties.Count - MaxPropertiesDisplayed);

            int displayedPropertyCount = Math.Min(properties.Count, MaxPropertiesDisplayed);
            int entityHeight = EntityHeaderHeight + displayedPropertyCount * PropertyHeight +
                               (isTruncated ? 35 : 10);

            canvas.FillRectangle(new Color(240, 248, 255), x, y, EntityWidth, entityHeight);
            canvas.StrokeRectangle(new Color(70, 130, 180), 2, x, y, EntityWidth, entityHeight);

            Color headerColor = isTruncated
                ? new Color(255, 152, 0)  // 橙色表示截斷
                : new Color(70, 130, 180); // 藍色正常

            canvas.FillRectangle(headerColor, x, y, EntityWidth, EntityHeaderHeight);

            string entityName = GetEntityShortName(entity.Name);
            string entityDisplayName = GetEntityDisplayName(entity);

            string entityNameWithIndicator = isTruncated ? $"🔽 {entityName}" : entityName;

            if (!string.IsNullOrEmpty(entityDisplayName))
            {
                float nameWidth = canvas.MeasureWidth(entityNameWithIndicator, englishFont, 9);
                float nameX = x + (EntityWidth - nameWidth) / 2;
                canvas.DrawString(entityNameWithIndicator, englishFont, 9, ErdPdfCanvas.White, nameX, y + 8);

                string displayLabel = $"({entityDisplayName})";
                float displayWidth = canvas.MeasureWidth(displayLabel, chineseFont, 8);
                float displayX = x + (EntityWidth - displayWidth) / 2;
                canvas.DrawString(displayLabel, chineseFont, 8, ErdPdfCanvas.White, displayX, y + 24);
            }
            else
            {
                float nameWidth = canvas.MeasureWidth(entityNameWithIndicator, englishFont, 9);
                float nameX = x + (EntityWidth - nameWidth) / 2;
                canvas.DrawString(entityNameWithIndicator, englishFont, 9, ErdPdfCanvas.White, nameX, y + 15);
            }

            int currentY = y + EntityHeaderHeight + 5;

            foreach (var property in properties.Take(MaxPropertiesDisplayed))
            {
                string icon = property.IsPrimaryKey() ? "PK" : property.IsForeignKey() ? "FK" : "";
                Color textColor = property.IsPrimaryKey()
                    ? new Color(255, 107, 107)
                    : property.IsForeignKey()
                    ? new Color(78, 205, 196)
                    : ErdPdfCanvas.Black;

                string propertyText = $"{icon} {property.Name}: {GetTypeName(property.ClrType)}";
                bool propertyTextTruncated = false;

                if (propertyText.Length > MaxPropertyTextLength)
                {
                    propertyText = propertyText.Substring(0, MaxPropertyTextLength - 4) + "...";
                    propertyTextTruncated = true;
                }

                if (propertyTextTruncated)
                {
                    propertyText = "✂️ " + propertyText;
                }

                canvas.DrawString(propertyText, englishFont, 7, textColor, x + 5, currentY);
                currentY += 12;

                string displayName = GetDisplayName(property);
                if (!string.IsNullOrEmpty(displayName))
                {
                    bool displayNameTruncated = false;

                    if (displayName.Length > MaxDisplayNameLength)
                    {
                        displayName = displayName.Substring(0, MaxDisplayNameLength - 4) + "...";
                        displayNameTruncated = true;
                    }

                    string displayPrefix = displayNameTruncated ? "  └ ✂️ " : "  └ ";
                    canvas.DrawString($"{displayPrefix}{displayName}", chineseFont, 8, new Color(100, 100, 100), x + 10, currentY);
                    currentY += 12;
                }
                else
                {
                    currentY += 6;
                }
            }

            if (isTruncated)
            {
                currentY += 5;

                canvas.FillRectangle(new Color(255, 243, 224), x + 5, currentY - 2, EntityWidth - 10, 22);
                canvas.StrokeRectangle(new Color(255, 152, 0), 1, x + 5, currentY - 2, EntityWidth - 10, 22);

                string truncationText = $"🔽 已隱藏 {hiddenCount} 個欄位";
                canvas.DrawString(truncationText, chineseFont, 8, new Color(230, 81, 0), x + 10, currentY + 2);

                string totalText = $"(共 {properties.Count} 個)";
                float totalWidth = canvas.MeasureWidth(totalText, englishFont, 7);
                canvas.DrawString(totalText, englishFont, 7, new Color(230, 81, 0), x + EntityWidth - totalWidth - 10, currentY + 2);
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
    /// 截斷設定資訊
    /// </summary>
    public class TruncationSettings
    {
        public int MaxPropertiesDisplayed { get; set; }
        public int MaxPropertyTextLength { get; set; }
        public int MaxDisplayNameLength { get; set; }
    }

    public class DatabaseStatisticsEnhanced
    {
        public string ContextName { get; set; } = string.Empty;
        public int EntityCount { get; set; }
        public int TotalProperties { get; set; }
        public int TotalRelationships { get; set; }
        public TruncationSettings TruncationSettings { get; set; } = new();
        public List<EntityInfoEnhanced> Entities { get; set; } = new();
    }

    public class EntityInfoEnhanced
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int PropertyCount { get; set; }
        public bool IsTruncated { get; set; }
        public int HiddenPropertyCount { get; set; }
        public int PrimaryKeyCount { get; set; }
        public int ForeignKeyCount { get; set; }
        public List<PropertyInfoEnhanced> Properties { get; set; } = new();
    }

    public class PropertyInfoEnhanced
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsPrimaryKey { get; set; }
        public bool IsForeignKey { get; set; }
        public bool IsNullable { get; set; }
    }
}
