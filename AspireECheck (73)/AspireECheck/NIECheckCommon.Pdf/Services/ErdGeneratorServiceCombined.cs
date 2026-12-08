// Ported off Spire.Pdf/Spire.Pdf.Graphics onto twPDF (twSharp.text.pdf) — see ErdGeneratorServiceSingle.cs's
// header for the full rationale and ErdPdfCanvas.cs for the shared top-down-Y drawing wrapper used here.
//
// Everything in the "SVG Generation" region (GenerateCombinedViewSvg and its helpers, all the way down to
// DrawTableDataRow) is untouched: pure C#/LINQ/StringBuilder, no Spire dependency — this file's "SVG" is
// hand-built XML text with <a href="#..."> in-document navigation links, not drawn via any PDF library.
//
// Everything in the "PDF Generation" region was ported. Two structural notes:
//
// 1. This document mixes page sizes: the cover and table-of-contents pages are portrait (595x842, matching
//    Spire's `new SizeF(595, 842)`), while the ERD and table sections are landscape (842x595). twSharp/
//    classic-iText's Document doesn't support Spire's "just pass whatever SizeF you want to Pages.Add each
//    time" model — instead it's Document.SetPageSize(rect) followed by Document.NewPage(), which is the
//    standard classic-iText idiom (SetPageSize takes effect starting from the next NewPage(), not
//    immediately — see Document.cs's own SetPageSize/NewPage implementation).
//
// 2. AddPdfFooters originally looped over every finished PdfDocument page after the whole document was built
//    (Pages is random-access in Spire). twSharp/classic-iText writers only expose "the page currently being
//    written". This file's footer is simple (db name + "第 N 頁", no running total unlike
//    ErdGeneratorServiceTableView.cs's footer), so it's drawn via a plain twSharp.text.pdf.IPdfPageEvent
//    (CombinedFooterPageEvents, nested below) that fires automatically once per page as it finishes —
//    document.PageSize inside OnEndPage reports whatever size the *current* page actually is, so the footer
//    positions itself correctly on both the portrait cover/TOC pages and the landscape ERD/table pages.
//
// The many Spire PdfTrueTypeFont role-variables (title/header/body/small x chinese/english, per section) are
// collapsed to two BaseFont instances (chineseFont/englishFont), with each original role's point size passed
// explicitly at the matching draw call (24/14/10/8 for the four chinese roles, 9/8 for the two english roles
// used in this file) — same approach as the other four files in this porting batch.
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
using Microsoft.Extensions.Configuration;

namespace NIECheckCommon.Pdf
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
        private readonly IFontExtra _fontExtra = new FontExtra();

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

        // 縮小 ERD 方塊尺寸上限，讓「同一群關聯實體（父、子、孫層）盡量塞進同一頁」更容易達成。非主鍵/
        // 外鍵欄位只留 1 個當代表（其餘一律算進「隱藏 N／共 M 個」提示），但主鍵／外鍵一律全部顯示（見
        // GetErdDisplayedProperties）——這些是 ERD 圖真正想呈現的結構，不該被截斷邏輯藏起來。
        // 這些常數與 DrawErdEntity／ComputeErdEntityHeight／DrawPageRelationshipLines／DrawErdSection
        // 共用同一組數值，確保「預先估算的高度」跟「實際畫出來的高度」完全一致，避免版面對不齊或關聯
        // 線錨點算錯。
        private const int MaxPropertiesInErd = 1;
        private const float ErdEntityWidth = 200f;
        private const float ErdColumnSpacing = 225f; // 200 寬 + 25 欄距
        private const float ErdHeaderHeight = 22f;
        private const float ErdPropertyRowHeight = 12f;
        private const float ErdNavHintHeight = 12f;
        private const float ErdTruncationBannerHeight = 12f;

        // ERD 分群版面用的列距／緩衝常數，DrawErdSection 與 BuildRelationshipClusteredRows 共用同一組數值，
        // 確保「這一群還需要多少高度」的預先估算跟實際畫的時候完全一致。
        private const float ErdRowSpacing = 16f;
        private const float ErdRowOverflowBuffer = 6f;

        /// <summary>
        /// ERD 方塊實際要顯示的欄位：主鍵／外鍵一律全部顯示（這是 ERD 圖的重點，不受 MaxPropertiesInErd
        /// 限制），其餘一般欄位只用剩餘名額（MaxPropertiesInErd 扣掉主鍵／外鍵數量後，若還有剩）補上代表
        /// 性的前幾個，看不下的一律歸進「隱藏 N／共 M 個」提示。ComputeErdEntityHeight 與 DrawErdEntity
        /// 都呼叫這個方法決定要顯示的清單，確保兩處算出來的欄位數量永遠一致。
        /// </summary>
        private List<IProperty> GetErdDisplayedProperties(IEntityType entity)
        {
            var allProperties = entity.GetProperties().ToList();
            var keyProperties = allProperties.Where(p => p.IsPrimaryKey() || p.IsForeignKey()).ToList();
            int otherSlots = Math.Max(0, MaxPropertiesInErd - keyProperties.Count);
            var otherProperties = allProperties.Except(keyProperties).Take(otherSlots);
            return keyProperties.Concat(otherProperties).ToList();
        }

        /// <summary>
        /// 計算單一實體方塊的完整高度（含標題、屬性列、截斷提示、導覽提示）。DrawErdEntity 實際繪製時
        /// 逐段累加 currentY 的邏輯必須跟這裡完全對應，兩處都改到才不會讓版面估算跟實際繪製脫節。
        /// </summary>
        private float ComputeErdEntityHeight(IEntityType entity)
        {
            int totalProperties = entity.GetProperties().Count();
            int displayedCount = GetErdDisplayedProperties(entity).Count;
            bool isTruncated = displayedCount < totalProperties;

            float middleGap = isTruncated ? ErdTruncationBannerHeight + 4 : 4;
            return ErdHeaderHeight + 4 + displayedCount * ErdPropertyRowHeight + middleGap + ErdNavHintHeight + 4;
        }

        /// <summary>ERD 關聯線／跨頁標記／徽章的顏色調色盤：同一個 principal（父層）實體固定對應同一種顏色
        /// （見 GetRelationshipColor），讓同一個父層的所有子層關聯線一眼就能看出屬於同一群。用自訂的簡單
        /// 字元雜湊而非 string.GetHashCode()——.NET 的字串雜湊每次執行程序都會加入隨機化，同一個實體名稱
        /// 換一次重新產生文件顏色就會跳掉，這裡要的是「同一個資料庫模型每次重新產生結果都一樣」。</summary>
        private static readonly Color[] ErdRelationshipPalette = new[]
        {
            new Color(0, 121, 107),
            new Color(156, 39, 176),
            new Color(230, 81, 0),
            new Color(21, 101, 192),
            new Color(191, 54, 12),
            new Color(56, 142, 60),
            new Color(121, 85, 72),
            new Color(0, 131, 143),
            new Color(173, 20, 87),
            new Color(63, 81, 181),
            new Color(255, 111, 0),
            new Color(81, 45, 168),
        };

        private Color GetRelationshipColor(string principalEntityName)
        {
            int hash = 17;
            foreach (char c in principalEntityName) hash = unchecked(hash * 31 + c);

            int index = Math.Abs(hash) % ErdRelationshipPalette.Length;
            return ErdRelationshipPalette[index];
        }

        /// <summary>調色盤顏色本身用於填色（背景/線條），邊框用同一個色相的深色版本收邊，維持跟其他徽章
        /// 一致的「淺填色＋深邊框」風格。</summary>
        private static Color DarkenColor(Color color, float factor = 0.72f)
        {
            return new Color((int)(color.R * factor), (int)(color.G * factor), (int)(color.B * factor));
        }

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
                _logger.LogInformation("🚀 開始生成組合檢視 PDF...");

                BaseFont chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
                BaseFont englishFont = _fontExtra.GetBaseFont("Arial") ?? chineseFont;

                var model = GetDesignTimeModel();
                var entities = model.GetEntityTypes().ToList();

                _logger.LogInformation("📊 Generating PDF for {Count} entities...", entities.Count);

                byte[] pdfBytes = BuildCombinedViewPdf(entities, chineseFont, englishFont);

                _logger.LogInformation("✅ PDF generated successfully: {Size:N0} bytes ({Kb:F2} KB)", pdfBytes.Length, pdfBytes.Length / 1024.0);

                return pdfBytes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ PDF generation failed");
                throw;
            }
        }

        private byte[] BuildCombinedViewPdf(List<IEntityType> entities, BaseFont chineseFont, BaseFont englishFont)
        {
            Rectangle portraitSize = new Rectangle(595, 842);
            Rectangle landscapeSize = new Rectangle(842, 595);
            float bottomMargin = 70;

            using MemoryStream ms = new MemoryStream();
            Document document = new Document(portraitSize, 50, 50, 50, 50);
            PdfWriter writer = PdfWriter.GetInstance(document, ms);
            document.AddTitle($"資料庫完整文件 - {typeof(TDbContext).Name}");
            document.AddAuthor("ERD Generator System");
            document.AddCreator("ErdGeneratorServiceCombined<T>");

            // 見檔案開頭註解：以 IPdfPageEvent 在每頁結束時自動繪製頁尾（此檔案的頁尾不含總頁數，較簡單）。
            writer.PageEvent = new CombinedFooterPageEvents(typeof(TDbContext).Name, chineseFont);

            document.Open();
            PdfContentByte cb = writer.DirectContent;

            // 第 1 頁：封面（直式）
            ErdPdfCanvas portraitCanvas = new ErdPdfCanvas(cb, portraitSize.Width, portraitSize.Height);
            DrawCoverPage(portraitCanvas, chineseFont, entities.Count);

            // 第 2 頁：目錄（直式）
            document.NewPage();
            DrawTableOfContentsPage(portraitCanvas, entities, chineseFont);

            // 第 3 頁起：ERD 區塊（橫式）
            document.SetPageSize(landscapeSize);
            document.NewPage();
            ErdPdfCanvas landscapeCanvas = new ErdPdfCanvas(cb, landscapeSize.Width, landscapeSize.Height);
            DrawErdSection(document, landscapeCanvas, entities, chineseFont, englishFont, bottomMargin);

            // 表格區塊（橫式，另起新頁）
            document.NewPage();
            DrawTableSection(document, landscapeCanvas, entities, chineseFont, englishFont, bottomMargin);

            document.Close();
            return ms.ToArray();
        }

        private void DrawCoverPage(ErdPdfCanvas canvas, BaseFont chineseFont, int entityCount)
        {
            float y = 200;

            canvas.FillRectangle(new Color(227, 242, 253), 50, 100, 445, 300);
            canvas.StrokeRectangle(new Color(33, 150, 243), 3, 50, 100, 445, 300);

            string title = "資料庫完整文件";
            float titleWidth = canvas.MeasureWidth(title, chineseFont, 24);
            canvas.DrawString(title, chineseFont, 24, new Color(33, 150, 243), (495 - titleWidth) / 2, y);
            y += 70;

            string dbName = typeof(TDbContext).Name;
            float dbWidth = canvas.MeasureWidth(dbName, chineseFont, 14);
            canvas.DrawString(dbName, chineseFont, 14, ErdPdfCanvas.Black, (495 - dbWidth) / 2, y);
            y += 150;

            Color darkGray = new Color(169, 169, 169);
            canvas.DrawString($"📊 實體數量：{entityCount} 個", chineseFont, 10, darkGray, 100, y);
            y += 25;
            canvas.DrawString($"📅 產生日期：{DateTime.Now:yyyy年MM月dd日}", chineseFont, 10, darkGray, 100, y);
        }

        private void DrawTableOfContentsPage(ErdPdfCanvas canvas, List<IEntityType> entities, BaseFont chineseFont)
        {
            float y = 50;

            string title = "目錄";
            float titleWidth = canvas.MeasureWidth(title, chineseFont, 14);
            canvas.DrawString(title, chineseFont, 14, new Color(33, 150, 243), (495 - titleWidth) / 2, y);
            y += 50;

            canvas.DrawString("📊 實體關聯圖 (ERD)", chineseFont, 10, ErdPdfCanvas.Black, 70, y);
            y += 25;
            canvas.DrawString("📋 詳細表格檢視", chineseFont, 10, ErdPdfCanvas.Black, 70, y);
            y += 40;

            canvas.DrawString("實體列表：", chineseFont, 10, new Color(169, 169, 169), 70, y);
            y += 20;

            // 原本用 entities.Take(30) 只列出前 30 個，實體數一多（例如目前的 56 個）目錄就被腰斬，
            // 讓人誤以為文件漏了實體——其實 ERD 圖跟詳細表格都畫了完整的 56 個，只有目錄沒列全。
            // 改成雙欄：左欄列到頁尾就換右欄從頂端接著列，兩欄合計容量是單欄的兩倍，56 個綽綽有餘，
            // 不用再另外分頁。
            float listTop = y;
            float leftX = 90;
            float rightX = 310;
            float bottomLimit = canvas.PageHeight - 50;
            float lineHeight = 18;

            float x = leftX;
            foreach (var entity in entities)
            {
                if (y + lineHeight > bottomLimit)
                {
                    if (x == leftX)
                    {
                        // 左欄列滿了，換右欄從頂端重新開始列。
                        x = rightX;
                        y = listTop;
                    }
                    else
                    {
                        // 兩欄都列滿了。以目前已知的實體數量兩欄夠用，這裡只是保險，避免真的超量時把文字畫出頁面。
                        break;
                    }
                }

                canvas.DrawString($"• {GetEntityShortName(entity.Name)}", chineseFont, 10, ErdPdfCanvas.Black, x, y);
                y += lineHeight;
            }
        }

        /// <summary>
        /// 繪製 ERD 區塊（增強版 - 參考 ErdGeneratorServiceSingleEnhanced）
        /// </summary>
        private void DrawErdSection(Document document, ErdPdfCanvas canvas, List<IEntityType> entities, BaseFont chineseFont, BaseFont englishFont, float bottomMargin)
        {
            float DrawPageHeader(bool isFirstPage)
            {
                float y = 20;
                if (isFirstPage)
                {
                    canvas.FillRectangle(new Color(33, 150, 243), 20, y, canvas.PageWidth - 40, 45);
                    canvas.DrawString("第一部分：實體關聯圖 (ERD)", chineseFont, 24, ErdPdfCanvas.White, 40, y + 12);

                    string stats = $"共 {entities.Count} 個實體";
                    float statsWidth = canvas.MeasureWidth(stats, chineseFont, 8);
                    canvas.DrawString(stats, chineseFont, 8, ErdPdfCanvas.White, canvas.PageWidth - statsWidth - 40, y + 17);
                    y += 65;

                    // 圖例只在整個 ERD 區塊的第一頁畫一次。續頁不再重複畫圖例——原本每頁都畫，佔掉 90pt，
                    // 續頁能塞的列數因此被腰斬，跟「整群關聯實體盡量塞進同一頁」的目標互相牴觸。
                    DrawErdLegend(canvas, 20, y, chineseFont);
                    // 圖例底部跟第一列之間多留 14pt 淨空——跟續頁（標題列跟第一列之間天生就有這麼多間距）
                    // 對齊，讓 DrawCrossPageRelationshipMarker 貼在方塊正上方的小標籤，不管落在哪一頁的
                    // 第一列都有足夠空間，不會蓋到圖例或標題列。
                    y += 90 + 14;
                }
                else
                {
                    canvas.FillRectangle(new Color(33, 150, 243), 20, y, canvas.PageWidth - 40, 35);
                    canvas.DrawString("實體關聯圖 (ERD) - 續（圖例見本區塊第一頁）", chineseFont, 14, ErdPdfCanvas.White, 40, y + 10);
                    y += 50;
                }

                return y;
            }

            float currentY = DrawPageHeader(isFirstPage: true);

            // 依外鍵關聯把實體分群：一群＝一整個連通子圖（不只是直接鄰居，而是把父層、子層、孫層……
            // 一路遞迴展開後全部彼此可達的實體都算同一群），群內再依「階層深度」（離群內的根實體有多
            // 遠）由淺到深排成列——這樣子層、孫層都會盡量跟著同一群留在同一頁，且版面由上到下正好對應
            // 階層由淺到深，方便一眼看出整條依賴關係。細節見 BuildRelationshipClusteredRows。
            var clusters = BuildRelationshipClusteredRows(entities);

            // 每個實體方塊在「目前頁面」的邊界（左緣 x、所在列的上緣/下緣）。方塊全部畫完後才補畫關聯
            // 線，讓線條疊在方塊之上，而不是像原本那樣先畫線、後畫方塊把線整段蓋掉。
            var pageBoxes = new Dictionary<string, (float x, float rowTop, float rowBottom)>();

            void FlushRelationshipLines()
            {
                DrawPageRelationshipLines(canvas, entities, pageBoxes, englishFont);
                pageBoxes.Clear();
            }

            void DrawRow(ErdRowInfo rowInfo)
            {
                // 安全網：正常情況下呼叫這裡之前都已經確認整群放得下，不會觸發；只有「群組本身比一整
                // 頁還大」的極端情況（見下方 !clusterFitsAnyPage 分支）才會真的靠這個逐列判斷來換頁。
                bool overflowsCurrentRow = currentY + rowInfo.Height + ErdRowOverflowBuffer > canvas.PageHeight - bottomMargin;
                if (overflowsCurrentRow)
                {
                    FlushRelationshipLines();
                    document.NewPage();
                    currentY = DrawPageHeader(isFirstPage: false);
                }

                int col = 0;
                foreach (var entity in rowInfo.Entities)
                {
                    float x = 40 + col * ErdColumnSpacing;
                    DrawErdEntity(canvas, entity, x, currentY, chineseFont, englishFont);
                    pageBoxes[entity.Name] = (x, currentY, currentY + rowInfo.Height);
                    col++;
                }

                currentY += rowInfo.Height + ErdRowSpacing;
            }

            void DrawCluster(List<ErdRowInfo> cluster)
            {
                foreach (var rowInfo in cluster) DrawRow(rowInfo);
            }

            float continuationPageStartY = 20f + 50f; // 須對應 DrawPageHeader(isFirstPage: false) 的版面
            float availableOnFreshPage = canvas.PageHeight - bottomMargin - continuationPageStartY;

            // 待排版的群組，維持原本（字母序）順序。原本的邏輯是「這一群放不下當頁剩餘空間就整批換
            // 頁」，但换頁後如果那一頁剩下一大塊空間、後面剛好有個小群組能塞進去，舊邏輯完全不會回頭
            // 補——這就是 BankInfoDB/AliasDB、NIDictionary 那幾頁看起來大片留白、像是漏畫了實體的原
            // 因（其實都畫了，只是版面很浪費）。改成：這一群放不下時，先往後找一個放得進剩餘空間的較
            // 小群組插隊補上；找不到才真的換頁。群組內部順序、群組彼此的相對順序都不受影響，只有在當
            // 頁還有塞不滿的空間時才會借用後面較小的群組來補洞。
            var pending = new LinkedList<List<ErdRowInfo>>(clusters);

            while (pending.Count > 0)
            {
                var node = pending.First!;
                var cluster = node.Value;
                float clusterHeight = cluster[0].ClusterHeightFromHere;

                if (clusterHeight > availableOnFreshPage)
                {
                    // 群組本身就比一整頁還大的極端情況：不強求整群塞在一起，退回逐列自然分頁
                    // （DrawRow 裡的安全網會在需要時自己換頁），避免在下面的「找不到就換頁」邏輯
                    // 裡因為這個群組永遠放不下任何一頁而卡成無窮迴圈。
                    DrawCluster(cluster);
                    pending.RemoveFirst();
                    continue;
                }

                float availableHere = canvas.PageHeight - bottomMargin - currentY;

                if (clusterHeight <= availableHere)
                {
                    DrawCluster(cluster);
                    pending.RemoveFirst();
                    continue;
                }

                // 這一群放不下當頁剩餘空間：往後找一個放得進剩餘空間的較小群組先補進這塊空間。
                var fillNode = node.Next;
                while (fillNode != null && fillNode.Value[0].ClusterHeightFromHere > availableHere)
                {
                    fillNode = fillNode.Next;
                }

                if (fillNode != null)
                {
                    DrawCluster(fillNode.Value);
                    pending.Remove(fillNode);
                    continue;
                }

                // 沒有任何群組能補進這塊剩餘空間，換頁後重新評估（換頁後空間變大，這一群多半就放得下了）。
                FlushRelationshipLines();
                document.NewPage();
                currentY = DrawPageHeader(isFirstPage: false);
            }

            FlushRelationshipLines();
        }

        /// <summary>一列（最多 3 個實體）的版面資訊，用於 <see cref="BuildRelationshipClusteredRows"/>。</summary>
        private sealed class ErdRowInfo
        {
            public List<IEntityType> Entities { get; } = new();
            public float Height;
            /// <summary>是否為所屬群組的第一列。目前分頁邏輯已改成整群（List&lt;ErdRowInfo&gt;）為單位
            /// 處理，不再依賴這個旗標判斷分頁；保留純粹是每列都仍標記自己在群組中的位置，供除錯／未來
            /// 需要時使用。</summary>
            public bool IsClusterStart;

            /// <summary>從這一列開始（含本列）到同一群組結束為止，所需的總高度（含列距）。群組第一列
            /// 的這個值即整個群組的總高度，供 DrawErdSection 判斷整群放不放得下某塊剩餘空間。</summary>
            public float ClusterHeightFromHere;
        }

        /// <summary>
        /// 依外鍵關聯將實體分群、分層，再切成每列最多 3 個實體的版面列表，一個群組一個 List。
        /// 1) 分群：以無向圖找連通元件——只要兩個實體之間存在（不論幾步）外鍵關聯路徑，就算同一群，
        ///    子層、孫層、曾孫層都會被一路展開進來，不再只看直接鄰居。
        /// 2) 分層：群內以有向邊 principal → declaring（父 → 子）做拓樸排序，用最長路徑法算出每個
        ///    實體的階層深度（根＝群內沒有被同群任何實體參照的實體；若群內出現循環參照這種罕見情況，
        ///    退回用字母序最前的實體當根，避免整群排不出層級）。同一階層的實體排在同一批列裡，換階層
        ///    一律換列開始（不與前一階層擠在同一列），版面由上到下即對應階層由淺到深。
        /// 3) 群與群之間不共用同一列，讓呼叫端可以整群一起換頁或整群搬去補其他頁面的空隙；群組順序、
        ///    群內同階層的實體順序皆採名稱字母序，行為可重現。純資料/版面計算，無 Spire 相依。
        /// 回傳值：每個群組一個 List&lt;ErdRowInfo&gt;（該群組的所有列，依階層順序），外層 List 依群組
        /// 字母序排列。每個群組第一列的 ClusterHeightFromHere 即整個群組（含列距）所需的總高度，供呼叫
        /// 端判斷整群放不放得下某塊剩餘空間。
        /// </summary>
        private List<List<ErdRowInfo>> BuildRelationshipClusteredRows(List<IEntityType> entities)
        {
            var entityByName = entities.ToDictionary(e => e.Name);

            var undirectedNeighbors = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            var directedChildren = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            var inDegree = entities.ToDictionary(e => e.Name, _ => 0);

            void AddUndirected(string a, string b)
            {
                if (a == b) return;
                if (!undirectedNeighbors.TryGetValue(a, out var set))
                {
                    set = new SortedSet<string>(StringComparer.Ordinal);
                    undirectedNeighbors[a] = set;
                }
                set.Add(b);
            }

            foreach (var entity in entities)
            {
                foreach (var fk in entity.GetForeignKeys())
                {
                    string parent = fk.PrincipalEntityType.Name;
                    string child = fk.DeclaringEntityType.Name;
                    if (parent == child) continue;
                    if (!entityByName.ContainsKey(parent) || !entityByName.ContainsKey(child)) continue;

                    AddUndirected(parent, child);
                    AddUndirected(child, parent);

                    if (!directedChildren.TryGetValue(parent, out var kids))
                    {
                        kids = new SortedSet<string>(StringComparer.Ordinal);
                        directedChildren[parent] = kids;
                    }
                    if (kids.Add(child))
                    {
                        inDegree[child]++;
                    }
                }
            }

            // 1) 連通元件（BFS）：一群 = 沿外鍵關聯（不論方向、不論幾步）彼此可達的所有實體。
            var visited = new HashSet<string>();
            var clusters = new List<List<IEntityType>>();

            foreach (var entity in entities.OrderBy(e => e.Name, StringComparer.Ordinal))
            {
                if (visited.Contains(entity.Name)) continue;

                var componentNames = new List<string>();
                var bfsQueue = new Queue<string>();
                bfsQueue.Enqueue(entity.Name);
                visited.Add(entity.Name);

                while (bfsQueue.Count > 0)
                {
                    var current = bfsQueue.Dequeue();
                    componentNames.Add(current);

                    if (undirectedNeighbors.TryGetValue(current, out var nbrs))
                    {
                        foreach (var nbr in nbrs)
                        {
                            if (visited.Add(nbr)) bfsQueue.Enqueue(nbr);
                        }
                    }
                }

                clusters.Add(componentNames.Select(name => entityByName[name]).ToList());
            }

            var allClusterRows = new List<List<ErdRowInfo>>();

            foreach (var cluster in clusters)
            {
                var clusterNames = new HashSet<string>(cluster.Select(e => e.Name));

                // 2) 群內分層：Kahn 拓樸排序 + 最長路徑，得到每個實體離群內根實體的階層深度。
                var level = new Dictionary<string, int>();
                var remainingInDegree = clusterNames.ToDictionary(n => n, n => inDegree[n]);
                var topoQueue = new Queue<string>(
                    clusterNames.Where(n => remainingInDegree[n] == 0).OrderBy(n => n, StringComparer.Ordinal));

                if (topoQueue.Count == 0 && clusterNames.Count > 0)
                {
                    // 群內全部互相參照（循環）：退回用字母序最前的實體當根。
                    topoQueue.Enqueue(clusterNames.OrderBy(n => n, StringComparer.Ordinal).First());
                }
                foreach (var root in topoQueue) level[root] = 0;

                var processQueue = new Queue<string>(topoQueue);
                while (processQueue.Count > 0)
                {
                    var current = processQueue.Dequeue();
                    if (!directedChildren.TryGetValue(current, out var kids)) continue;

                    foreach (var child in kids)
                    {
                        if (!clusterNames.Contains(child)) continue;

                        int candidate = level[current] + 1;
                        if (!level.TryGetValue(child, out var existing) || candidate > existing)
                        {
                            level[child] = candidate;
                        }

                        remainingInDegree[child]--;
                        if (remainingInDegree[child] <= 0)
                        {
                            processQueue.Enqueue(child);
                        }
                    }
                }

                // 循環參照殘留、沒被排到層級的實體，一律歸到目前已知最深層之後。
                int fallbackLevel = (level.Count > 0 ? level.Values.Max() : -1) + 1;
                foreach (var name in clusterNames)
                {
                    if (!level.ContainsKey(name)) level[name] = fallbackLevel;
                }

                var levelGroups = cluster
                    .GroupBy(e => level[e.Name])
                    .OrderBy(g => g.Key)
                    .Select(g => g.OrderBy(e => e.Name, StringComparer.Ordinal).ToList());

                // 3) 依階層切成列：同一階層排在同一批列裡，換階層一律換列開始。
                var clusterRows = new List<ErdRowInfo>();
                bool firstRowOfCluster = true;

                foreach (var levelEntities in levelGroups)
                {
                    for (int i = 0; i < levelEntities.Count; i += 3)
                    {
                        var rowInfo = new ErdRowInfo { IsClusterStart = firstRowOfCluster };
                        firstRowOfCluster = false;
                        rowInfo.Entities.AddRange(levelEntities.Skip(i).Take(3));
                        rowInfo.Height = CalculateRowHeightEnhanced(rowInfo.Entities);
                        clusterRows.Add(rowInfo);
                    }
                }

                float accumulated = 0;
                for (int i = clusterRows.Count - 1; i >= 0; i--)
                {
                    accumulated += clusterRows[i].Height + ErdRowSpacing;
                    clusterRows[i].ClusterHeightFromHere = accumulated;
                }

                allClusterRows.Add(clusterRows);
            }

            return allClusterRows;
        }

        /// <summary>
        /// 計算一列（最多 3 個實體）的高度（增強版）— 純數值計算，無 Spire 相依。
        /// 實際每個實體的高度算法見 <see cref="ComputeErdEntityHeight"/>（與 DrawErdEntity 共用）。
        /// </summary>
        private float CalculateRowHeightEnhanced(List<IEntityType> row)
        {
            float maxHeight = 0;

            foreach (var entity in row)
            {
                maxHeight = Math.Max(maxHeight, ComputeErdEntityHeight(entity));
            }

            return maxHeight;
        }

        /// <summary>
        /// 繪製增強版圖例
        /// </summary>
        private void DrawErdLegend(ErdPdfCanvas canvas, float x, float y, BaseFont chineseFont)
        {
            float legendWidth = 800;
            float legendHeight = 85;

            canvas.FillRectangle(new Color(250, 250, 250), x, y, legendWidth, legendHeight);
            canvas.StrokeRectangle(new Color(33, 150, 243), 2, x, y, legendWidth, legendHeight);

            float currentX = x + 15;
            float currentY = y + 15;

            canvas.DrawString("圖例說明 (Legend)", chineseFont, 10, new Color(33, 150, 243), currentX, currentY);
            currentY += 25;

            canvas.DrawString("PK", chineseFont, 8, new Color(255, 107, 107), currentX, currentY);
            canvas.DrawString(" = 主鍵 (Primary Key)", chineseFont, 8, ErdPdfCanvas.Black, currentX + 25, currentY);
            currentX += 180;

            canvas.DrawString("FK", chineseFont, 8, new Color(78, 205, 196), currentX, currentY);
            canvas.DrawString(" = 外鍵 (Foreign Key)", chineseFont, 8, ErdPdfCanvas.Black, currentX + 25, currentY);
            currentX += 180;

            canvas.FillRectangle(new Color(255, 152, 0), currentX, currentY - 2, 25, 15);
            canvas.DrawString("🔽", chineseFont, 8, ErdPdfCanvas.White, currentX + 5, currentY);
            canvas.DrawString(" = 有欄位被截斷", chineseFont, 8, ErdPdfCanvas.Black, currentX + 30, currentY);

            currentX = x + 15;
            currentY += 22;

            float lineStartX = currentX;
            float lineY = currentY + 5;
            canvas.DrawLine(new Color(102, 102, 102), 1.5f, lineStartX, lineY, lineStartX + 40, lineY);

            canvas.FillPolygon(new Color(102, 102, 102),
                (lineStartX + 40, lineY),
                (lineStartX + 34, lineY - 3),
                (lineStartX + 34, lineY + 3));

            canvas.DrawString(" = 關聯關係", chineseFont, 8, ErdPdfCanvas.Black, lineStartX + 45, currentY);

            currentX += 180;

            canvas.FillRectangle(new Color(0, 121, 107), currentX, currentY - 2, 35, 15);
            canvas.StrokeRectangle(new Color(0, 96, 85), 1, currentX, currentY - 2, 35, 15);
            canvas.DrawString("N:1", chineseFont, 8, ErdPdfCanvas.White, currentX + 6, currentY);
            canvas.DrawString(" = 多對一", chineseFont, 8, ErdPdfCanvas.Black, currentX + 40, currentY);

            currentX += 130;

            canvas.FillRectangle(new Color(156, 39, 176), currentX, currentY - 2, 30, 15);
            canvas.StrokeRectangle(new Color(123, 31, 162), 1, currentX, currentY - 2, 30, 15);
            canvas.DrawString("1:1", chineseFont, 8, ErdPdfCanvas.White, currentX + 6, currentY);
            canvas.DrawString(" = 一對一", chineseFont, 8, ErdPdfCanvas.Black, currentX + 35, currentY);
        }

        /// <summary>
        /// 繪製本頁所有可連線的外鍵關聯（帶彩色基數標記）。取代原本按「列」畫線的版本，幾個關鍵改良：
        /// 1) 由呼叫端（DrawErdSection）保證此方法在該頁所有實體方塊都畫完後才呼叫，因此線條疊在方塊
        ///    之上，不會被方塊的填色背景蓋住——這正是原本關聯線視覺上「消失」的主因。
        /// 2) 不再要求兩端實體必須同一列：只要兩端都落在同一頁（pageBoxes 皆有紀錄）就會畫線，同列走
        ///    直線（貼齊方塊邊緣，不穿過方塊本文），跨列則走「下緣→轉折→上緣」的折線繞道，比直線貫穿
        ///    中間列的方塊更清楚。
        /// 3) 兩端分屬不同頁的情況：一張 PDF 頁面就是一張獨立的紙，實際的線段本來就不可能畫過頁面邊界
        ///    ——這是紙本分頁固有的限制，不是這裡的程式邏輯能繞過的。改用 DrawCrossPageRelationshipMarker
        ///    在子實體方塊上貼一個可點擊的小標籤，連到 principal 實體方塊（見 DrawErdEntity 用
        ///    LocalDestination 幫每個方塊註冊的具名目的地），點下去會直接跳轉過去，是紙本分頁下「跨頁
        ///    連線」唯一有意義的替代方案（PdfReader 開啟的檢視器都支援這種內部連結跳轉）。
        /// 4) 線條／徽章顏色改用 GetRelationshipColor(principal 實體名稱) 決定，不再是固定灰色——同一個
        ///    父層（principal）不管有幾個子層，全部子層連到它的線跟徽章都會是同一種顏色，一眼就能看出
        ///    哪些子層共享同一個父層。基數（N:1／1:1）改用徽章文字本身傳達，不再靠顏色區分。
        /// </summary>
        private void DrawPageRelationshipLines(ErdPdfCanvas canvas, List<IEntityType> entities,
            Dictionary<string, (float x, float rowTop, float rowBottom)> pageBoxes, BaseFont englishFont)
        {
            const float entityWidth = ErdEntityWidth;
            const float headerHeight = ErdHeaderHeight;

            var processedRelationships = new HashSet<string>();

            foreach (var entity in entities)
            {
                if (!pageBoxes.TryGetValue(entity.Name, out var fromBox)) continue;

                foreach (var fk in entity.GetForeignKeys())
                {
                    if (fk.PrincipalEntityType.Name == entity.Name) continue; // 自我參照：暫不繪製迴圈線

                    string relationshipKey = $"{fk.DeclaringEntityType.Name}->{fk.PrincipalEntityType.Name}";
                    if (processedRelationships.Contains(relationshipKey)) continue;

                    if (!pageBoxes.TryGetValue(fk.PrincipalEntityType.Name, out var toBox))
                    {
                        processedRelationships.Add(relationshipKey);
                        DrawCrossPageRelationshipMarker(canvas, fromBox, fk, englishFont);
                        continue;
                    }

                    processedRelationships.Add(relationshipKey);

                    Color lineColor = GetRelationshipColor(fk.PrincipalEntityType.Name);

                    float fromCenterX = fromBox.x + entityWidth / 2;
                    float toCenterX = toBox.x + entityWidth / 2;
                    float fromHeaderMidY = fromBox.rowTop + headerHeight / 2;
                    float toHeaderMidY = toBox.rowTop + headerHeight / 2;

                    bool sameRow = Math.Abs(fromBox.rowTop - toBox.rowTop) < 0.5f;
                    float labelX, labelY;

                    if (sameRow)
                    {
                        bool fromIsLeft = fromCenterX < toCenterX;
                        float fromX = fromIsLeft ? fromBox.x + entityWidth : fromBox.x;
                        float toX = fromIsLeft ? toBox.x : toBox.x + entityWidth;

                        canvas.DrawLine(lineColor, 1.8f, fromX, fromHeaderMidY, toX, toHeaderMidY);
                        DrawArrow(canvas, fromX, fromHeaderMidY, toX, toHeaderMidY, lineColor);

                        labelX = (fromX + toX) / 2;
                        labelY = fromHeaderMidY - 12;
                    }
                    else
                    {
                        bool fromIsAbove = fromBox.rowTop < toBox.rowTop;
                        float fromY = fromIsAbove ? fromBox.rowBottom : fromBox.rowTop;
                        float toY = fromIsAbove ? toBox.rowTop : toBox.rowBottom;
                        float midY = (fromY + toY) / 2;

                        canvas.DrawLine(lineColor, 1.8f, fromCenterX, fromY, fromCenterX, midY);
                        canvas.DrawLine(lineColor, 1.8f, fromCenterX, midY, toCenterX, midY);
                        canvas.DrawLine(lineColor, 1.8f, toCenterX, midY, toCenterX, toY);
                        DrawArrow(canvas, toCenterX, midY, toCenterX, toY, lineColor);

                        labelX = (fromCenterX + toCenterX) / 2;
                        labelY = midY - 12;
                    }

                    string cardinality = fk.IsUnique ? "1:1" : "N:1";
                    Color bgColor = lineColor;
                    Color borderColor = DarkenColor(lineColor);

                    float labelTextWidth = canvas.MeasureWidth(cardinality, englishFont, 8);
                    float padding = 5;
                    float labelWidth = labelTextWidth + padding * 2;
                    float labelHeight = 8 + padding;

                    canvas.FillRectangle(bgColor, labelX - labelWidth / 2, labelY - padding / 2, labelWidth, labelHeight);
                    canvas.StrokeRectangle(borderColor, 1, labelX - labelWidth / 2, labelY - padding / 2, labelWidth, labelHeight);
                    canvas.DrawString(cardinality, englishFont, 8, ErdPdfCanvas.White, labelX - labelTextWidth / 2, labelY);
                }
            }
        }

        /// <summary>
        /// 貼一個可點擊的小標籤在子實體方塊的正上方，指向落在別頁的 principal 實體（見 DrawErdEntity 用
        /// LocalDestination 幫每個方塊註冊的具名目的地 "erdbox_{實體名稱}"）。LocalGoto／LocalDestination
        /// 不分先後順序，就算 principal 實際上畫在更早的頁面（已經寫出、無法回頭）也能正確解析——這正是
        /// 這個標記能work的原因：它不需要「回頭」在 principal 那一頁補畫任何東西。標籤高度故意壓在
        /// ErdRowSpacing（列與列的間距）之內，避免蓋到上一列的方塊。
        /// </summary>
        private void DrawCrossPageRelationshipMarker(ErdPdfCanvas canvas,
            (float x, float rowTop, float rowBottom) fromBox, IForeignKey fk, BaseFont englishFont)
        {
            string principalShortName = GetEntityShortName(fk.PrincipalEntityType.Name);
            if (principalShortName.Length > 14) principalShortName = principalShortName.Substring(0, 13) + "…";

            string cardinality = fk.IsUnique ? "1:1" : "N:1";
            string label = $"↗ {cardinality} {principalShortName}";

            // 跟同一頁內的關聯線／徽章用同一個規則上色（見 GetRelationshipColor），這樣即使關聯被拆成
            // 「同頁畫線」跟「跨頁貼標籤」兩種形式，同一個父層底下的子層看起來仍然是同一種顏色。
            Color bgColor = GetRelationshipColor(fk.PrincipalEntityType.Name);
            Color borderColor = DarkenColor(bgColor);

            const float labelFontSize = 6f;
            const float labelHeight = 10f; // 須小於 ErdRowSpacing，避免蓋到上一列的方塊
            float labelWidth = Math.Min(ErdEntityWidth - 4, canvas.MeasureWidth(label, englishFont, labelFontSize) + 6);
            float labelX = fromBox.x + (ErdEntityWidth - labelWidth) / 2;
            float labelY = fromBox.rowTop - labelHeight - 2;

            canvas.FillRectangle(bgColor, labelX, labelY, labelWidth, labelHeight);
            canvas.StrokeRectangle(borderColor, 1, labelX, labelY, labelWidth, labelHeight);
            canvas.DrawString(label, englishFont, labelFontSize, ErdPdfCanvas.White, labelX + 3, labelY + 2);

            canvas.ContentByte.LocalGoto($"erdbox_{fk.PrincipalEntityType.Name}",
                labelX, canvas.FlipY(labelY + labelHeight), labelX + labelWidth, canvas.FlipY(labelY));
        }

        private void DrawErdEntity(ErdPdfCanvas canvas, IEntityType entity, float x, float y, BaseFont chineseFont, BaseFont englishFont)
        {
            // 具名目的地：讓跨頁的關聯（見 DrawPageRelationshipLines 的「跨頁關聯標記」）可以用
            // LocalGoto 連結精準跳轉到這個實體方塊，不管它實際落在哪一頁。LocalDestination／LocalGoto
            // 不分先後順序，就算連結先被畫在別頁也能正確解析（twSharp/classic-iText 的行為）。
            canvas.ContentByte.LocalDestination($"erdbox_{entity.Name}",
                new PdfDestination(PdfDestination.FITH, canvas.FlipY(y)));

            var allProperties = entity.GetProperties().ToList();
            var displayedProperties = GetErdDisplayedProperties(entity);
            bool isTruncated = displayedProperties.Count < allProperties.Count;

            float entityWidth = ErdEntityWidth;
            float headerHeight = ErdHeaderHeight;
            float propertyHeight = ErdPropertyRowHeight;
            float navHintHeight = ErdNavHintHeight;
            // 與 ComputeErdEntityHeight 使用完全相同的段落高度累加，兩處算法必須保持一致，見該方法註解。
            float entityHeight = ComputeErdEntityHeight(entity);
            string entityName = GetEntityShortName(entity.Name);
            string entityDisplayName = GetDisplayName(entity);

            canvas.FillRectangle(new Color(200, 200, 200), x + 2, y + 2, entityWidth, entityHeight);
            canvas.FillRectangle(new Color(245, 250, 255), x, y, entityWidth, entityHeight);

            Color headerColor = isTruncated ? new Color(255, 152, 0) : new Color(33, 150, 243);
            canvas.FillRectangle(headerColor, x, y, entityWidth, headerHeight);

            string displayNameText = isTruncated ? $"🔽 {entityName}" : entityName;

            if (!string.IsNullOrEmpty(entityDisplayName))
            {
                float nameWidth = canvas.MeasureWidth(displayNameText, englishFont, 8);
                canvas.DrawString(displayNameText, englishFont, 8, ErdPdfCanvas.White, x + (entityWidth - nameWidth) / 2, y + 6);

                string displayLabel = $"({entityDisplayName})";
                float displayWidth = canvas.MeasureWidth(displayLabel, chineseFont, 6.5f);
                canvas.DrawString(displayLabel, chineseFont, 6.5f, ErdPdfCanvas.White, x + (entityWidth - displayWidth) / 2, y + 13);
            }
            else
            {
                float nameWidth = canvas.MeasureWidth(displayNameText, chineseFont, 11);
                canvas.DrawString(displayNameText, chineseFont, 11, ErdPdfCanvas.White, x + (entityWidth - nameWidth) / 2, y + 9);
            }

            float currentY = y + headerHeight + 4;

            foreach (var property in displayedProperties)
            {
                string icon = property.IsPrimaryKey() ? "🔑" : property.IsForeignKey() ? "🔗" : "○";
                Color textColor = property.IsPrimaryKey()
                    ? new Color(255, 107, 107)
                    : property.IsForeignKey()
                    ? new Color(78, 205, 196)
                    : ErdPdfCanvas.Black;

                canvas.DrawString($"{icon} {property.Name}", chineseFont, 7, textColor, x + 8, currentY);

                currentY += propertyHeight;
            }

            if (isTruncated)
            {
                int hiddenCount = allProperties.Count - displayedProperties.Count;
                currentY += 2;

                canvas.FillRectangle(new Color(255, 243, 224), x + 6, currentY, entityWidth - 12, ErdTruncationBannerHeight);
                canvas.StrokeRectangle(new Color(255, 152, 0), 1f, x + 6, currentY, entityWidth - 12, ErdTruncationBannerHeight);

                string truncText = $"🔽 隱藏 {hiddenCount}／共 {allProperties.Count} 個";
                float truncWidth = canvas.MeasureWidth(truncText, chineseFont, 6.5f);
                canvas.DrawString(truncText, chineseFont, 6.5f, new Color(230, 81, 0), x + (entityWidth - truncWidth) / 2, currentY + 4);

                currentY += ErdTruncationBannerHeight + 2;
            }
            else
            {
                currentY += 4;
            }

            // 「詳見第二部分」不再只是裝飾文字——貼一個 LocalGoto，讓它變成可點擊跳轉到第二部分對應
            // 詳細表格的按鈕。目的地 "detailbox_{實體名稱}" 由 DrawEntityTable／DrawEntityTableWithPaging
            // 在畫該實體的表格時註冊；LocalGoto／LocalDestination 不分先後順序，這裡先連結、之後（第二
            // 部分本來就排在 ERD 之後）才註冊目的地，一樣能正確解析。
            float navHintX = x + 6;
            canvas.FillRectangle(new Color(227, 242, 253), navHintX, currentY, entityWidth - 12, navHintHeight);
            canvas.StrokeRectangle(new Color(33, 150, 243), 1, navHintX, currentY, entityWidth - 12, navHintHeight);

            string navHint = "📋 詳見第二部分";
            float navWidth = canvas.MeasureWidth(navHint, chineseFont, 6.5f);
            canvas.DrawString(navHint, chineseFont, 6.5f, new Color(21, 101, 192), x + (entityWidth - navWidth) / 2, currentY + 4);

            canvas.ContentByte.LocalGoto($"detailbox_{entity.Name}",
                navHintX, canvas.FlipY(currentY + navHintHeight), navHintX + (entityWidth - 12), canvas.FlipY(currentY));

            Color borderColor2 = isTruncated ? new Color(255, 152, 0) : new Color(33, 150, 243);
            canvas.StrokeRectangle(borderColor2, 2f, x, y, entityWidth, entityHeight);
        }

        private void DrawArrow(ErdPdfCanvas canvas, float fromX, float fromY, float toX, float toY, Color color)
        {
            double angle = Math.Atan2(toY - fromY, toX - fromX);
            int arrowSize = 8;

            float arrowPoint1X = (float)(toX - arrowSize * Math.Cos(angle - Math.PI / 6));
            float arrowPoint1Y = (float)(toY - arrowSize * Math.Sin(angle - Math.PI / 6));

            float arrowPoint2X = (float)(toX - arrowSize * Math.Cos(angle + Math.PI / 6));
            float arrowPoint2Y = (float)(toY - arrowSize * Math.Sin(angle + Math.PI / 6));

            canvas.FillPolygon(color, (toX, toY), (arrowPoint1X, arrowPoint1Y), (arrowPoint2X, arrowPoint2Y));
        }

        private void DrawTableSection(Document document, ErdPdfCanvas canvas, List<IEntityType> entities, BaseFont chineseFont, BaseFont englishFont, float bottomMargin)
        {
            float currentY = 20;

            canvas.FillRectangle(new Color(255, 152, 0), 20, currentY, canvas.PageWidth - 40, 45);
            canvas.DrawString("第二部分：詳細表格檢視", chineseFont, 24, ErdPdfCanvas.White, 40, currentY + 12);

            currentY += 65;

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                var properties = entity.GetProperties().ToList();
                float tableHeight = 35 + 22 + (properties.Count * 22) + 2;

                if (currentY + tableHeight > canvas.PageHeight - bottomMargin)
                {
                    document.NewPage();
                    currentY = 20;
                }

                if (tableHeight > canvas.PageHeight - bottomMargin - 50)
                {
                    currentY = DrawEntityTableWithPaging(document, canvas, entity, 20, currentY, chineseFont, englishFont, bottomMargin);
                }
                else
                {
                    float actualHeight = DrawEntityTable(canvas, entity, 20, currentY, chineseFont, englishFont);
                    currentY += actualHeight + 30;
                }
            }
        }

        /// <summary>
        /// 貼一個「↩ 回 ERD 圖」的可點擊按鈕在第二部分表格標題列的右側，連到 DrawErdEntity 用
        /// LocalDestination 幫該實體 ERD 方塊註冊的具名目的地 "erdbox_{實體名稱}"（第一部分已經畫完，
        /// 目的地此時必定已經註冊）。也同時註冊 "detailbox_{實體名稱}" 這個目的地本身——這是 ERD 方塊上
        /// 「詳見第二部分」按鈕（見 DrawErdEntity）跳轉過來的目標。分頁續表（DrawEntityTableWithPaging
        /// 的 "(續)" 標題）不會重複呼叫這個方法，只在表格第一次出現的標題列註冊一次，避免重複的具名
        /// 目的地。
        /// </summary>
        private void DrawErdBackButton(ErdPdfCanvas canvas, IEntityType entity, float headerX, float headerY, float headerWidth, float headerHeight, BaseFont chineseFont)
        {
            canvas.ContentByte.LocalDestination($"detailbox_{entity.Name}",
                new PdfDestination(PdfDestination.FITH, canvas.FlipY(headerY)));

            float buttonWidth = 92;
            float buttonHeight = 20;
            float buttonX = headerX + headerWidth - buttonWidth - 10;
            float buttonY = headerY + (headerHeight - buttonHeight) / 2;

            canvas.FillRectangle(ErdPdfCanvas.White, buttonX, buttonY, buttonWidth, buttonHeight);
            canvas.StrokeRectangle(new Color(21, 101, 192), 1, buttonX, buttonY, buttonWidth, buttonHeight);

            string label = "↩ 回 ERD 圖";
            float labelWidth = canvas.MeasureWidth(label, chineseFont, 8);
            canvas.DrawString(label, chineseFont, 8, new Color(21, 101, 192), buttonX + (buttonWidth - labelWidth) / 2, buttonY + 6);

            canvas.ContentByte.LocalGoto($"erdbox_{entity.Name}",
                buttonX, canvas.FlipY(buttonY + buttonHeight), buttonX + buttonWidth, canvas.FlipY(buttonY));
        }

        private float DrawEntityTable(ErdPdfCanvas canvas, IEntityType entity, float x, float y, BaseFont chineseFont, BaseFont englishFont)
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

            canvas.FillRectangle(new Color(33, 150, 243), x, currentY, tableWidth, 35);
            canvas.DrawString(entityFullName, chineseFont, 14, ErdPdfCanvas.White, x + 10, currentY + 10);
            DrawErdBackButton(canvas, entity, x, currentY, tableWidth, 35, chineseFont);

            currentY += 35;

            DrawTableColumnHeaders(canvas, x, currentY, tableWidth, rowHeight, chineseFont, colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);

            currentY += rowHeight;

            int rowIndex = 0;
            foreach (var property in properties)
            {
                DrawPropertyRow(canvas, property, x, currentY, tableWidth, rowHeight, rowIndex,
                    colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth, chineseFont, englishFont);

                currentY += rowHeight;
                rowIndex++;
            }

            canvas.DrawLine(new Color(224, 224, 224), 0.5f, x, currentY, x + tableWidth, currentY);
            canvas.StrokeRectangle(new Color(33, 150, 243), 2, x, y, tableWidth, currentY - y);

            return currentY - y;
        }

        private float DrawEntityTableWithPaging(Document document, ErdPdfCanvas canvas, IEntityType entity, float x, float startY, BaseFont chineseFont, BaseFont englishFont, float bottomMargin)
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

            canvas.FillRectangle(new Color(33, 150, 243), x, currentY, tableWidth, 35);
            canvas.DrawString(entityFullName, chineseFont, 14, ErdPdfCanvas.White, x + 10, currentY + 10);
            DrawErdBackButton(canvas, entity, x, currentY, tableWidth, 35, chineseFont);

            currentY += 35;

            DrawTableColumnHeaders(canvas, x, currentY, tableWidth, rowHeight, chineseFont, colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);

            currentY += rowHeight;

            int rowIndex = 0;

            foreach (var property in properties)
            {
                if (currentY + rowHeight > canvas.PageHeight - bottomMargin)
                {
                    canvas.StrokeRectangle(new Color(33, 150, 243), 2, x, tableStartY, tableWidth, currentY - tableStartY);

                    document.NewPage();
                    currentY = 20;
                    tableStartY = currentY;

                    canvas.FillRectangle(new Color(33, 150, 243), x, currentY, tableWidth, 35);
                    canvas.DrawString($"{entityFullName} (續)", chineseFont, 14, ErdPdfCanvas.White, x + 10, currentY + 10);

                    currentY += 35;

                    DrawTableColumnHeaders(canvas, x, currentY, tableWidth, rowHeight, chineseFont, colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);

                    currentY += rowHeight;
                }

                DrawPropertyRow(canvas, property, x, currentY, tableWidth, rowHeight, rowIndex,
                    colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth, chineseFont, englishFont);

                currentY += rowHeight;
                rowIndex++;
            }

            canvas.StrokeRectangle(new Color(33, 150, 243), 2, x, tableStartY, tableWidth, currentY - tableStartY);

            return currentY;
        }

        private void DrawTableColumnHeaders(ErdPdfCanvas canvas, float x, float y, float tableWidth, float rowHeight,
            BaseFont chineseFont, float colFieldWidth, float colTypeWidth, float colLengthWidth, float colRequiredWidth)
        {
            canvas.FillRectangle(new Color(227, 242, 253), x, y, tableWidth, rowHeight);

            Color headerColor = new Color(21, 101, 192);

            float colX = x + 8;
            canvas.DrawString("欄位名稱", chineseFont, 10, headerColor, colX, y + 6);

            colX += colFieldWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("類型", chineseFont, 10, headerColor, colX, y + 6);

            colX += colTypeWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("長度", chineseFont, 10, headerColor, colX, y + 6);

            colX += colLengthWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("必要性", chineseFont, 10, headerColor, colX, y + 6);

            colX += colRequiredWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("說明", chineseFont, 10, headerColor, colX, y + 6);
        }

        private void DrawPropertyRow(ErdPdfCanvas canvas, IProperty property, float x, float y, float tableWidth, float rowHeight,
            int rowIndex, float colFieldWidth, float colTypeWidth, float colLengthWidth, float colRequiredWidth,
            BaseFont chineseFont, BaseFont englishFont)
        {
            Color bgColor;
            if (property.IsPrimaryKey())
                bgColor = new Color(255, 235, 238);
            else if (property.IsForeignKey())
                bgColor = new Color(224, 242, 241);
            else
                bgColor = rowIndex % 2 == 0 ? ErdPdfCanvas.White : new Color(250, 250, 250);

            canvas.FillRectangle(bgColor, x, y, tableWidth, rowHeight);

            float colX = x + 8;

            string fieldIcon = "";
            Color textColor = ErdPdfCanvas.Black;
            if (property.IsPrimaryKey())
            {
                fieldIcon = "PK ";
                textColor = new Color(211, 47, 47);
            }
            else if (property.IsForeignKey())
            {
                fieldIcon = "FK ";
                textColor = new Color(0, 121, 107);
            }

            canvas.DrawString(fieldIcon + property.Name, englishFont, 9, textColor, colX, y + 6);

            colX += colFieldWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString(GetTypeName(property.ClrType), englishFont, 9, ErdPdfCanvas.Black, colX, y + 6);

            colX += colTypeWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString(GetMaxLength(property), englishFont, 9, ErdPdfCanvas.Black, colX, y + 6);

            colX += colLengthWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            string required = property.IsNullable ? "可空" : "必填";
            if (property.IsPrimaryKey()) required = "主鍵";
            else if (property.IsForeignKey()) required = "外鍵";

            canvas.DrawString(required, chineseFont, 8, ErdPdfCanvas.Black, colX, y + 6);

            colX += colRequiredWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            string description = GetDisplayName(property);
            if (string.IsNullOrEmpty(description)) description = "-";

            canvas.DrawString(description, chineseFont, 8, ErdPdfCanvas.Black, colX, y + 6);

            canvas.DrawLine(new Color(224, 224, 224), 0.5f, x, y, x + tableWidth, y);
        }

        /// <summary>
        /// 每頁結束時自動繪製頁尾（資料庫名稱／頁碼）。這個檔案的頁尾不含「共 N 頁」（原 Spire 版本本來就沒有），
        /// 所以不需要 ErdGeneratorServiceTableView.cs 那個共用範本收尾填總頁數的技巧，直接逐頁畫即可。
        /// document.PageSize 會回報目前這一頁實際的大小，讓封面/目錄（直式）與 ERD/表格頁（橫式）的頁尾都能正確定位。
        /// </summary>
        private sealed class CombinedFooterPageEvents : PdfPageEventHelper
        {
            private readonly string _dbName;
            private readonly BaseFont _chineseFont;

            public CombinedFooterPageEvents(string dbName, BaseFont chineseFont)
            {
                _dbName = dbName;
                _chineseFont = chineseFont;
            }

            public override void OnEndPage(PdfWriter writer, Document document)
            {
                PdfContentByte cb = writer.DirectContent;
                float pageWidth = document.PageSize.Width;
                float pageHeight = document.PageSize.Height;
                ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);
                float footerY = pageHeight - 15;

                canvas.DrawString($"資料庫: {_dbName}", _chineseFont, 8, ErdPdfCanvas.Gray, 20, footerY);
                canvas.DrawString($"第 {writer.PageNumber} 頁", _chineseFont, 8, ErdPdfCanvas.Gray, 400, footerY);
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
