using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text;
using System.Reflection;
using Spire.Pdf;
using Spire.Pdf.Graphics;
using System.Drawing;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace NIECheck.Services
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

                PdfDocument pdf = new PdfDocument();

                pdf.DocumentInformation.Title = $"ERD - {typeof(TDbContext).Name} (Enhanced)";
                pdf.DocumentInformation.Author = "ERD Generator System";
                pdf.DocumentInformation.Subject = "Database Entity Relationship Diagram with Display Names";
                pdf.DocumentInformation.Creator = "ErdGeneratorServiceSingleEnhanced<T>";

                string fontPath = GetChineseFontPath();
                PdfTrueTypeFont chineseTitleFont, chineseHeaderFont, chineseBodyFont, chineseSmallFont;
                PdfTrueTypeFont englishTitleFont, englishHeaderFont, englishBodyFont, englishSmallFont;

                if (!string.IsNullOrEmpty(fontPath) && File.Exists(fontPath))
                {
                    chineseTitleFont = new PdfTrueTypeFont(fontPath, 20f);
                    chineseHeaderFont = new PdfTrueTypeFont(fontPath, 14f);
                    chineseBodyFont = new PdfTrueTypeFont(fontPath, 10f);
                    chineseSmallFont = new PdfTrueTypeFont(fontPath, 8f);

                    _logger.LogInformation("使用中文字型文件: {FontPath}", fontPath);
                }
                else
                {
                    chineseTitleFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 20, FontStyle.Bold));
                    chineseHeaderFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 14, FontStyle.Bold));
                    chineseBodyFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 10, FontStyle.Regular));
                    chineseSmallFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 8, FontStyle.Regular));

                    _logger.LogInformation("使用系統中文字型");
                }

                englishTitleFont = new PdfTrueTypeFont(new Font("Arial", 20, FontStyle.Bold));
                englishHeaderFont = new PdfTrueTypeFont(new Font("Arial", 14, FontStyle.Bold));
                englishBodyFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));
                englishSmallFont = new PdfTrueTypeFont(new Font("Arial", 7, FontStyle.Regular));

                var model = GetDesignTimeModel();
                var entities = model.GetEntityTypes().ToList();
                string titleText = $"資料庫實體關聯圖 (ERD) - {typeof(TDbContext).Name}";

                DrawErdDirectlyOnPdf(pdf, entities, titleText, chineseTitleFont, chineseHeaderFont,
                    chineseBodyFont, chineseSmallFont, englishBodyFont, englishSmallFont);

                AddPdfFooterDirect(pdf, typeof(TDbContext).Name, chineseSmallFont, englishSmallFont);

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
                                  $"時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";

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

        private string GenerateEntity(IEntityType entityType, int x, int y)
        {
            var sb = new StringBuilder();
            var properties = entityType.GetProperties().ToList();
            bool isTruncated = properties.Count > MaxPropertiesDisplayed;
            int hiddenCount = Math.Max(0, properties.Count - MaxPropertiesDisplayed);
            
            // ✅ 計算實體高度（考慮截斷）
            int displayedPropertyCount = Math.Min(properties.Count, MaxPropertiesDisplayed);
            int entityHeight = EntityHeaderHeight + displayedPropertyCount * PropertyHeight + 
                               (isTruncated ? 35 : 10); // 截斷時增加額外空間

            string entityShortName = GetEntityShortName(entityType.Name);
            string entityDisplayName = GetEntityDisplayName(entityType);
            
            // ✅ 在實體名稱旁添加截斷圖示
            string entityNameWithIndicator = isTruncated ? $"🔽 {entityShortName}" : entityShortName;

            sb.AppendLine($@"<g id=""{entityShortName}"" transform=""translate({x}, {y})"">");
            
            sb.AppendLine($@"<rect class=""entity-box"" width=""{EntityWidth}"" height=""{entityHeight}"" rx=""5"" />");
            
            // ✅ 如果有截斷，使用橙色標題欄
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
            
            // ✅ 只顯示前 MaxPropertiesDisplayed 個屬性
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
                
                // ✅ 屬性文字截斷檢查
                if (propertyText.Length > MaxPropertyTextLength)
                {
                    propertyText = propertyText.Substring(0, MaxPropertyTextLength - 4) + "...";
                    propertyTextTruncated = true;
                }
                
                if (!property.IsNullable && !property.IsPrimaryKey())
                {
                    propertyText += " *";
                }
                
                // ✅ 如果屬性文字被截斷，添加 ✂️ 圖示
                if (propertyTextTruncated)
                {
                    propertyText = "✂️ " + propertyText;
                }

                sb.AppendLine($@"<text class=""{propertyClass}"" x=""10"" y=""{currentY + 12}"">{System.Security.SecurityElement.Escape(propertyText)}</text>");
                
                string displayName = GetDisplayName(property);
                if (!string.IsNullOrEmpty(displayName))
                {
                    bool displayNameTruncated = false;
                    
                    // ✅ 顯示名稱截斷檢查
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
            
            // ✅ 顯示截斷資訊（醒目的橙色框）
            if (isTruncated)
            {
                currentY += 5;
                
                // 繪製橙色背景框
                sb.AppendLine($@"<rect x=""{x + 5}"" y=""{currentY - 2}"" width=""{EntityWidth - 10}"" height=""22"" 
                    rx=""3"" style=""fill: #FFF3E0; stroke: #FF9800; stroke-width: 1;"" />");
                
                // 截斷文字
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

            // ✅ 添加圖例說明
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

        private void DrawErdDirectlyOnPdf(PdfDocument pdf, List<IEntityType> entities, string title,
            PdfTrueTypeFont chineseTitleFont, PdfTrueTypeFont chineseHeaderFont,
            PdfTrueTypeFont chineseBodyFont, PdfTrueTypeFont chineseSmallFont,
            PdfTrueTypeFont englishBodyFont, PdfTrueTypeFont englishSmallFont)
        {
            var layout = CalculateLayout(entities);

            int maxX = layout.Any() ? layout.Values.Max(v => v.x) + EntityWidth + Padding * 2 : 800;
            int maxY = layout.Any() ? layout.Values.Max(v => v.y) + 600 : 800;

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
            startY += 35;

            string subtitle = $"✨ 含欄位顯示名稱 | 🔽 超過 {MaxPropertiesDisplayed} 個欄位時會顯示截斷標記";
            var subtitleSize = chineseSmallFont.MeasureString(subtitle);
            float subtitleX = (page.Canvas.ClientSize.Width - subtitleSize.Width) / 2;
            page.Canvas.DrawString(subtitle, chineseSmallFont, PdfBrushes.Gray, new PointF(subtitleX, startY));
            startY += 25;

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
                        englishBodyFont, englishSmallFont, chineseSmallFont, chineseBodyFont);
                }
            }
        }

        private void DrawEntityBox(PdfPageBase page, IEntityType entity, int x, int y,
            PdfTrueTypeFont englishBodyFont, PdfTrueTypeFont englishSmallFont,
            PdfTrueTypeFont chineseSmallFont, PdfTrueTypeFont chineseBodyFont)
        {
            var properties = entity.GetProperties().ToList();
            bool isTruncated = properties.Count > MaxPropertiesDisplayed;
            int hiddenCount = Math.Max(0, properties.Count - MaxPropertiesDisplayed);

            // ✅ 增加高度以容納截斷指示器
            int displayedPropertyCount = Math.Min(properties.Count, MaxPropertiesDisplayed);
            int entityHeight = EntityHeaderHeight + displayedPropertyCount * PropertyHeight +
                               (isTruncated ? 35 : 10); // 截斷時增加額外空間

            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(240, 248, 255)),
                new RectangleF(x, y, EntityWidth, entityHeight));

            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(70, 130, 180), 2),
                new RectangleF(x, y, EntityWidth, entityHeight));

            // ✅ 如果有截斷，標題欄顯示警告色
            var headerColor = isTruncated
                ? new PdfRGBColor(255, 152, 0)  // 橙色表示截斷
                : new PdfRGBColor(70, 130, 180); // 藍色正常

            page.Canvas.DrawRectangle(new PdfSolidBrush(headerColor),
                new RectangleF(x, y, EntityWidth, EntityHeaderHeight));

            string entityName = GetEntityShortName(entity.Name);
            string entityDisplayName = GetEntityDisplayName(entity);

            // ✅ 在實體名稱旁添加截斷圖示
            string entityNameWithIndicator = isTruncated ? $"🔽 {entityName}" : entityName;

            if (!string.IsNullOrEmpty(entityDisplayName))
            {
                var nameSize = englishBodyFont.MeasureString(entityNameWithIndicator);
                float nameX = x + (EntityWidth - nameSize.Width) / 2;
                page.Canvas.DrawString(entityNameWithIndicator, englishBodyFont, PdfBrushes.White,
                    new PointF(nameX, y + 8));

                var displaySize = chineseSmallFont.MeasureString($"({entityDisplayName})");
                float displayX = x + (EntityWidth - displaySize.Width) / 2;
                page.Canvas.DrawString($"({entityDisplayName})", chineseSmallFont, PdfBrushes.White,
                    new PointF(displayX, y + 24));
            }
            else
            {
                var nameSize = englishBodyFont.MeasureString(entityNameWithIndicator);
                float nameX = x + (EntityWidth - nameSize.Width) / 2;
                page.Canvas.DrawString(entityNameWithIndicator, englishBodyFont, PdfBrushes.White,
                    new PointF(nameX, y + 15));
            }

            int currentY = y + EntityHeaderHeight + 5;

            // 顯示屬性（最多 MaxPropertiesDisplayed 個）
            foreach (var property in properties.Take(MaxPropertiesDisplayed))
            {
                string icon = property.IsPrimaryKey() ? "PK" : property.IsForeignKey() ? "FK" : "";
                PdfBrush textBrush = property.IsPrimaryKey()
                    ? new PdfSolidBrush(new PdfRGBColor(255, 107, 107))
                    : property.IsForeignKey()
                    ? new PdfSolidBrush(new PdfRGBColor(78, 205, 196))
                    : PdfBrushes.Black;

                string propertyText = $"{icon} {property.Name}: {GetTypeName(property.ClrType)}";
                bool propertyTextTruncated = false;

                // ✅ 屬性文字截斷指示
                if (propertyText.Length > MaxPropertyTextLength)
                {
                    propertyText = propertyText.Substring(0, MaxPropertyTextLength - 4) + "...";
                    propertyTextTruncated = true;
                }

                // ✅ 如果屬性文字被截斷，添加 ✂️ 圖示
                if (propertyTextTruncated)
                {
                    propertyText = "✂️ " + propertyText;
                }

                page.Canvas.DrawString(propertyText, englishSmallFont, textBrush,
                    new PointF(x + 5, currentY));

                currentY += 12;

                string displayName = GetDisplayName(property);
                if (!string.IsNullOrEmpty(displayName))
                {
                    bool displayNameTruncated = false;

                    // ✅ 顯示名稱截斷指示
                    if (displayName.Length > MaxDisplayNameLength)
                    {
                        displayName = displayName.Substring(0, MaxDisplayNameLength - 4) + "...";
                        displayNameTruncated = true;
                    }

                    string displayPrefix = displayNameTruncated ? "  └ ✂️ " : "  └ ";
                    page.Canvas.DrawString($"{displayPrefix}{displayName}", chineseSmallFont,
                        new PdfSolidBrush(new PdfRGBColor(100, 100, 100)),
                        new PointF(x + 10, currentY));
                    currentY += 12;
                }
                else
                {
                    currentY += 6;
                }
            }

            // ✅ 顯示截斷資訊（醒目的橙色框）
            if (isTruncated)
            {
                currentY += 5;

                // 繪製橙色背景框
                page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(255, 243, 224)),
                    new RectangleF(x + 5, currentY - 2, EntityWidth - 10, 22));

                page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(255, 152, 0), 1),
                    new RectangleF(x + 5, currentY - 2, EntityWidth - 10, 22));

                string truncationText = $"🔽 已隱藏 {hiddenCount} 個欄位";
                page.Canvas.DrawString(truncationText, chineseSmallFont,
                    new PdfSolidBrush(new PdfRGBColor(230, 81, 0)),
                    new PointF(x + 10, currentY + 2));

                string totalText = $"(共 {properties.Count} 個)";
                var totalSize = englishSmallFont.MeasureString(totalText);
                page.Canvas.DrawString(totalText, englishSmallFont,
                    new PdfSolidBrush(new PdfRGBColor(230, 81, 0)),
                    new PointF(x + EntityWidth - totalSize.Width - 10, currentY + 2));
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