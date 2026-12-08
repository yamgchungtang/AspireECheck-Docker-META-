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
    /// ERD 生成器服務 - 組合版本
    /// 包含 ERD 圖和表格檢視，並支援互相跳轉
    /// </summary>
    public class ErdGeneratorServiceCombined<TDbContext>
        where TDbContext : DbContext
    {
        private readonly TDbContext _dbContext;
        private readonly ILogger<ErdGeneratorServiceCombined<TDbContext>> _logger;
        private readonly IConfiguration _configuration;

        // ERD 配置
        private const int EntityWidth = 200;
        private const int EntityHeaderHeight = 40;
        private const int PropertyHeight = 25;
        private const int HorizontalSpacing = 250;
        private const int VerticalSpacing = 300;

        // 表格配置
        private const int TableWidth = 550;
        private const int TableHeaderHeight = 60;
        private const int TableRowHeight = 25;
        private const int Padding = 20;

        // 表格欄位寬度
        private const int ColFieldWidth = 140;
        private const int ColTypeWidth = 80;
        private const int ColLengthWidth = 60;
        private const int ColRequiredWidth = 70;
        private const int ColDescWidth = 200;

        private const int MaxPropertiesInErd = 8;

        public ErdGeneratorServiceCombined(
            TDbContext dbContext,
            ILogger<ErdGeneratorServiceCombined<TDbContext>> logger,
            IConfiguration configuration)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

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

        #region SVG Generation

        public string GenerateCombinedViewSvg()
        {
            try
            {
                _logger.LogInformation("開始生成組合檢視 SVG...");

                var model = GetDesignTimeModel();
                var entityTypes = model.GetEntityTypes().ToList();

                var sb = new StringBuilder();

                var erdLayout = CalculateErdLayout(entityTypes);
                int erdMaxX = erdLayout.Any() ? erdLayout.Values.Max(v => v.x) + EntityWidth + Padding * 2 : 1200;
                int erdMaxY = erdLayout.Any() ? erdLayout.Values.Max(v => v.y) + 400 : 600;

                var tableLayout = CalculateTableLayout(entityTypes);
                int tableMaxX = tableLayout.maxX;
                int tableMaxY = tableLayout.maxY;

                int totalWidth = Math.Max(erdMaxX, tableMaxX);
                int totalHeight = erdMaxY + 150 + tableMaxY;

                sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{totalWidth}"" height=""{totalHeight}"" viewBox=""0 0 {totalWidth} {totalHeight}"">");

                sb.AppendLine(GetCombinedStyles());

                string title = $"資料庫完整文件 - {typeof(TDbContext).Name}";
                sb.AppendLine($@"<text x=""{totalWidth / 2}"" y=""30"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 24px; font-weight: bold; fill: #333;"">{System.Security.SecurityElement.Escape(title)}</text>");
                sb.AppendLine($@"<text x=""{totalWidth / 2}"" y=""60"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 14px; fill: #666;"">📊 實體關聯圖 + 📋 詳細表格檢視</text>");

                int currentY = 90;

                sb.AppendLine($@"<g id=""erd-section"">");
                sb.AppendLine($@"<rect x=""20"" y=""{currentY}"" width=""{totalWidth - 40}"" height=""50"" rx=""5"" style=""fill: #E3F2FD; stroke: #2196F3; stroke-width: 2;"" />");
                sb.AppendLine($@"<text x=""40"" y=""{currentY + 32}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 18px; font-weight: bold; fill: #1565C0;"">📊 實體關聯圖 (ERD)</text>");
                DrawNavigationButton(sb, totalWidth - 220, currentY + 10, "⬇ 跳到表格檢視", "#table-section");
                currentY += 70;
                sb.AppendLine(GenerateErdSection(entityTypes, erdLayout, currentY));
                currentY += erdMaxY + 50;
                sb.AppendLine("</g>");

                sb.AppendLine($@"<line x1=""20"" y1=""{currentY}"" x2=""{totalWidth - 20}"" y2=""{currentY}"" stroke=""#BDBDBD"" stroke-width=""2"" stroke-dasharray=""5,5"" />");
                currentY += 50;

                sb.AppendLine($@"<g id=""table-section"">");
                sb.AppendLine($@"<rect x=""20"" y=""{currentY}"" width=""{totalWidth - 40}"" height=""50"" rx=""5"" style=""fill: #FFF3E0; stroke: #FF9800; stroke-width: 2;"" />");
                sb.AppendLine($@"<text x=""40"" y=""{currentY + 32}"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 18px; font-weight: bold; fill: #E65100;"">📋 詳細表格檢視</text>");
                DrawNavigationButton(sb, totalWidth - 220, currentY + 10, "⬆ 回到 ERD 圖", "#erd-section");
                currentY += 70;
                sb.AppendLine(GenerateTableSection(entityTypes, tableLayout.layout, currentY));
                sb.AppendLine("</g>");

                int footerY = totalHeight - 30;
                sb.AppendLine($@"<text x=""{totalWidth / 2}"" y=""{footerY}"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 11px; fill: #999;"">產生時間: {DateTime.Now:yyyy-MM-dd HH:mm} | 共 {entityTypes.Count} 個實體</text>");

                sb.AppendLine("</svg>");

                _logger.LogInformation("組合檢視 SVG 生成成功");
                return sb.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成組合檢視 SVG 失敗");
                throw;
            }
        }

        private void DrawNavigationButton(StringBuilder sb, int x, int y, string text, string target)
        {
            sb.AppendLine($@"<a href=""{target}"">");
            sb.AppendLine($@"<g class=""nav-button"" transform=""translate({x}, {y})"">");
            sb.AppendLine($@"<rect width=""180"" height=""30"" rx=""5"" class=""nav-button-bg"" />");
            sb.AppendLine($@"<text x=""90"" y=""20"" text-anchor=""middle"" class=""nav-button-text"">{System.Security.SecurityElement.Escape(text)}</text>");
            sb.AppendLine($@"</g>");
            sb.AppendLine($@"</a>");
        }

        private string GetCombinedStyles()
        {
            return @"<defs>
    <style>
        .erd-entity-box { fill: #f0f8ff; stroke: #4682b4; stroke-width: 2; }
        .erd-entity-name { fill: white; font-family: 'Microsoft JhengHei', Arial; font-size: 14px; font-weight: bold; }
        .erd-property-text { fill: #333; font-family: 'Courier New', monospace; font-size: 10px; }
        .erd-pk-property { fill: #ff6b6b; font-weight: bold; }
        .erd-fk-property { fill: #4ecdc4; }
        .erd-relationship-line { stroke: #666; stroke-width: 1.5; fill: none; marker-end: url(#arrowhead); }
        .erd-nav-button { cursor: pointer; }
        .erd-button-bg { fill: #FF9800; stroke: #F57C00; stroke-width: 1; }
        .erd-button-text { fill: white; font-size: 11px; font-weight: bold; }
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
        .table-nav-button { cursor: pointer; }
        .table-button-bg { fill: #2196F3; stroke: #1976D2; stroke-width: 1; }
        .table-button-text { fill: white; font-size: 11px; font-weight: bold; }
        .nav-button { cursor: pointer; }
        .nav-button-bg { fill: #4CAF50; stroke: #388E3C; stroke-width: 2; }
        .nav-button-text { fill: white; font-family: 'Microsoft JhengHei', Arial; font-size: 12px; font-weight: bold; }
    </style>
    <marker id=""arrowhead"" markerWidth=""10"" markerHeight=""10"" refX=""9"" refY=""3"" orient=""auto"">
        <polygon points=""0 0, 10 3, 0 6"" fill=""#666"" />
    </marker>
</defs>";
        }

        private Dictionary<string, (int x, int y)> CalculateErdLayout(List<IEntityType> entityTypes)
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

        private (Dictionary<string, (int x, int y)> layout, int maxX, int maxY) CalculateTableLayout(List<IEntityType> entityTypes)
        {
            var layout = new Dictionary<string, (int x, int y)>();
            int currentX = Padding, currentY = Padding, maxHeightInRow = 0, maxX = Padding, maxY = Padding;

            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                var properties = entityType.GetProperties().ToList();
                int tableHeight = TableHeaderHeight + (properties.Count + 1) * TableRowHeight + 10;

                if (currentX + TableWidth > 1200 && currentX > Padding)
                {
                    currentX = Padding;
                    currentY += maxHeightInRow + 50;
                    maxHeightInRow = 0;
                }

                layout[entityType.Name] = (currentX, currentY);
                maxHeightInRow = Math.Max(maxHeightInRow, tableHeight);
                maxX = Math.Max(maxX, currentX + TableWidth);
                maxY = Math.Max(maxY, currentY + tableHeight);
                currentX += TableWidth + 30;
            }
            return (layout, maxX + Padding, maxY + Padding);
        }

        private string GenerateErdSection(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout, int offsetY)
        {
            var sb = new StringBuilder();
            sb.AppendLine($@"<g transform=""translate(0, {offsetY})"">");
            sb.AppendLine(GenerateRelationships(entityTypes, layout));
            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateErdEntity(entityType, position.x, position.y));
                }
            }
            sb.AppendLine("</g>");
            return sb.ToString();
        }

        private string GenerateErdEntity(IEntityType entityType, int x, int y)
        {
            var sb = new StringBuilder();
            var allProperties = entityType.GetProperties().ToList();
            var displayedProperties = allProperties.Take(MaxPropertiesInErd).ToList();
            bool isTruncated = allProperties.Count > MaxPropertiesInErd;
            int entityHeight = EntityHeaderHeight + displayedProperties.Count * PropertyHeight + 50 + (isTruncated ? 25 : 0);
            string entityShortName = GetEntityShortName(entityType.Name);
            string headerColor = isTruncated ? "#FF9800" : "#4682b4";
            string entityNameWithIndicator = isTruncated ? $"🔽 {entityShortName}" : entityShortName;

            sb.AppendLine($@"<g id=""entity-{entityShortName}"" transform=""translate({x}, {y})"">");
            sb.AppendLine($@"<rect class=""erd-entity-box"" width=""{EntityWidth}"" height=""{entityHeight}"" rx=""5"" />");
            sb.AppendLine($@"<rect style=""fill: {headerColor};"" width=""{EntityWidth}"" height=""{EntityHeaderHeight}"" rx=""5"" />");
            sb.AppendLine($@"<rect style=""fill: {headerColor};"" width=""{EntityWidth}"" height=""{EntityHeaderHeight / 2}"" />");
            sb.AppendLine($@"<text class=""erd-entity-name"" x=""{EntityWidth / 2}"" y=""{EntityHeaderHeight / 2 + 5}"" text-anchor=""middle"">{System.Security.SecurityElement.Escape(entityNameWithIndicator)}</text>");

            int currentY = EntityHeaderHeight + 5;
            foreach (var property in displayedProperties)
            {
                string propertyClass = property.IsPrimaryKey() ? "erd-pk-property" : property.IsForeignKey() ? "erd-fk-property" : "erd-property-text";
                string icon = property.IsPrimaryKey() ? "🔑" : property.IsForeignKey() ? "🔗" : "○";
                sb.AppendLine($@"<text class=""{propertyClass}"" x=""10"" y=""{currentY + 15}"">{System.Security.SecurityElement.Escape($"{icon} {property.Name}")}</text>");
                currentY += PropertyHeight;
            }

            if (isTruncated)
            {
                int hiddenCount = allProperties.Count - MaxPropertiesInErd;
                sb.AppendLine($@"<rect x=""5"" y=""{currentY + 5}"" width=""{EntityWidth - 10}"" height=""22"" rx=""3"" style=""fill: #FFF3E0; stroke: #FF9800; stroke-width: 1;"" />");
                sb.AppendLine($@"<text x=""10"" y=""{currentY + 20}"" style=""fill: #E65100; font-size: 9px; font-weight: bold;"">🔽 已隱藏 {hiddenCount} 個欄位 (共 {allProperties.Count} 個)</text>");
                currentY += 30;
            }

            currentY += 5;
            sb.AppendLine($@"<a href=""#table-{entityShortName}"">");
            sb.AppendLine($@"<g class=""erd-nav-button"">");
            sb.AppendLine($@"<rect x=""10"" y=""{currentY}"" width=""{EntityWidth - 20}"" height=""25"" rx=""3"" class=""erd-button-bg"" />");
            sb.AppendLine($@"<text x=""{EntityWidth / 2}"" y=""{currentY + 17}"" text-anchor=""middle"" class=""erd-button-text"">📋 查看詳細表格</text>");
            sb.AppendLine($@"</g>");
            sb.AppendLine($@"</a>");
            sb.AppendLine("</g>");
            return sb.ToString();
        }

        private string GenerateRelationships(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout)
        {
            var sb = new StringBuilder();
            var processed = new HashSet<string>();
            foreach (var entityType in entityTypes)
            {
                foreach (var fk in entityType.GetForeignKeys())
                {
                    string key = $"{fk.DeclaringEntityType.Name}->{fk.PrincipalEntityType.Name}";
                    if (processed.Contains(key)) continue;
                    processed.Add(key);
                    if (layout.TryGetValue(fk.DeclaringEntityType.Name, out var from) && layout.TryGetValue(fk.PrincipalEntityType.Name, out var to))
                    {
                        int fromX = from.x + EntityWidth / 2, fromY = from.y + EntityHeaderHeight + 50;
                        int toX = to.x + EntityWidth / 2, toY = to.y + EntityHeaderHeight + 50;
                        sb.AppendLine($@"<line class=""erd-relationship-line"" x1=""{fromX}"" y1=""{fromY}"" x2=""{toX}"" y2=""{toY}"" />");
                    }
                }
            }
            return sb.ToString();
        }

        private string GenerateTableSection(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout, int offsetY)
        {
            var sb = new StringBuilder();
            sb.AppendLine($@"<g transform=""translate(0, {offsetY})"">");
            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateTableForEntity(entityType, position.x, position.y));
                }
            }
            sb.AppendLine("</g>");
            return sb.ToString();
        }

        private string GenerateTableForEntity(IEntityType entityType, int x, int y)
        {
            var sb = new StringBuilder();
            var properties = entityType.GetProperties().ToList();
            int tableHeight = TableHeaderHeight + (properties.Count + 1) * TableRowHeight + 10 + 40;
            string entityShortName = GetEntityShortName(entityType.Name);
            string entityDisplayName = GetDisplayName(entityType);
            string entityFullName = !string.IsNullOrEmpty(entityDisplayName) ? $"{entityShortName} ({entityDisplayName})" : entityShortName;

            sb.AppendLine($@"<g id=""table-{entityShortName}"" transform=""translate({x}, {y})"">");
            sb.AppendLine($@"<rect class=""table-border"" width=""{TableWidth}"" height=""{tableHeight}"" rx=""5"" />");
            sb.AppendLine($@"<rect class=""table-header"" width=""{TableWidth}"" height=""{TableHeaderHeight}"" rx=""5"" />");
            sb.AppendLine($@"<rect class=""table-header"" width=""{TableWidth}"" height=""{TableHeaderHeight / 2}"" />");
            sb.AppendLine($@"<text class=""table-header-text"" x=""{TableWidth / 2}"" y=""25"" text-anchor=""middle"">{System.Security.SecurityElement.Escape(entityFullName)}</text>");
            sb.AppendLine($@"<text class=""table-subtitle"" x=""{TableWidth / 2}"" y=""45"" text-anchor=""middle"">共 {properties.Count} 個欄位</text>");

            int currentY = TableHeaderHeight + 5;
            DrawTableHeaderRow(sb, currentY);
            currentY += TableRowHeight;

            int rowIndex = 0;
            foreach (var property in properties)
            {
                DrawTableDataRow(sb, property, currentY, rowIndex % 2 == 1);
                currentY += TableRowHeight;
                rowIndex++;
            }

            currentY += 10;
            sb.AppendLine($@"<a href=""#entity-{entityShortName}"">");
            sb.AppendLine($@"<g class=""table-nav-button"">");
            sb.AppendLine($@"<rect x=""10"" y=""{currentY}"" width=""{TableWidth - 20}"" height=""25"" rx=""3"" class=""table-button-bg"" />");
            sb.AppendLine($@"<text x=""{TableWidth / 2}"" y=""{currentY + 17}"" text-anchor=""middle"" class=""table-button-text"">📊 回到 ERD 圖</text>");
            sb.AppendLine($@"</g>");
            sb.AppendLine($@"</a>");
            sb.AppendLine("</g>");
            return sb.ToString();
        }

        private void DrawTableHeaderRow(StringBuilder sb, int y)
        {
            int x = 0;
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColFieldWidth}"" height=""{TableRowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">欄位名稱</text>");
            x += ColFieldWidth;
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColTypeWidth}"" height=""{TableRowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">類型</text>");
            x += ColTypeWidth;
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColLengthWidth}"" height=""{TableRowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">長度</text>");
            x += ColLengthWidth;
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColRequiredWidth}"" height=""{TableRowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">必要性</text>");
            x += ColRequiredWidth;
            sb.AppendLine($@"<rect class=""column-header"" x=""{x}"" y=""{y}"" width=""{ColDescWidth}"" height=""{TableRowHeight}"" />");
            sb.AppendLine($@"<text class=""column-header-text"" x=""{x + 5}"" y=""{y + 16}"">說明</text>");
        }

        private void DrawTableDataRow(StringBuilder sb, IProperty property, int y, bool isAltRow)
        {
            int x = 0;
            string rowClass = property.IsPrimaryKey() ? "pk-row" : property.IsForeignKey() ? "fk-row" : isAltRow ? "table-row-alt" : "table-row";
            sb.AppendLine($@"<rect class=""{rowClass}"" x=""0"" y=""{y}"" width=""{TableWidth}"" height=""{TableRowHeight}"" />");

            string fieldIcon = property.IsPrimaryKey() ? "🔑 " : property.IsForeignKey() ? "🔗 " : "";
            string fieldClass = property.IsPrimaryKey() ? "pk-indicator" : property.IsForeignKey() ? "fk-indicator" : "cell-text";
            sb.AppendLine($@"<text class=""{fieldClass}"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(fieldIcon + property.Name)}</text>");
            sb.AppendLine($@"<line x1=""{ColFieldWidth}"" y1=""{y}"" x2=""{ColFieldWidth}"" y2=""{y + TableRowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColFieldWidth;

            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(GetTypeName(property.ClrType))}</text>");
            sb.AppendLine($@"<line x1=""{x + ColTypeWidth}"" y1=""{y}"" x2=""{x + ColTypeWidth}"" y2=""{y + TableRowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColTypeWidth;

            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(GetMaxLength(property))}</text>");
            sb.AppendLine($@"<line x1=""{x + ColLengthWidth}"" y1=""{y}"" x2=""{x + ColLengthWidth}"" y2=""{y + TableRowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColLengthWidth;

            string required = property.IsNullable ? "可空" : "必填";
            if (property.IsPrimaryKey()) required = "PK";
            else if (property.IsForeignKey()) required = "FK";
            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{required}</text>");
            sb.AppendLine($@"<line x1=""{x + ColRequiredWidth}"" y1=""{y}"" x2=""{x + ColRequiredWidth}"" y2=""{y + TableRowHeight}"" stroke=""#BBDEFB"" stroke-width=""0.5"" />");
            x += ColRequiredWidth;

            string description = GetDisplayName(property);
            if (string.IsNullOrEmpty(description)) description = "-";
            sb.AppendLine($@"<text class=""cell-text"" x=""{x + 5}"" y=""{y + 16}"">{System.Security.SecurityElement.Escape(description)}</text>");
        }

        #endregion

        #region PDF Generation

        public byte[] GenerateCombinedViewPdf()
        {
            try
            {
                _logger.LogInformation("🚀 Starting PDF generation with Spire.PDF 10.1.17...");

                PdfDocument pdf = new PdfDocument();
                pdf.DocumentInformation.Title = $"資料庫完整文件 - {typeof(TDbContext).Name}";

                string fontPath = GetChineseFontPath();
                PdfTrueTypeFont chineseTitleFont = null;
                PdfTrueTypeFont chineseHeaderFont = null;
                PdfTrueTypeFont chineseBodyFont = null;
                PdfTrueTypeFont chineseSmallFont = null;
                PdfTrueTypeFont englishBodyFont, englishSmallFont;

                bool fontLoadedSuccessfully = false;

                if (!string.IsNullOrEmpty(fontPath))
                {
                    try
                    {
                        _logger.LogInformation($"📝 Using font file: {fontPath}");
                        chineseTitleFont = new PdfTrueTypeFont(fontPath, 24f);
                        chineseHeaderFont = new PdfTrueTypeFont(fontPath, 14f);
                        chineseBodyFont = new PdfTrueTypeFont(fontPath, 10f);
                        chineseSmallFont = new PdfTrueTypeFont(fontPath, 8f);
                        fontLoadedSuccessfully = true;
                        _logger.LogInformation("✅ Font loaded successfully from file");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"❌ Failed to load font from {fontPath}, falling back to system font");
                        fontLoadedSuccessfully = false;
                    }
                }

                if (!fontLoadedSuccessfully)
                {
                    _logger.LogWarning("⚠️ Using system fonts");

                    try
                    {
                        Font systemFont = null;
                        string[] fontNames = { "Microsoft JhengHei", "Microsoft YaHei", "SimSun", "MingLiU", "Arial Unicode MS" };

                        foreach (var fontName in fontNames)
                        {
                            try
                            {
                                systemFont = new Font(fontName, 10, FontStyle.Regular);
                                _logger.LogInformation($"✅ Using system font: {fontName}");
                                break;
                            }
                            catch
                            {
                                continue;
                            }
                        }

                        if (systemFont == null)
                        {
                            _logger.LogWarning("⚠️ No Chinese fonts found, using Arial");
                            systemFont = new Font("Arial", 10, FontStyle.Regular);
                        }

                        var baseTitleFont = new Font(systemFont.FontFamily, 24f, FontStyle.Bold);
                        var baseHeaderFont = new Font(systemFont.FontFamily, 14f, FontStyle.Bold);
                        var baseBodyFont = new Font(systemFont.FontFamily, 10f, FontStyle.Regular);
                        var baseSmallFont = new Font(systemFont.FontFamily, 8f, FontStyle.Regular);

                        chineseTitleFont = new PdfTrueTypeFont(baseTitleFont);
                        chineseHeaderFont = new PdfTrueTypeFont(baseHeaderFont);
                        chineseBodyFont = new PdfTrueTypeFont(baseBodyFont);
                        chineseSmallFont = new PdfTrueTypeFont(baseSmallFont);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ Failed to create system fonts");
                        throw new Exception("Cannot create PDF fonts. Please ensure Chinese fonts are installed.", ex);
                    }
                }

                englishBodyFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));
                englishSmallFont = new PdfTrueTypeFont(new Font("Arial", 7, FontStyle.Regular));

                var model = GetDesignTimeModel();
                var entities = model.GetEntityTypes().ToList();

                _logger.LogInformation($"📊 Generating PDF for {entities.Count} entities...");

                DrawCoverPageSimple(pdf, chineseTitleFont, chineseHeaderFont, chineseBodyFont, entities.Count);
                DrawTableOfContentsPage(pdf, entities, chineseTitleFont, chineseHeaderFont, chineseBodyFont);
                DrawErdSectionPdfSimple(pdf, entities, chineseTitleFont, chineseHeaderFont, chineseBodyFont, chineseSmallFont, englishBodyFont, englishSmallFont);

                // ✅ FIX: Use englishBodyFont (not englishFont)
                DrawTableSectionPdfSimple(pdf, entities, chineseTitleFont, chineseHeaderFont, chineseBodyFont, chineseSmallFont, englishBodyFont);

                AddPdfFooters(pdf, typeof(TDbContext).Name, chineseSmallFont, englishSmallFont);

                using var ms = new MemoryStream();
                pdf.SaveToStream(ms);
                var pdfBytes = ms.ToArray();

                _logger.LogInformation($"✅ PDF generated successfully: {pdfBytes.Length:N0} bytes ({pdfBytes.Length / 1024.0:F2} KB)");

                return pdfBytes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ PDF generation failed");
                throw;
            }
        }

        //private void ApplySpirelLicense()
        //{
        //    try
        //    {
        //        string licenseFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Spire.License.elic");

        //        if (File.Exists(licenseFile))
        //        {
        //            _logger.LogInformation($"✅ Loading license from: {licenseFile}");
        //            Spire.License.LicenseProvider.SetLicenseFile(licenseFile);
        //            _logger.LogInformation("✅ Spire.PDF license applied successfully");
        //        }
        //        else
        //        {
        //            _logger.LogWarning($"⚠️ License file not found at: {licenseFile}");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "❌ Failed to apply Spire.PDF license");
        //    }
        //}




        /// <summary>
        /// 按行分組實體（增強版）
        /// </summary>
        private List<List<(IEntityType entity, (int x, int y) position)>> GroupEntitiesByRowEnhanced(
            List<IEntityType> entities, Dictionary<string, (int x, int y)> layout)
        {
            var entityRows = new List<List<(IEntityType entity, (int x, int y) position)>>();
            var currentRow = new List<(IEntityType entity, (int x, int y) position)>();
            int lastY = -1;

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entity.Name, out var position))
                {
                    if (lastY != -1 && position.y != lastY)
                    {
                        if (currentRow.Count > 0)
                        {
                            entityRows.Add(new List<(IEntityType, (int x, int y))>(currentRow));
                        }
                        currentRow.Clear();
                    }
                    currentRow.Add((entity, position));
                    lastY = position.y;
                }
            }

            if (currentRow.Count > 0)
            {
                entityRows.Add(currentRow);
            }

            return entityRows;
        }

        /// <summary>
        /// 計算行高度（增強版）
        /// </summary>
        private float CalculateRowHeightEnhanced(List<(IEntityType entity, (int x, int y) position)> row)
        {
            float maxHeight = 0;

            foreach (var (entity, position) in row)
            {
                var properties = entity.GetProperties().Take(MaxPropertiesInErd).ToList();
                bool isTruncated = entity.GetProperties().Count() > MaxPropertiesInErd;

                // ✅ 精確計算實體框高度
                float entityHeight = 40 +                          // 標題欄
                                    (properties.Count * 20) +      // 屬性列表
                                    (isTruncated ? 28 : 5) +      // 截斷標記
                                    25 +                           // 導航提示
                                    10;                            // 底部邊距

                maxHeight = Math.Max(maxHeight, entityHeight);
            }

            return maxHeight;
        }

        /// <summary>
        /// 繪製增強版圖例
        /// </summary>
        private void DrawErdLegendPdfEnhanced(PdfPageBase page, float x, float y, PdfTrueTypeFont bodyFont, PdfTrueTypeFont smallFont)
        {
            float legendWidth = 800;
            float legendHeight = 85;

            // ✅ 漸層背景效果（使用兩色模擬）
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(250, 250, 250)),
                new RectangleF(x, y, legendWidth, legendHeight));

            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 2),
                new RectangleF(x, y, legendWidth, legendHeight));

            float currentX = x + 15;
            float currentY = y + 15;

            // 標題
            page.Canvas.DrawString("圖例說明 (Legend)", bodyFont, new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                new PointF(currentX, currentY));
            currentY += 25;

            // 第一行：PK 和 FK
            page.Canvas.DrawString("PK", smallFont, new PdfSolidBrush(new PdfRGBColor(255, 107, 107)),
                new PointF(currentX, currentY));
            page.Canvas.DrawString(" = 主鍵 (Primary Key)", smallFont, PdfBrushes.Black,
                new PointF(currentX + 25, currentY));
            currentX += 180;

            page.Canvas.DrawString("FK", smallFont, new PdfSolidBrush(new PdfRGBColor(78, 205, 196)),
                new PointF(currentX, currentY));
            page.Canvas.DrawString(" = 外鍵 (Foreign Key)", smallFont, PdfBrushes.Black,
                new PointF(currentX + 25, currentY));
            currentX += 180;

            // ✅ 截斷標記
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(255, 152, 0)),
                new RectangleF(currentX, currentY - 2, 25, 15));
            page.Canvas.DrawString("🔽", smallFont, PdfBrushes.White,
                new PointF(currentX + 5, currentY));
            page.Canvas.DrawString(" = 有欄位被截斷", smallFont, PdfBrushes.Black,
                new PointF(currentX + 30, currentY));

            // 第二行：關係線和基數
            currentX = x + 15;
            currentY += 22;

            // 關係線範例
            float lineStartX = currentX;
            float lineY = currentY + 5;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(102, 102, 102), 1.5f),
                new PointF(lineStartX, lineY), new PointF(lineStartX + 40, lineY));

            // 箭頭
            PointF[] arrow = {
                new PointF(lineStartX + 40, lineY),
                new PointF(lineStartX + 34, lineY - 3),
                new PointF(lineStartX + 34, lineY + 3)
            };
            page.Canvas.DrawPolygon(new PdfSolidBrush(new PdfRGBColor(102, 102, 102)), arrow);

            page.Canvas.DrawString(" = 關聯關係", smallFont, PdfBrushes.Black,
                new PointF(lineStartX + 45, currentY));

            currentX += 180;

            // ✅ N:1 範例
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(0, 121, 107)),
                new RectangleF(currentX, currentY - 2, 35, 15));
            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(0, 96, 85), 1f),
                new RectangleF(currentX, currentY - 2, 35, 15));
            page.Canvas.DrawString("N:1", smallFont, PdfBrushes.White,
                new PointF(currentX + 6, currentY));
            page.Canvas.DrawString(" = 多對一", smallFont, PdfBrushes.Black,
                new PointF(currentX + 40, currentY));

            currentX += 130;

            // ✅ 1:1 範例
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(156, 39, 176)),
                new RectangleF(currentX, currentY - 2, 30, 15));
            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(123, 31, 162), 1f),
                new RectangleF(currentX, currentY - 2, 30, 15));
            page.Canvas.DrawString("1:1", smallFont, PdfBrushes.White,
                new PointF(currentX + 6, currentY));
            page.Canvas.DrawString(" = 一對一", smallFont, PdfBrushes.Black,
                new PointF(currentX + 35, currentY));
        }

        /// <summary>
        /// 繪製增強版關係線（帶彩色基數標記）
        /// </summary>
        private void DrawRelationshipLinesForRowPdfEnhanced(PdfPageBase page, 
            List<(IEntityType entity, (int x, int y) position)> row, float offsetY)
        {
            var processedRelationships = new HashSet<string>();
            var linePen = new PdfPen(new PdfRGBColor(102, 102, 102), 1.8f);
            var arrowBrush = new PdfSolidBrush(new PdfRGBColor(102, 102, 102));
            
            var labelFont = new PdfTrueTypeFont(new Font("Arial", 8, FontStyle.Bold));
            var labelTextBrush = PdfBrushes.White;
            
            // ✅ 建立當前行實體的查找表
            var rowEntities = new Dictionary<string, (IEntityType entity, (int x, int y) position)>();
            foreach (var item in row)
            {
                rowEntities[item.entity.Name] = item;
            }

            foreach (var (entity, fromPos) in row)
            {
                var foreignKeys = entity.GetForeignKeys();
                
                foreach (var fk in foreignKeys)
                {
                    string relationshipKey = $"{fk.DeclaringEntityType.Name}->{fk.PrincipalEntityType.Name}";
                    
                    if (processedRelationships.Contains(relationshipKey))
                        continue;

                    // ✅ 只繪製當前行內的關係
                    if (rowEntities.ContainsKey(fk.PrincipalEntityType.Name))
                    {
                        processedRelationships.Add(relationshipKey);
                        
                        var toPos = rowEntities[fk.PrincipalEntityType.Name].position;
                        
                        // ✅ 使用與實體框相同的寬度和高度
                        float entityWidth = 240; // 與 DrawErdEntityPdfEnhanced 中的一致
                        float headerHeight = 40;
                        
                        // ✅ 計算線條起點和終點（從實體框中心連接）
                        float fromX = fromPos.x + 40 + entityWidth / 2;
                        float fromY = offsetY + headerHeight / 2;
                        float toX = toPos.x + 40 + entityWidth / 2;
                        float toY = offsetY + headerHeight / 2;

                        // ✅ 繪製連接線
                        page.Canvas.DrawLine(linePen, new PointF(fromX, fromY), new PointF(toX, toY));

                        // ✅ 繪製箭頭
                        DrawArrowPdf(page, fromX, fromY, toX, toY, arrowBrush);

                        // ✅ 計算標籤位置
                        float labelX = (fromX + toX) / 2;
                        float labelY = (fromY + toY) / 2 - 12;
                        
                        // 如果線條是垂直的，調整標籤位置
                        if (Math.Abs(fromX - toX) < 10)
                        {
                            labelX += 25;
                        }
                        
                        // 判斷關係類型並選擇顏色
                        string cardinality = fk.IsUnique ? "1:1" : "N:1";
                        PdfBrush bgBrush = fk.IsUnique 
                            ? new PdfSolidBrush(new PdfRGBColor(156, 39, 176)) // 紫色 for 1:1
                            : new PdfSolidBrush(new PdfRGBColor(0, 121, 107));  // 綠色 for N:1
                        
                        PdfPen borderPen = fk.IsUnique
                            ? new PdfPen(new PdfRGBColor(123, 31, 162), 1f)
                            : new PdfPen(new PdfRGBColor(0, 96, 85), 1f);
                        
                        var labelSize = labelFont.MeasureString(cardinality);
                        float padding = 5;
                        float labelWidth = labelSize.Width + padding * 2;
                        float labelHeight = labelSize.Height + padding;
                        
                        // ✅ 繪製彩色背景框
                        page.Canvas.DrawRectangle(bgBrush,
                            new RectangleF(labelX - labelWidth / 2, labelY - padding / 2,
                                           labelWidth, labelHeight));
                        
                        // ✅ 繪製邊框
                        page.Canvas.DrawRectangle(borderPen,
                            new RectangleF(labelX - labelWidth / 2, labelY - padding / 2,
                                           labelWidth, labelHeight));
                        
                        // ✅ 繪製白色文字
                        page.Canvas.DrawString(cardinality, labelFont, labelTextBrush,
                            new PointF(labelX - labelSize.Width / 2, labelY));
                    }
                }
            }
        }

        private void DrawErdEntityPdfEnhanced(PdfPageBase page, IEntityType entity, float x, float y,
            PdfTrueTypeFont headerFont, PdfTrueTypeFont bodyFont, PdfTrueTypeFont smallFont, PdfTrueTypeFont chineseSmallFont)
        {
            var allProperties = entity.GetProperties().ToList();
            var displayedProperties = allProperties.Take(MaxPropertiesInErd).ToList();
            bool isTruncated = allProperties.Count > MaxPropertiesInErd;

            float entityWidth = 240; // ✅ 增加寬度
            float headerHeight = 40;  // ✅ 增加標題高度
            float propertyHeight = 20; // ✅ 增加屬性高度
            float navHintHeight = 25;
            float entityHeight = headerHeight + (displayedProperties.Count * propertyHeight) +
                                 (isTruncated ? 28 : 5) + navHintHeight + 10;
            string entityName = GetEntityShortName(entity.Name);
            string entityDisplayName = GetDisplayName(entity);

            // ✅ 繪製陰影效果
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(200, 200, 200)),
                new RectangleF(x + 3, y + 3, entityWidth, entityHeight));

            // 背景
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(245, 250, 255)),
                new RectangleF(x, y, entityWidth, entityHeight));

            // 標題欄（截斷時用橙色）
            var headerColor = isTruncated
                ? new PdfSolidBrush(new PdfRGBColor(255, 152, 0))
                : new PdfSolidBrush(new PdfRGBColor(33, 150, 243)); // ✅ 使用藍色而非深藧

            page.Canvas.DrawRectangle(headerColor, new RectangleF(x, y, entityWidth, headerHeight));

            // 實體名稱
            string displayName = isTruncated ? $"🔽 {entityName}" : entityName;

            if (!string.IsNullOrEmpty(entityDisplayName))
            {
                // ✅ 兩行顯示：英文名稱 + 中文名稱
                var nameSize = bodyFont.MeasureString(displayName);
                page.Canvas.DrawString(displayName, bodyFont, PdfBrushes.White,
                    new PointF(x + (entityWidth - nameSize.Width) / 2, y + 8));

                var displaySize = chineseSmallFont.MeasureString($"({entityDisplayName})");
                page.Canvas.DrawString($"({entityDisplayName})", chineseSmallFont, PdfBrushes.White,
                    new PointF(x + (entityWidth - displaySize.Width) / 2, y + 24));
            }
            else
            {
                var nameSize = headerFont.MeasureString(displayName);
                page.Canvas.DrawString(displayName, headerFont, PdfBrushes.White,
                    new PointF(x + (entityWidth - nameSize.Width) / 2, y + 12));
            }

            float currentY = y + headerHeight + 8; // ✅ 增加頂部間距

            // 繪製屬性
            foreach (var property in displayedProperties)
            {
                string icon = property.IsPrimaryKey() ? "🔑" : property.IsForeignKey() ? "🔗" : "○";
                PdfBrush textBrush = property.IsPrimaryKey()
                    ? new PdfSolidBrush(new PdfRGBColor(255, 107, 107))
                    : property.IsForeignKey()
                    ? new PdfSolidBrush(new PdfRGBColor(78, 205, 196))
                    : PdfBrushes.Black;

                page.Canvas.DrawString($"{icon} {property.Name}", smallFont, textBrush,
                    new PointF(x + 10, currentY));

                currentY += propertyHeight;
            }

            // 截斷標記
            if (isTruncated)
            {
                int hiddenCount = allProperties.Count - MaxPropertiesInErd;
                currentY += 3;

                page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(255, 243, 224)),
                    new RectangleF(x + 8, currentY, entityWidth - 16, 22));

                page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(255, 152, 0), 1.5f),
                    new RectangleF(x + 8, currentY, entityWidth - 16, 22));

                string truncText = $"🔽 已隱藏 {hiddenCount} 個欄位 (共 {allProperties.Count} 個)";
                var truncSize = chineseSmallFont.MeasureString(truncText);
                page.Canvas.DrawString(truncText, chineseSmallFont,
                    new PdfSolidBrush(new PdfRGBColor(230, 81, 0)),
                    new PointF(x + (entityWidth - truncSize.Width) / 2, currentY + 6));

                currentY += 25;
            }

            // 導航提示區域
            currentY += 3;
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(227, 242, 253)),
                new RectangleF(x + 8, currentY, entityWidth - 16, navHintHeight));

            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 1),
                new RectangleF(x + 8, currentY, entityWidth - 16, navHintHeight));

            string navHint = "📋 詳見第二部分表格檢視";
            var navSize = chineseSmallFont.MeasureString(navHint);
            page.Canvas.DrawString(navHint, chineseSmallFont,
                new PdfSolidBrush(new PdfRGBColor(21, 101, 192)),
                new PointF(x + (entityWidth - navSize.Width) / 2, currentY + 8));

            // ✅ 外框（更粗更明顯）
            var borderColor = isTruncated
                ? new PdfPen(new PdfRGBColor(255, 152, 0), 2.5f)
                : new PdfPen(new PdfRGBColor(33, 150, 243), 2.5f);

            page.Canvas.DrawRectangle(borderColor, new RectangleF(x, y, entityWidth, entityHeight));
        }

        private void DrawArrowPdf(PdfPageBase page, float fromX, float fromY, float toX, float toY, PdfBrush brush)
        {
            double angle = Math.Atan2(toY - fromY, toX - fromX);
            int arrowSize = 8;

            PointF arrowTip = new PointF(toX, toY);
            PointF arrowPoint1 = new PointF(
                (float)(toX - arrowSize * Math.Cos(angle - Math.PI / 6)),
                (float)(toY - arrowSize * Math.Sin(angle - Math.PI / 6))
            );
            PointF arrowPoint2 = new PointF(
                (float)(toX - arrowSize * Math.Cos(angle + Math.PI / 6)),
                (float)(toY - arrowSize * Math.Sin(angle + Math.PI / 6))
            );

            PointF[] arrowPoints = { arrowTip, arrowPoint1, arrowPoint2 };
            page.Canvas.DrawPolygon(brush, arrowPoints);
        }

        #endregion

        #region PDF Generation



        //private void ApplySpirelLicense()
        //{
        //    try
        //    {
        //        string licenseFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Spire.License.elic");

        //        if (File.Exists(licenseFile))
        //        {
        //            _logger.LogInformation($"✅ Loading license from: {licenseFile}");
        //            Spire.License.LicenseProvider.SetLicenseFile(licenseFile);
        //            _logger.LogInformation("✅ Spire.PDF license applied successfully");
        //        }
        //        else
        //        {
        //            _logger.LogWarning($"⚠️ License file not found at: {licenseFile}");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "❌ Failed to apply Spire.PDF license");
        //    }
        //}

        private string GetChineseFontPath()
        {
            try
            {
                var fontFolder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                _logger.LogInformation($"🔍 Searching fonts in: {fontFolder}");

                // ✅ Try .ttf files FIRST (Spire.PDF 10.1.17 handles these better)
                string[] fontFiles = {
                    "kaiu.ttf",      // 標楷體 (preferred for Chinese)
                    "mingliu.ttf",   // 細明體
                    "msjh.ttf",      // 微軟正黑體 (single face, not collection)
                    "msyh.ttf",      // 微軟雅黑體 (single face)
                    "simsun.ttf",    // 宋體 (single face)
                    // ⚠️ Avoid .ttc files with Spire.PDF 10.1.17
                    // "msjh.ttc",
                    // "msyh.ttc",
                    // "simsun.ttc"
                };

                foreach (var fontFile in fontFiles)
                {
                    var fullPath = Path.Combine(fontFolder, fontFile);
                    _logger.LogInformation($"🔍 Checking: {fullPath}");

                    if (File.Exists(fullPath))
                    {
                        try
                        {
                            // ✅ Test if font can be loaded
                            using (var testFont = new PdfTrueTypeFont(fullPath, 10f))
                            {
                                _logger.LogInformation($"✅ Successfully loaded font: {fontFile}");
                                return fullPath;
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning($"⚠️ Font exists but failed to load {fontFile}: {ex.Message}");
                            continue;
                        }
                    }
                }

                _logger.LogWarning("⚠️ No suitable Chinese .ttf font found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error searching for Chinese fonts");
            }

            return string.Empty;
        }

        private void DrawCoverPageSimple(PdfDocument pdf, PdfTrueTypeFont titleFont, PdfTrueTypeFont headerFont, PdfTrueTypeFont bodyFont, int entityCount)
        {
            var page = pdf.Pages.Add(new SizeF(595, 842), new PdfMargins(50));
            float y = 200;

            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(227, 242, 253)), new RectangleF(50, 100, 445, 300));
            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 3), new RectangleF(50, 100, 445, 300));

            var titleSize = titleFont.MeasureString("資料庫完整文件");
            page.Canvas.DrawString("資料庫完整文件", titleFont, new PdfSolidBrush(new PdfRGBColor(33, 150, 243)), new PointF((495 - titleSize.Width) / 2, y));
            y += 70;

            var dbName = typeof(TDbContext).Name;
            var dbSize = headerFont.MeasureString(dbName);
            page.Canvas.DrawString(dbName, headerFont, PdfBrushes.Black, new PointF((495 - dbSize.Width) / 2, y));
            y += 150;

            page.Canvas.DrawString($"📊 實體數量：{entityCount} 個", bodyFont, PdfBrushes.DarkGray, new PointF(100, y));
            y += 25;
            page.Canvas.DrawString($"📅 產生日期：{DateTime.Now:yyyy年MM月dd日}", bodyFont, PdfBrushes.DarkGray, new PointF(100, y));
        }

        private void DrawTableOfContentsPage(PdfDocument pdf, List<IEntityType> entities, PdfTrueTypeFont titleFont, PdfTrueTypeFont headerFont, PdfTrueTypeFont bodyFont)
        {
            var page = pdf.Pages.Add(new SizeF(595, 842), new PdfMargins(50));
            float y = 50;

            var titleSize = headerFont.MeasureString("目錄");
            page.Canvas.DrawString("目錄", headerFont, new PdfSolidBrush(new PdfRGBColor(33, 150, 243)), new PointF((495 - titleSize.Width) / 2, y));
            y += 50;

            page.Canvas.DrawString("📊 實體關聯圖 (ERD)", bodyFont, PdfBrushes.Black, new PointF(70, y));
            y += 25;
            page.Canvas.DrawString("📋 詳細表格檢視", bodyFont, PdfBrushes.Black, new PointF(70, y));
            y += 40;

            page.Canvas.DrawString("實體列表：", bodyFont, PdfBrushes.DarkGray, new PointF(70, y));
            y += 20;

            foreach (var entity in entities.Take(30))
            {
                page.Canvas.DrawString($"• {GetEntityShortName(entity.Name)}", bodyFont, PdfBrushes.Black, new PointF(90, y));
                y += 18;
            }
        }

        /// <summary>
        /// 繪製 ERD 部分（增強版 - 參考 ErdGeneratorServiceSingleEnhanced）
        /// </summary>
        private void DrawErdSectionPdfSimple(PdfDocument pdf, List<IEntityType> entities,
            PdfTrueTypeFont titleFont, PdfTrueTypeFont headerFont, PdfTrueTypeFont bodyFont,
            PdfTrueTypeFont smallFont, PdfTrueTypeFont englishBodyFont, PdfTrueTypeFont englishSmallFont)
        {
            float pageWidth = 842; // A4 橫向
            float pageHeight = 595;
            SizeF pageSize = new SizeF(pageWidth, pageHeight);
            float bottomMargin = 70;

            PdfPageBase page = pdf.Pages.Add(pageSize, new PdfMargins(20));
            float currentY = 20;

            // 章節標題
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                new RectangleF(20, currentY, page.Canvas.ClientSize.Width - 40, 45));

            page.Canvas.DrawString("第一部分：實體關聯圖 (ERD)", titleFont, PdfBrushes.White,
                new PointF(40, currentY + 12));

            // ✅ 添加統計資訊
            string stats = $"共 {entities.Count} 個實體";
            var statsSize = smallFont.MeasureString(stats);
            page.Canvas.DrawString(stats, smallFont, PdfBrushes.White,
                new PointF(page.Canvas.ClientSize.Width - statsSize.Width - 40, currentY + 17));

            currentY += 65;

            // ✅ 添加圖例
            DrawErdLegendPdfEnhanced(page, 20, currentY, bodyFont, smallFont);
            currentY += 90;

            // ✅ 計算改進的佈局
            var erdLayout = CalculateImprovedErdLayoutForPdf(entities);

            // ✅ 按行分組實體
            var entityRows = GroupEntitiesByRowEnhanced(entities, erdLayout);

            // ✅ 繪製每一行
            foreach (var row in entityRows)
            {
                float maxRowHeight = CalculateRowHeightEnhanced(row);

                // 檢查是否需要新頁
                if (currentY + maxRowHeight + 100 > page.Canvas.ClientSize.Height - bottomMargin)
                {
                    page = pdf.Pages.Add(pageSize, new PdfMargins(20));
                    currentY = 20;

                    // 新頁重複標題
                    page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                        new RectangleF(20, currentY, page.Canvas.ClientSize.Width - 40, 35));
                    page.Canvas.DrawString("實體關聯圖 (ERD) - 續", headerFont, PdfBrushes.White,
                        new PointF(40, currentY + 10));
                    currentY += 50;

                    DrawErdLegendPdfEnhanced(page, 20, currentY, bodyFont, smallFont);
                    currentY += 90;
                }

                // ✅ 先繪製關係線（背景層）
                DrawRelationshipLinesForRowPdfEnhanced(page, row, currentY);

                // ✅ 再繪製實體框（前景層）
                foreach (var (entity, position) in row)
                {
                    DrawErdEntityPdfEnhanced(page, entity, position.x + 40, currentY,
                        headerFont, englishBodyFont, smallFont, smallFont);
                }

                currentY += maxRowHeight + 50; // ✅ 增加行間距
            }
        }

        /// <summary>
        /// 計算改進的 ERD 佈局（參考 ErdGeneratorServiceSingleEnhanced）
        /// </summary>
        private Dictionary<string, (int x, int y)> CalculateImprovedErdLayoutForPdf(List<IEntityType> entityTypes)
        {
            var layout = new Dictionary<string, (int x, int y)>();
            int columns = 3; // 每行 3 個實體
            int currentColumn = 0;
            int currentRow = 0;
            int columnSpacing = 270; // ✅ 增加列間距

            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                int x = currentColumn * columnSpacing;
                int y = currentRow;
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


        private void DrawTableSectionPdfSimple(PdfDocument pdf, List<IEntityType> entities,
            PdfTrueTypeFont titleFont, PdfTrueTypeFont headerFont, PdfTrueTypeFont bodyFont,
            PdfTrueTypeFont smallFont, PdfTrueTypeFont englishBodyFont)
        {
            float pageWidth = 842;
            float pageHeight = 595;
            SizeF pageSize = new SizeF(pageWidth, pageHeight);
            float bottomMargin = 70;

            PdfPageBase page = pdf.Pages.Add(pageSize, new PdfMargins(20));
            float currentY = 20;

            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(255, 152, 0)),
                new RectangleF(20, currentY, page.Canvas.ClientSize.Width - 40, 45));

            page.Canvas.DrawString("第二部分：詳細表格檢視", titleFont, PdfBrushes.White,
                new PointF(40, currentY + 12));

            currentY += 65;

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                var properties = entity.GetProperties().ToList();
                float tableHeight = 35 + 22 + (properties.Count * 22) + 2;

                if (currentY + tableHeight > page.Canvas.ClientSize.Height - bottomMargin)
                {
                    page = pdf.Pages.Add(pageSize, new PdfMargins(20));
                    currentY = 20;
                }

                if (tableHeight > page.Canvas.ClientSize.Height - bottomMargin - 50)
                {
                    currentY = DrawEntityTableWithPagingPdf(pdf, ref page, entity, 20, currentY,
                        headerFont, bodyFont, smallFont, englishBodyFont, pageSize, bottomMargin);
                }
                else
                {
                    float actualHeight = DrawEntityTablePdf(page, entity, 20, currentY,
                        headerFont, bodyFont, smallFont, englishBodyFont);
                    currentY += actualHeight + 30;
                }
            }
        }

        private float DrawEntityTablePdf(PdfPageBase page, IEntityType entity, float x, float y,
            PdfTrueTypeFont headerFont, PdfTrueTypeFont bodyFont, PdfTrueTypeFont smallFont, PdfTrueTypeFont englishBodyFont)
        {
            var properties = entity.GetProperties().ToList();
            float tableWidth = 760;
            float rowHeight = 22;
            float currentY = y;

            float colFieldWidth = 180;
            float colTypeWidth = 100;
            float colLengthWidth = 70;
            float colRequiredWidth = 80;

            string entityName = GetEntityShortName(entity.Name);
            string entityDisplayName = GetDisplayName(entity);
            string entityFullName = !string.IsNullOrEmpty(entityDisplayName)
                ? $"{entityName} ({entityDisplayName})"
                : entityName;

            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                new RectangleF(x, currentY, tableWidth, 35));

            page.Canvas.DrawString(entityFullName, headerFont, PdfBrushes.White,
                new PointF(x + 10, currentY + 10));

            currentY += 35;

            DrawTableColumnHeadersPdf(page, x, currentY, tableWidth, rowHeight, bodyFont,
                colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);

            currentY += rowHeight;

            int rowIndex = 0;
            foreach (var property in properties)
            {
                DrawPropertyRowPdf(page, property, x, currentY, tableWidth, rowHeight, rowIndex,
                    colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth,
                    smallFont, englishBodyFont);

                currentY += rowHeight;
                rowIndex++;
            }

            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(x, currentY), new PointF(x + tableWidth, currentY));

            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 2),
                new RectangleF(x, y, tableWidth, currentY - y));

            return currentY - y;
        }

        private float DrawEntityTableWithPagingPdf(PdfDocument pdf, ref PdfPageBase page, IEntityType entity,
            float x, float startY, PdfTrueTypeFont headerFont, PdfTrueTypeFont bodyFont,
            PdfTrueTypeFont smallFont, PdfTrueTypeFont englishBodyFont, SizeF pageSize, float bottomMargin)
        {
            var properties = entity.GetProperties().ToList();
            float tableWidth = 760;
            float rowHeight = 22;
            float currentY = startY;

            float colFieldWidth = 180;
            float colTypeWidth = 100;
            float colLengthWidth = 70;
            float colRequiredWidth = 80;

            string entityName = GetEntityShortName(entity.Name);
            string entityDisplayName = GetDisplayName(entity);
            string entityFullName = !string.IsNullOrEmpty(entityDisplayName)
                ? $"{entityName} ({entityDisplayName})"
                : entityName;

            float tableStartY = currentY;

            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                new RectangleF(x, currentY, tableWidth, 35));

            page.Canvas.DrawString(entityFullName, headerFont, PdfBrushes.White,
                new PointF(x + 10, currentY + 10));

            currentY += 35;

            DrawTableColumnHeadersPdf(page, x, currentY, tableWidth, rowHeight, bodyFont,
                colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);

            currentY += rowHeight;

            int rowIndex = 0;

            foreach (var property in properties)
            {
                if (currentY + rowHeight > page.Canvas.ClientSize.Height - bottomMargin)
                {
                    page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 2),
                        new RectangleF(x, tableStartY, tableWidth, currentY - tableStartY));

                    page = pdf.Pages.Add(pageSize, new PdfMargins(20));
                    currentY = 20;
                    tableStartY = currentY;

                    page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(33, 150, 243)),
                        new RectangleF(x, currentY, tableWidth, 35));

                    page.Canvas.DrawString($"{entityFullName} (續)", headerFont, PdfBrushes.White,
                        new PointF(x + 10, currentY + 10));

                    currentY += 35;

                    DrawTableColumnHeadersPdf(page, x, currentY, tableWidth, rowHeight, bodyFont,
                        colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);

                    currentY += rowHeight;
                }

                DrawPropertyRowPdf(page, property, x, currentY, tableWidth, rowHeight, rowIndex,
                    colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth,
                    smallFont, englishBodyFont);

                currentY += rowHeight;
                rowIndex++;
            }

            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(33, 150, 243), 2),
                new RectangleF(x, tableStartY, tableWidth, currentY - tableStartY));

            return currentY;
        }

        private void DrawTableColumnHeadersPdf(PdfPageBase page, float x, float y, float tableWidth, float rowHeight,
            PdfTrueTypeFont bodyFont, float colFieldWidth, float colTypeWidth, float colLengthWidth, float colRequiredWidth)
        {
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(227, 242, 253)),
                new RectangleF(x, y, tableWidth, rowHeight));

            var headerBrush = new PdfSolidBrush(new PdfRGBColor(21, 101, 192));

            float colX = x + 8;
            page.Canvas.DrawString("欄位名稱", bodyFont, headerBrush, new PointF(colX, y + 6));

            colX += colFieldWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            page.Canvas.DrawString("類型", bodyFont, headerBrush, new PointF(colX, y + 6));

            colX += colTypeWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            page.Canvas.DrawString("長度", bodyFont, headerBrush, new PointF(colX, y + 6));

            colX += colLengthWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            page.Canvas.DrawString("必要性", bodyFont, headerBrush, new PointF(colX, y + 6));

            colX += colRequiredWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(187, 222, 251), 1),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            page.Canvas.DrawString("說明", bodyFont, headerBrush, new PointF(colX, y + 6));
        }

        private void DrawPropertyRowPdf(PdfPageBase page, IProperty property, float x, float y, float tableWidth,
            float rowHeight, int rowIndex, float colFieldWidth, float colTypeWidth, float colLengthWidth,
            float colRequiredWidth, PdfTrueTypeFont smallFont, PdfTrueTypeFont englishBodyFont)
        {
            PdfBrush bgBrush;
            if (property.IsPrimaryKey())
                bgBrush = new PdfSolidBrush(new PdfRGBColor(255, 235, 238));
            else if (property.IsForeignKey())
                bgBrush = new PdfSolidBrush(new PdfRGBColor(224, 242, 241));
            else
                bgBrush = rowIndex % 2 == 0 ? PdfBrushes.White : new PdfSolidBrush(new PdfRGBColor(250, 250, 250));

            page.Canvas.DrawRectangle(bgBrush, new RectangleF(x, y, tableWidth, rowHeight));

            float colX = x + 8;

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

            page.Canvas.DrawString(fieldIcon + property.Name, englishBodyFont, textBrush, new PointF(colX, y + 6));

            colX += colFieldWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            page.Canvas.DrawString(GetTypeName(property.ClrType), englishBodyFont, PdfBrushes.Black, new PointF(colX, y + 6));

            colX += colTypeWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            page.Canvas.DrawString(GetMaxLength(property), englishBodyFont, PdfBrushes.Black, new PointF(colX, y + 6));

            colX += colLengthWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            string required = property.IsNullable ? "可空" : "必填";
            if (property.IsPrimaryKey()) required = "主鍵";
            else if (property.IsForeignKey()) required = "外鍵";

            page.Canvas.DrawString(required, smallFont, PdfBrushes.Black, new PointF(colX, y + 6));

            colX += colRequiredWidth;
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(colX, y), new PointF(colX, y + rowHeight));

            colX += 8;
            string description = GetDisplayName(property);
            if (string.IsNullOrEmpty(description)) description = "-";

            page.Canvas.DrawString(description, smallFont, PdfBrushes.Black, new PointF(colX, y + 6));

            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(224, 224, 224), 0.5f),
                new PointF(x, y), new PointF(x + tableWidth, y));
        }

        private void AddPdfFooters(PdfDocument pdf, string dbName, PdfTrueTypeFont chineseFont, PdfTrueTypeFont englishFont)
        {
            for (int i = 0; i < pdf.Pages.Count; i++)
            {
                var page = pdf.Pages[i];
                float y = page.Canvas.ClientSize.Height - 15;
                page.Canvas.DrawString($"資料庫: {dbName}", chineseFont, PdfBrushes.Gray, new PointF(20, y));
                page.Canvas.DrawString($"第 {i + 1} 頁", chineseFont, PdfBrushes.Gray, new PointF(400, y));
            }
        }

        #endregion

        #region Helper Methods

        private string GetDisplayName(IProperty property)
        {
            try
            {
                var clrProperty = property.PropertyInfo ?? property.DeclaringType.ClrType.GetProperty(property.Name);
                if (clrProperty == null) return string.Empty;

                var displayAttr = clrProperty.GetCustomAttribute<DisplayAttribute>();
                if (displayAttr != null && !string.IsNullOrEmpty(displayAttr.Name)) return displayAttr.Name;

                var displayNameAttr = clrProperty.GetCustomAttribute<DisplayNameAttribute>();
                if (displayNameAttr != null) return displayNameAttr.DisplayName;

                try { return property.GetComment() ?? string.Empty; } catch { }
            }
            catch { }
            return string.Empty;
        }

        private string GetDisplayName(IEntityType entityType)
        {
            try
            {
                var displayAttr = entityType.ClrType.GetCustomAttribute<DisplayAttribute>();
                if (displayAttr != null && !string.IsNullOrEmpty(displayAttr.Name)) return displayAttr.Name;

                var displayNameAttr = entityType.ClrType.GetCustomAttribute<DisplayNameAttribute>();
                if (displayNameAttr != null) return displayNameAttr.DisplayName;
            }
            catch { }
            return string.Empty;
        }

        private string GetMaxLength(IProperty property)
        {
            try
            {
                var maxLength = property.GetMaxLength();
                if (maxLength.HasValue) return maxLength.Value.ToString();

                var precision = property.GetPrecision();
                var scale = property.GetScale();
                if (precision.HasValue && scale.HasValue) return $"{precision},{scale}";
                if (precision.HasValue) return precision.Value.ToString();
            }
            catch { }
            return "-";
        }

        private string GetEntityShortName(string fullName)
        {
            var parts = fullName.Split('.');
            return parts[parts.Length - 1];
        }

        private string GetTypeName(Type type)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
                return GetTypeName(Nullable.GetUnderlyingType(type)!) + "?";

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

        #endregion
    }
}
   