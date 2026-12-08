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
    /// ERD 生成器服務 - 表格檢視版本
    /// 以表格形式顯示每個實體，包含：欄位、類型、長度、必要性、說明
    /// </summary>
    /// <typeparam name="TDbContext">資料庫內容類型</typeparam>
    public class ErdGeneratorServiceTableView<TDbContext>
        where TDbContext : DbContext
    {
        private readonly TDbContext _dbContext;
        private readonly ILogger<ErdGeneratorServiceTableView<TDbContext>> _logger;

        // 表格配置
        private const int TableWidth = 550;
        private const int HeaderHeight = 60;
        private const int RowHeight = 25;
        private const int HorizontalSpacing = 580;
        private const int VerticalSpacing = 50;
        private const int Padding = 20;
        
        // 欄位寬度
        private const int ColFieldWidth = 140;
        private const int ColTypeWidth = 80;
        private const int ColLengthWidth = 60;
        private const int ColRequiredWidth = 70;
        private const int ColDescWidth = 200;

        public ErdGeneratorServiceTableView(
            TDbContext dbContext,
            ILogger<ErdGeneratorServiceTableView<TDbContext>> logger)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// 取得設計時模型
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
        /// 生成表格檢視 SVG
        /// </summary>
        public string GenerateTableViewSvg()
        {
            try
            {
                _logger.LogInformation("開始生成 {DbContextName} 資料庫表格檢視...", typeof(TDbContext).Name);

                var model = GetDesignTimeModel();
                var entityTypes = model.GetEntityTypes().ToList();

                _logger.LogInformation($"發現 {entityTypes.Count} 個實體");

                var layout = CalculateLayout(entityTypes);
                var svg = GenerateSvg(entityTypes, layout);

                _logger.LogInformation("表格檢視 SVG 生成成功");
                return svg;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成表格檢視 SVG 失敗");
                throw;
            }
        }

        /// <summary>
        /// 生成表格檢視 PDF
        /// </summary>
        public byte[] GenerateTableViewPdf()
        {
            try
            {
                _logger.LogInformation("開始生成 {DbContextName} 資料庫表格檢視 PDF...", typeof(TDbContext).Name);

                PdfDocument pdf = new PdfDocument();
                
                pdf.DocumentInformation.Title = $"資料庫結構表 - {typeof(TDbContext).Name}";
                pdf.DocumentInformation.Author = "ERD Generator System";
                pdf.DocumentInformation.Subject = "Database Structure Table View";
                pdf.DocumentInformation.Creator = "ErdGeneratorServiceTableView<T>";

                string fontPath = GetChineseFontPath();
                PdfTrueTypeFont chineseTitleFont, chineseHeaderFont, chineseBodyFont, chineseSmallFont;
                PdfTrueTypeFont englishBodyFont, englishSmallFont;
                
                if (!string.IsNullOrEmpty(fontPath) && File.Exists(fontPath))
                {
                    chineseTitleFont = new PdfTrueTypeFont(fontPath, 20f);
                    chineseHeaderFont = new PdfTrueTypeFont(fontPath, 12f);
                    chineseBodyFont = new PdfTrueTypeFont(fontPath, 9f);
                    chineseSmallFont = new PdfTrueTypeFont(fontPath, 8f);
                    
                    _logger.LogInformation("使用中文字型文件: {FontPath}", fontPath);
                }
                else
                {
                    chineseTitleFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 20, FontStyle.Bold));
                    chineseHeaderFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 12, FontStyle.Bold));
                    chineseBodyFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 9, FontStyle.Regular));
                    chineseSmallFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 8, FontStyle.Regular));
                    
                    _logger.LogInformation("使用系統中文字型");
                }
                
                englishBodyFont = new PdfTrueTypeFont(new Font("Arial", 8, FontStyle.Regular));
                englishSmallFont = new PdfTrueTypeFont(new Font("Arial", 7, FontStyle.Regular));

                var model = GetDesignTimeModel();
                var entities = model.GetEntityTypes().ToList();
                string titleText = $"資料庫結構表 - {typeof(TDbContext).Name}";

                DrawTableViewOnPdf(pdf, entities, titleText, chineseTitleFont, chineseHeaderFont, 
                    chineseBodyFont, chineseSmallFont, englishBodyFont);

                AddPdfFooter(pdf, typeof(TDbContext).Name, chineseSmallFont, englishSmallFont);

                using var ms = new MemoryStream();
                pdf.SaveToStream(ms);
                var pdfBytes = ms.ToArray();

                _logger.LogInformation("表格檢視 PDF 生成成功，大小: {Size} bytes", pdfBytes.Length);
                return pdfBytes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成表格檢視 PDF 失敗: {Message}", ex.Message);
                return GenerateErrorPdf(ex);
            }
        }

        /// <summary>
        /// 取得屬性的顯示名稱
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
                catch { }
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
                catch { }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "無法取得實體 {EntityName} 的顯示名稱", entityType.Name);
            }

            return string.Empty;
        }

        /// <summary>
        /// 取得欄位長度
        /// </summary>
        private string GetMaxLength(IProperty property)
        {
            try
            {
                var maxLength = property.GetMaxLength();
                if (maxLength.HasValue)
                    return maxLength.Value.ToString();

                var precision = property.GetPrecision();
                var scale = property.GetScale();
                if (precision.HasValue && scale.HasValue)
                    return $"{precision},{scale}";
                else if (precision.HasValue)
                    return precision.Value.ToString();
            }
            catch { }

            return "-";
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
                
                errorPage.Canvas.DrawString("❌ 表格檢視生成失敗", titleFont, PdfBrushes.Red, 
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
            int currentX = Padding;
            int currentY = Padding;
            int maxWidthInRow = 1200;
            int maxHeightInRow = 0; // ✅ 追蹤當前行的最大高度
            
            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                var properties = entityType.GetProperties().ToList();
                
                // ✅ 計算當前表格的實際高度
                int tableHeight = HeaderHeight + (properties.Count + 1) * RowHeight + 10;
                
                // 檢查是否需要換行
                if (currentX + TableWidth > maxWidthInRow && currentX > Padding)
                {
                    currentX = Padding;
                    currentY += maxHeightInRow + 50; // ✅ 使用實際最大高度換行
                    maxHeightInRow = 0;
                }
                
                layout[entityType.Name] = (currentX, currentY);
                
                // ✅ 更新當前行的最大高度
                maxHeightInRow = Math.Max(maxHeightInRow, tableHeight);
                
                currentX += TableWidth + 30;
            }

            return layout;
        }

        private string GenerateSvg(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout)
        {
            var sb = new StringBuilder();

            // ✅ 正確計算 SVG 所需的總尺寸
            int maxX = Padding;
            int maxY = Padding;
            
            // 計算每個表格的實際位置和高度
            foreach (var entityType in entityTypes)
            {
                if (layout.TryGetValue(entityType.Name, out var pos))
                {
                    var properties = entityType.GetProperties().ToList();
                    int tableHeight = HeaderHeight + (properties.Count + 1) * RowHeight + 10;
                    
                    maxX = Math.Max(maxX, pos.x + TableWidth + Padding);
                    maxY = Math.Max(maxY, pos.y + tableHeight + 100);
                }
            }
            
            // ✅ 確保有足夠空間給標題和圖例
            int startY = 80;
            maxY += startY;

            sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{maxX}"" height=""{maxY}"" viewBox=""0 0 {maxX} {maxY}"">");
            
            sb.AppendLine(GetSvgStyles());

            string title = $"資料庫結構表 - {typeof(TDbContext).Name}";
            sb.AppendLine($@"<text x=""{maxX / 2}"" y=""30"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 20px; font-weight: bold; fill: #333;"">{System.Security.SecurityElement.Escape(title)}</text>");
            sb.AppendLine($@"<text x=""{maxX / 2}"" y=""55"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 12px; fill: #666;"">📋 表格檢視 | 🔑 主鍵 | 🔗 外鍵</text>");

            // ✅ 繪製所有表格
            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateTableForEntity(entityType, position.x, position.y + startY));
                }
            }

            // ✅ 圖例位置在所有表格之後
            AddLegendToSvg(sb, 20, maxY - 90);

            sb.AppendLine("</svg>");

            return sb.ToString();
        }

        private string GetSvgStyles()
        {
            return @"<defs>
    <style>
        .table-border { fill: white; stroke: #2196F3; stroke-width: 2; }
        .table-header { fill: #2196F3; }
        .table-header-text { fill: white; font-family: 'Microsoft JhengHei', Arial; font-size: 14px; font-weight: bold; }
        .table-subtitle { fill: white; font-family: 'Microsoft JhengHei', Arial; font-size: 10px; }
        .column-header { fill: #E3F2FD; stroke: #2196F3; stroke-width: 1; }
        .column-header-text { fill: #1565C0; font-family: 'Microsoft JhengHei', Arial; font-size: 10px; font-weight: bold; }
        .table-row { fill: white; stroke: #BBDEFB; stroke-width: 0.5; }
        .table-row-alt { fill: #F5F5F5; stroke: #BBDEFB; stroke-width: 0.5; }
        .cell-text { fill: #333; font-family: 'Microsoft JhengHei', 'Courier New'; font-size: 9px; }
        .pk-row { fill: #FFEBEE; }
        .fk-row { fill: #E0F2F1; }
        .pk-indicator { fill: #D32F2F; font-weight: bold; }
        .fk-indicator { fill: #00796B; font-weight: bold; }
    </style>
</defs>";
        }

        private string GenerateTableForEntity(IEntityType entityType, int x, int y)
        {
            var sb = new StringBuilder();
            var properties = entityType.GetProperties().ToList();
            
            // ✅ 正確計算表格高度
            int tableHeight = HeaderHeight + (properties.Count + 1) * RowHeight + 10;

            string entityShortName = GetEntityShortName(entityType.Name);
            string entityDisplayName = GetEntityDisplayName(entityType);
            string entityFullName = !string.IsNullOrEmpty(entityDisplayName) 
                ? $"{entityShortName} ({entityDisplayName})" 
                : entityShortName;

            sb.AppendLine($@"<g id=""table-{entityShortName}"" transform=""translate({x}, {y})"">");
            
            // ✅ 使用計算出的實際高度
            sb.AppendLine($@"<rect class=""table-border"" width=""{TableWidth}"" height=""{tableHeight}"" rx=""5"" />");
            
            sb.AppendLine($@"<rect class=""table-header"" width=""{TableWidth}"" height=""{HeaderHeight}"" rx=""5"" />");
            sb.AppendLine($@"<rect class=""table-header"" width=""{TableWidth}"" height=""{HeaderHeight / 2}"" />");
            
            sb.AppendLine($@"<text class=""table-header-text"" x=""{TableWidth / 2}"" y=""25"" text-anchor=""middle"">{System.Security.SecurityElement.Escape(entityFullName)}</text>");
            sb.AppendLine($@"<text class=""table-subtitle"" x=""{TableWidth / 2}"" y=""45"" text-anchor=""middle"">共 {properties.Count} 個欄位</text>");

            int currentY = HeaderHeight + 5;
            
            DrawTableHeaderRow(sb, currentY);
            currentY += RowHeight;

            int rowIndex = 0;
            foreach (var property in properties)
            {
                bool isAltRow = rowIndex % 2 == 1;
                DrawTableDataRow(sb, property, currentY, isAltRow);
                currentY += RowHeight;
                rowIndex++;
            }

            sb.AppendLine("</g>");

            return sb.ToString();
        }

        private void DrawTableHeaderRow(StringBuilder sb, int y)
        {
            int x = 0;
            
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColFieldWidth}"" height=""{RowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">欄位名稱</text>");
            x += ColFieldWidth;
            
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColTypeWidth}"" height=""{RowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">類型</text>");
            x += ColTypeWidth;
            
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColLengthWidth}"" height=""{RowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">長度</text>");
            x += ColLengthWidth;
            
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColRequiredWidth}"" height=""{RowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">必要性</text>");
            x += ColRequiredWidth;
            
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColDescWidth}"" height=""{RowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">說明</text>");
        }

        private void DrawTableDataRow(StringBuilder sb, IProperty property, int y, bool isAltRow)
        {
            int x = 0;
            
            string rowClass = "table-row";
            if (property.IsPrimaryKey())
                rowClass = "pk-row";
            else if (property.IsForeignKey())
                rowClass = "fk-row";
            else if (isAltRow)
                rowClass = "table-row-alt";
            
            sb.AppendLine($@"<rect class=""{rowClass}"" x=""0"" y=""{y}"" width=""{TableWidth}"" height=""{RowHeight}"" />");
            
            string fieldIcon = "";
            string fieldClass = "cell-text";
            if (property.IsPrimaryKey())
            {
                fieldIcon = "🔑 ";
                fieldClass = "pk-indicator";
            }
            else if (property.IsForeignKey())
            {
                fieldIcon = "🔗 ";
                fieldClass = "fk-indicator";
            }
            
            string fieldName = property.Name;
            
            sb.AppendLine($@"<text class=""{fieldClass}"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(fieldIcon + fieldName)}</text>");
            
            sb.AppendLine($@"<line x1=""{ColFieldWidth}"" y1=""{y}"" x2=""{ColFieldWidth}"" y2=""{y + RowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColFieldWidth;
            
            string typeName = GetTypeName(property.ClrType);
            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(typeName)}</text>");
            
            sb.AppendLine($@"<line x1=""{x + ColTypeWidth}"" y1=""{y}"" x2=""{x + ColTypeWidth}"" y2=""{y + RowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColTypeWidth;
            
            string length = GetMaxLength(property);
            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(length)}</text>");
            
            sb.AppendLine($@"<line x1=""{x + ColLengthWidth}"" y1=""{y}"" x2=""{x + ColLengthWidth}"" y2=""{y + RowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColLengthWidth;
            
            string required = property.IsNullable ? "可空" : "必填";
            if (property.IsPrimaryKey())
                required = "PK";
            else if (property.IsForeignKey())
                required = "FK";
            
            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{required}</text>");
            
            sb.AppendLine($@"<line x1=""{x + ColRequiredWidth}"" y1=""{y}"" x2=""{x + ColRequiredWidth}"" y2=""{y + RowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColRequiredWidth;
            
            string description = GetDisplayName(property);
            if (string.IsNullOrEmpty(description))
                description = "-";
            
            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(description)}</text>");
        }

        private void AddLegendToSvg(StringBuilder sb, int x, int y)
        {
            sb.AppendLine($@"<g id=""legend"">");
            sb.AppendLine($@"<rect x=""{x}"" y=""{y}"" width=""280"" height=""80"" rx=""5"" style=""fill: #f5f5f5; stroke: #999; stroke-width: 1;"" />");
            sb.AppendLine($@"<text x=""{x + 10}"" y=""{y + 18}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 11px; font-weight: bold; fill: #333;"">圖例說明：</text>");
            
            sb.AppendLine($@"<rect x=""{x + 10}"" y=""{y + 28}"" width=""20"" height=""12"" style=""fill: #FFEBEE; stroke: #D32F2F;"" />");
            sb.AppendLine($@"<text x=""{x + 35}"" y=""{y + 38}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 10px; fill: #666;"">🔑 主鍵 (Primary Key)</text>");
            
            sb.AppendLine($@"<rect x=""{x + 10}"" y=""{y + 48}"" width=""20"" height=""12"" style=""fill: #E0F2F1; stroke: #00796B;"" />");
            sb.AppendLine($@"<text x=""{x + 35}"" y=""{y + 58}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 10px; fill: #666;"">🔗 外鍵 (Foreign Key)</text>");
            
            sb.AppendLine($@"<rect x=""{x + 10}"" y=""{y + 68}"" width=""20"" height=""12"" style=""fill: white; stroke: #BBDEFB;"" />");
            sb.AppendLine($@"<text x=""{x + 35}"" y=""{y + 78}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 10px; fill: #666;"">一般欄位</text>");
            
            sb.AppendLine($@"</g>");
        }

        private void DrawTableViewOnPdf(PdfDocument pdf, List<IEntityType> entities, string title,
            PdfTrueTypeFont chineseTitleFont, PdfTrueTypeFont chineseHeaderFont,
            PdfTrueTypeFont chineseBodyFont, PdfTrueTypeFont chineseSmallFont,
            PdfTrueTypeFont englishBodyFont)
        {
            float pageWidth = 842; // A4 橫向
            float pageHeight = 595;
            SizeF pageSize = new SizeF(pageWidth, pageHeight);
            
            PdfPageBase page = pdf.Pages.Add(pageSize, new PdfMargins(20));
            
            float startY = 20;
            float currentY = startY;
            float bottomMargin = 50; // 頁面底部邊距
    
            // 標題
            var titleSize = chineseTitleFont.MeasureString(title);
            float titleX = (page.Canvas.ClientSize.Width - titleSize.Width) / 2;
            page.Canvas.DrawString(title, chineseTitleFont, PdfBrushes.DarkBlue, new PointF(titleX, currentY));
            currentY += 35;
            
            string subtitle = $"📋 表格檢視 | 共 {entities.Count} 個實體 | 產生時間: {DateTime.Now:yyyy-MM-dd HH:mm}";
            var subtitleSize = chineseSmallFont.MeasureString(subtitle);
            float subtitleX = (page.Canvas.ClientSize.Width - subtitleSize.Width) / 2;
            page.Canvas.DrawString(subtitle, chineseSmallFont, PdfBrushes.Gray, new PointF(subtitleX, currentY));
            currentY += 25;
    
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(180, 180, 180), 1),
                new PointF(20, currentY), new PointF(page.Canvas.ClientSize.Width - 20, currentY));
            currentY += 20;
    
            // 繪製每個實體的表格
            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                var properties = entity.GetProperties().ToList();
                
                // ✅ 檢查是否需要分頁繪製
                float availableHeight = page.Canvas.ClientSize.Height - currentY - bottomMargin;
                float titleAndHeaderHeight = 35 + 22; // 標題 + 欄位標題行
                
                // 如果連標題都放不下，換新頁
                if (availableHeight < titleAndHeaderHeight + 22) // 至少要能放一行資料
                {
                    page = pdf.Pages.Add(pageSize, new PdfMargins(20));
                    currentY = 20;
                    availableHeight = page.Canvas.ClientSize.Height - currentY - bottomMargin;
                }
                
                // ✅ 繪製可能跨頁的表格
                currentY = DrawEntityTableWithPaging(pdf, ref page, entity, 20, currentY, 
                    chineseHeaderFont, chineseBodyFont, chineseSmallFont, englishBodyFont,
                    pageSize, bottomMargin);
                
                currentY += 30; // 表格之間的間距
            }
        }

        /// <summary>
        /// 繪製實體表格（支援跨頁）
        /// </summary>
        private float DrawEntityTableWithPaging(
            PdfDocument pdf, 
            ref PdfPageBase page, 
            IEntityType entity, 
            float x, 
            float startY,
            PdfTrueTypeFont headerFont, 
            PdfTrueTypeFont bodyFont, 
            PdfTrueTypeFont chineseSmallFont, 
            PdfTrueTypeFont englishBodyFont,
            SizeF pageSize,
            float bottomMargin)
        {
            var properties = entity.GetProperties().ToList();
            float tableWidth = 760;
            float rowHeight = 22;
            float currentY = startY;
            
            // 欄位寬度
            float colFieldWidth = 180;
            float colTypeWidth = 100;
            float colLengthWidth = 70;
            float colRequiredWidth = 80;
            float colDescWidth = 330;
            
            string entityName = GetEntityShortName(entity.Name);
            string entityDisplayName = GetEntityDisplayName(entity);
            string entityFullName = !string.IsNullOrEmpty(entityDisplayName) 
                ? $"{entityName} ({entityDisplayName})" 
                : entityName;
            
            // ✅ 第一頁：繪製標題欄
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                new RectangleF(x, currentY, tableWidth, 35));
            
            page.Canvas.DrawString(entityFullName, headerFont, PdfBrushes.White,
                new PointF(x + 10, currentY + 10));
            
            string entityCount = $"共 {properties.Count} 個欄位";
            page.Canvas.DrawString(entityCount, chineseSmallFont, PdfBrushes.White,
                new PointF(x + tableWidth - 100, currentY + 12));
            
            float tableStartY = currentY; // 記錄表格起始位置
            currentY += 35;
            
            // ✅ 繪製欄位標題行
            DrawColumnHeaders(page, x, currentY, tableWidth, rowHeight, bodyFont,
                colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);
            currentY += rowHeight;
            
            // ✅ 繪製資料行（支援跨頁）
            int rowIndex = 0;
            int startRowIndex = 0; // 記錄從哪一行開始繪製
            
            foreach (var property in properties)
            {
                // 檢查是否需要換頁
                if (currentY + rowHeight > page.Canvas.ClientSize.Height - bottomMargin)
                {
                    // ✅ 繪製當前頁的底部邊框
                    page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                        new PointF(x, currentY), new PointF(x + tableWidth, currentY));
                    
                    // 繪製當前頁的外框
                    page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 2),
                        new RectangleF(x, tableStartY, tableWidth, currentY - tableStartY));
                    
                    // ✅ 繪製續頁標記
                    string continuationText = $"({entityName} 續...)";
                    page.Canvas.DrawString(continuationText, chineseSmallFont, 
                        new PdfSolidBrush(new PdfRGBColor(100, 100, 100)),
                        new PointF(x + tableWidth - 100, currentY + 5));
                    
                    // 創建新頁
                    page = pdf.Pages.Add(pageSize, new PdfMargins(20));
                    currentY = 20;
                    tableStartY = currentY;
                    
                    // ✅ 在新頁重複繪製表格標題
                    page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                        new RectangleF(x, currentY, tableWidth, 35));
                    
                    page.Canvas.DrawString($"{entityFullName} (續)", headerFont, PdfBrushes.White,
                        new PointF(x + 10, currentY + 10));
                    
                    string progressText = $"第 {startRowIndex + 1}-{rowIndex + 1} 列 / 共 {properties.Count} 列";
                    page.Canvas.DrawString(progressText, chineseSmallFont, PdfBrushes.White,
                        new PointF(x + tableWidth - 180, currentY + 12));
                    
                    currentY += 35;
                    
                    // ✅ 重複繪製欄位標題行
                    DrawColumnHeaders(page, x, currentY, tableWidth, rowHeight, bodyFont,
                        colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);
                    currentY += rowHeight;
                    
                    startRowIndex = rowIndex;
                }
                
                // 繪製資料行
                DrawPropertyRow(page, property, x, currentY, tableWidth, rowHeight,
                    rowIndex, colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth,
                    chineseSmallFont, englishBodyFont);
                
                currentY += rowHeight;
                rowIndex++;
            }
            
            // ✅ 繪製最後一頁的底部邊框
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(x, currentY), new PointF(x + tableWidth, currentY));
            
            // 繪製外框
            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 2),
                new RectangleF(x, tableStartY, tableWidth, currentY - tableStartY));
            
            return currentY;
        }

        /// <summary>
        /// 繪製欄位標題行
        /// </summary>
        private void DrawColumnHeaders(
            PdfPageBase page, 
            float x, 
            float y, 
            float tableWidth, 
            float rowHeight,
            PdfTrueTypeFont bodyFont,
            float colFieldWidth,
            float colTypeWidth,
            float colLengthWidth,
            float colRequiredWidth)
        {
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(227, 242, 253)),
                new RectangleF(x, y, tableWidth, rowHeight));
            
            var headerBrush = new PdfSolidBrush(new PdfRGBColor(21, 101, 192));
            
            float colX = x + 8;
            page.Canvas.DrawString("欄位名稱", bodyFont, headerBrush,
                new PointF(colX, y + 6));
            
            colX += colFieldWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            colX += 8;
            page.Canvas.DrawString("類型", bodyFont, headerBrush,
                new PointF(colX, y + 6));
            
            colX += colTypeWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            colX += 8;
            page.Canvas.DrawString("長度", bodyFont, headerBrush,
                new PointF(colX, y + 6));
            
            colX += colLengthWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            colX += 8;
            page.Canvas.DrawString("必要性", bodyFont, headerBrush,
                new PointF(colX, y + 6));
            
            colX += colRequiredWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            colX += 8;
            page.Canvas.DrawString("說明", bodyFont, headerBrush,
                new PointF(colX, y + 6));
        }

        /// <summary>
        /// 繪製單一屬性行
        /// </summary>
        private void DrawPropertyRow(
            PdfPageBase page,
            IProperty property,
            float x,
            float y,
            float tableWidth,
            float rowHeight,
            int rowIndex,
            float colFieldWidth,
            float colTypeWidth,
            float colLengthWidth,
            float colRequiredWidth,
            PdfTrueTypeFont chineseSmallFont,
            PdfTrueTypeFont englishBodyFont)
        {
            // 背景色
            PdfBrush bgBrush;
            if (property.IsPrimaryKey())
                bgBrush = new PdfSolidBrush(new PdfRGBColor(255, 235, 238));
            else if (property.IsForeignKey())
                bgBrush = new PdfSolidBrush(new PdfRGBColor(224, 242, 241));
            else
                bgBrush = rowIndex % 2 == 0 ? PdfBrushes.White : new PdfSolidBrush(new PdfRGBColor(250, 250, 250));
            
            page.Canvas.DrawRectangle(bgBrush, new RectangleF(x, y, tableWidth, rowHeight));
            
            float colX = x + 8;
            
            // 欄位名稱
            string fieldIcon = "";
            PdfBrush textBrush = PdfBrushes.Black;
            if (property.IsPrimaryKey())
            {
                fieldIcon = "PK ";
                textBrush = new PdfSolidBrush(new PdfRGBColor(211, 47, 47));
            }
            else if (property.IsForeignKey())
            {
                fieldIcon = "FK ";
                textBrush = new PdfSolidBrush(new PdfRGBColor(0, 121, 107));
            }
            
            string fieldName = property.Name;
            page.Canvas.DrawString(fieldIcon + fieldName, englishBodyFont, textBrush,
                new PointF(colX, y + 6));
            
            colX += colFieldWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            // 類型
            colX += 8;
            string typeName = GetTypeName(property.ClrType);
            page.Canvas.DrawString(typeName, englishBodyFont, PdfBrushes.Black,
                new PointF(colX, y + 6));
            
            colX += colTypeWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            // 長度
            colX += 8;
            string length = GetMaxLength(property);
            page.Canvas.DrawString(length, englishBodyFont, PdfBrushes.Black,
                new PointF(colX, y + 6));
            
            colX += colLengthWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            // 必要性
            colX += 8;
            string required = property.IsNullable ? "可空" : "必填";
            if (property.IsPrimaryKey())
                required = "主鍵";
            else if (property.IsForeignKey())
                required = "外鍵";
            
            page.Canvas.DrawString(required, chineseSmallFont, PdfBrushes.Black,
                new PointF(colX, y + 6));
            
            colX += colRequiredWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));
            
            // 說明
            colX += 8;
            string description = GetDisplayName(property);
            if (string.IsNullOrEmpty(description))
                description = "-";
            
            page.Canvas.DrawString(description, chineseSmallFont, PdfBrushes.Black,
                new PointF(colX, y + 6));
            
            // 水平分隔線
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(x, y), new PointF(x + tableWidth, y));
        }

        private void AddPdfFooter(PdfDocument pdf, string dbName, 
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
    }
}