// Ported off Spire.Pdf/Spire.Pdf.Graphics onto twPDF (twSharp.text.pdf) — see ErdGeneratorServiceSingle.cs's
// header for the full rationale and ErdPdfCanvas.cs for the shared top-down-Y drawing wrapper used here.
//
// GetDesignTimeModel/GetDisplayName/GetEntityDisplayName/GetMaxLength/CalculateLayout/GenerateSvg (the SVG
// version)/GetSvgStyles/GenerateTableForEntity/DrawTableHeaderRow/DrawTableDataRow/AddLegendToSvg/
// GetEntityShortName/GetTypeName are untouched: pure C#/LINQ/StringBuilder/reflection, no Spire dependency.
//
// GenerateTableViewPdf/DrawTableViewOnPdf/DrawEntityTableWithPaging/DrawColumnHeaders/DrawPropertyRow/
// GenerateErrorPdf and font loading were ported the same way as the other files in this batch (eight/six
// Spire PdfTrueTypeFont role-variables collapsed to two BaseFont instances, explicit point sizes per call).
//
// This file is different from the other four ERD generators in one important way: it genuinely produces
// multi-page PDFs in normal use (one or more pages per entity's field table, continuing across page breaks),
// not just as a rare fallback. Spire's version handled the running footer by looping over pdf.Pages after
// the whole document was built (Pages is a random-access collection); twSharp/classic-iText writers only
// expose "the page currently being written" — once you move past a page there's no simple After Pages[i].text
// = Add to reach back into it. The idiomatic classic-iText fix (and what's used here) is
// twSharp.text.pdf.IPdfPageEvent / PdfPageEventHelper: TableFooterPageEvents below draws the footer once
// automatically on every page as it's finished (OnEndPage), so multi-page documents get a correct footer on
// every page without needing to revisit anything. The one piece Spire's after-the-fact loop could do that a
// live per-page event can't is know the *total* page count while still drawing page 1's footer (total pages
// isn't known until the whole document is finished). This uses the standard classic-iText answer: reserve a
// small blank PdfTemplate (a mutable placeholder XObject) in the "共 N 頁" slot on every page, then fill in
// the real total exactly once, in OnCloseDocument, after the last page number is known — since all pages
// reference the same template object, that one write updates every page's footer at once.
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
    /// ERD 生成器服務 - 表格檢視版本
    /// 以表格形式顯示每個實體，包含：欄位、類型、長度、必要性、說明
    /// </summary>
    /// <typeparam name="TDbContext">資料庫內容類型</typeparam>
    public class ErdGeneratorServiceTableView<TDbContext>
        where TDbContext : DbContext
    {
        private readonly TDbContext _dbContext;
        private readonly ILogger<ErdGeneratorServiceTableView<TDbContext>> _logger;
        private readonly IFontExtra _fontExtra = new FontExtra();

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

                BaseFont chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
                BaseFont englishFont = _fontExtra.GetBaseFont("Arial") ?? chineseFont;

                var model = GetDesignTimeModel();
                var entities = model.GetEntityTypes().ToList();
                string titleText = $"資料庫結構表 - {typeof(TDbContext).Name}";

                byte[] pdfBytes = DrawTableViewOnPdf(entities, titleText, chineseFont, englishFont);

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
                canvas.DrawString("❌ 表格檢視生成失敗", titleFont, 16, ErdPdfCanvas.Red, 50, y);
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
            int currentX = Padding;
            int currentY = Padding;
            int maxWidthInRow = 1200;
            int maxHeightInRow = 0;

            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                var properties = entityType.GetProperties().ToList();

                int tableHeight = HeaderHeight + (properties.Count + 1) * RowHeight + 10;

                if (currentX + TableWidth > maxWidthInRow && currentX > Padding)
                {
                    currentX = Padding;
                    currentY += maxHeightInRow + 50;
                    maxHeightInRow = 0;
                }

                layout[entityType.Name] = (currentX, currentY);

                maxHeightInRow = Math.Max(maxHeightInRow, tableHeight);

                currentX += TableWidth + 30;
            }

            return layout;
        }

        private string GenerateSvg(List<IEntityType> entityTypes, Dictionary<string, (int x, int y)> layout)
        {
            var sb = new StringBuilder();

            int maxX = Padding;
            int maxY = Padding;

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

            int startY = 80;
            maxY += startY;

            sb.AppendLine($@"<svg xmlns=""http://www.w3.org/2000/svg"" width=""{maxX}"" height=""{maxY}"" viewBox=""0 0 {maxX} {maxY}"">");

            sb.AppendLine(GetSvgStyles());

            string title = $"資料庫結構表 - {typeof(TDbContext).Name}";
            sb.AppendLine($@"<text x=""{maxX / 2}"" y=""30"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 20px; font-weight: bold; fill: #333;"">{System.Security.SecurityElement.Escape(title)}</text>");
            sb.AppendLine($@"<text x=""{maxX / 2}"" y=""55"" text-anchor=""middle"" style=""font-family: 'Microsoft JhengHei', Arial; font-size: 12px; fill: #666;"">📋 表格檢視 | 🔑 主鍵 | 🔗 外鍵</text>");

            foreach (var entityType in entityTypes.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entityType.Name, out var position))
                {
                    sb.AppendLine(GenerateTableForEntity(entityType, position.x, position.y + startY));
                }
            }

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

            int tableHeight = HeaderHeight + (properties.Count + 1) * RowHeight + 10;

            string entityShortName = GetEntityShortName(entityType.Name);
            string entityDisplayName = GetEntityDisplayName(entityType);
            string entityFullName = !string.IsNullOrEmpty(entityDisplayName)
                ? $"{entityShortName} ({entityDisplayName})"
                : entityShortName;

            sb.AppendLine($@"<g id=""table-{entityShortName}"" transform=""translate({x}, {y})"">");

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

        private byte[] DrawTableViewOnPdf(List<IEntityType> entities, string title, BaseFont chineseFont, BaseFont englishFont)
        {
            float pageWidth = 842; // A4 橫向
            float pageHeight = 595;
            float bottomMargin = 50;

            using MemoryStream ms = new MemoryStream();
            Document document = new Document(new Rectangle(pageWidth, pageHeight), 20, 20, 20, 20);
            PdfWriter writer = PdfWriter.GetInstance(document, ms);
            document.AddTitle($"資料庫結構表 - {typeof(TDbContext).Name}");
            document.AddAuthor("ERD Generator System");
            document.AddSubject("Database Structure Table View");
            document.AddCreator("ErdGeneratorServiceTableView<T>");

            // 見檔案開頭註解：以 IPdfPageEvent 在每頁結束時自動繪製頁尾（含「共 N 頁」佔位範本，收尾時填入實際頁數）。
            writer.PageEvent = new TableFooterPageEvents(typeof(TDbContext).Name, chineseFont, englishFont, pageWidth, pageHeight);

            document.Open();

            PdfContentByte cb = writer.DirectContent;
            ErdPdfCanvas canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);

            float currentY = 20;

            float titleWidth = canvas.MeasureWidth(title, chineseFont, 20);
            float titleX = (pageWidth - titleWidth) / 2;
            canvas.DrawString(title, chineseFont, 20, ErdPdfCanvas.DarkBlue, titleX, currentY);
            currentY += 35;

            string subtitle = $"📋 表格檢視 | 共 {entities.Count} 個實體 | 產生時間: {DateTime.Now:yyyy-MM-dd HH:mm}";
            float subtitleWidth = canvas.MeasureWidth(subtitle, chineseFont, 8);
            float subtitleX = (pageWidth - subtitleWidth) / 2;
            canvas.DrawString(subtitle, chineseFont, 8, ErdPdfCanvas.Gray, subtitleX, currentY);
            currentY += 25;

            canvas.DrawLine(new Color(180, 180, 180), 1, 20, currentY, pageWidth - 20, currentY);
            currentY += 20;

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                float availableHeight = pageHeight - currentY - bottomMargin;
                float titleAndHeaderHeight = 35 + 22;

                if (availableHeight < titleAndHeaderHeight + 22)
                {
                    document.NewPage();
                    currentY = 20;
                }

                currentY = DrawEntityTableWithPaging(document, canvas, entity, 20, currentY, chineseFont, englishFont, bottomMargin);

                currentY += 30;
            }

            document.Close();
            return ms.ToArray();
        }

        /// <summary>
        /// 繪製實體表格（支援跨頁）
        /// </summary>
        private float DrawEntityTableWithPaging(
            Document document,
            ErdPdfCanvas canvas,
            IEntityType entity,
            float x,
            float startY,
            BaseFont chineseFont,
            BaseFont englishFont,
            float bottomMargin)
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
            string entityDisplayName = GetEntityDisplayName(entity);
            string entityFullName = !string.IsNullOrEmpty(entityDisplayName)
                ? $"{entityName} ({entityDisplayName})"
                : entityName;

            canvas.FillRectangle(new Color(33, 150, 243), x, currentY, tableWidth, 35);
            canvas.DrawString(entityFullName, chineseFont, 12, ErdPdfCanvas.White, x + 10, currentY + 10);

            string entityCount = $"共 {properties.Count} 個欄位";
            canvas.DrawString(entityCount, chineseFont, 8, ErdPdfCanvas.White, x + tableWidth - 100, currentY + 12);

            float tableStartY = currentY;
            currentY += 35;

            DrawColumnHeaders(canvas, x, currentY, tableWidth, rowHeight, chineseFont, colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);
            currentY += rowHeight;

            int rowIndex = 0;
            int startRowIndex = 0;

            foreach (var property in properties)
            {
                if (currentY + rowHeight > canvas.PageHeight - bottomMargin)
                {
                    canvas.DrawLine(new Color(224, 224, 224), 0.5f, x, currentY, x + tableWidth, currentY);
                    canvas.StrokeRectangle(new Color(33, 150, 243), 2, x, tableStartY, tableWidth, currentY - tableStartY);

                    string continuationText = $"({entityName} 續...)";
                    canvas.DrawString(continuationText, chineseFont, 8, new Color(100, 100, 100), x + tableWidth - 100, currentY + 5);

                    document.NewPage();
                    currentY = 20;
                    tableStartY = currentY;

                    canvas.FillRectangle(new Color(33, 150, 243), x, currentY, tableWidth, 35);
                    canvas.DrawString($"{entityFullName} (續)", chineseFont, 12, ErdPdfCanvas.White, x + 10, currentY + 10);

                    string progressText = $"第 {startRowIndex + 1}-{rowIndex + 1} 列 / 共 {properties.Count} 列";
                    canvas.DrawString(progressText, chineseFont, 8, ErdPdfCanvas.White, x + tableWidth - 180, currentY + 12);

                    currentY += 35;

                    DrawColumnHeaders(canvas, x, currentY, tableWidth, rowHeight, chineseFont, colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth);
                    currentY += rowHeight;

                    startRowIndex = rowIndex;
                }

                DrawPropertyRow(canvas, property, x, currentY, tableWidth, rowHeight, rowIndex,
                    colFieldWidth, colTypeWidth, colLengthWidth, colRequiredWidth, chineseFont, englishFont);

                currentY += rowHeight;
                rowIndex++;
            }

            canvas.DrawLine(new Color(224, 224, 224), 0.5f, x, currentY, x + tableWidth, currentY);
            canvas.StrokeRectangle(new Color(33, 150, 243), 2, x, tableStartY, tableWidth, currentY - tableStartY);

            return currentY;
        }

        /// <summary>
        /// 繪製欄位標題行
        /// </summary>
        private void DrawColumnHeaders(
            ErdPdfCanvas canvas,
            float x,
            float y,
            float tableWidth,
            float rowHeight,
            BaseFont font,
            float colFieldWidth,
            float colTypeWidth,
            float colLengthWidth,
            float colRequiredWidth)
        {
            canvas.FillRectangle(new Color(227, 242, 253), x, y, tableWidth, rowHeight);

            Color headerColor = new Color(21, 101, 192);

            float colX = x + 8;
            canvas.DrawString("欄位名稱", font, 9, headerColor, colX, y + 6);

            colX += colFieldWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("類型", font, 9, headerColor, colX, y + 6);

            colX += colTypeWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("長度", font, 9, headerColor, colX, y + 6);

            colX += colLengthWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("必要性", font, 9, headerColor, colX, y + 6);

            colX += colRequiredWidth;
            canvas.DrawLine(new Color(187, 222, 251), 1, colX, y, colX, y + rowHeight);

            colX += 8;
            canvas.DrawString("說明", font, 9, headerColor, colX, y + 6);
        }

        /// <summary>
        /// 繪製單一屬性行
        /// </summary>
        private void DrawPropertyRow(
            ErdPdfCanvas canvas,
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
            BaseFont chineseFont,
            BaseFont englishFont)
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

            string fieldName = property.Name;
            canvas.DrawString(fieldIcon + fieldName, englishFont, 8, textColor, colX, y + 6);

            colX += colFieldWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            string typeName = GetTypeName(property.ClrType);
            canvas.DrawString(typeName, englishFont, 8, ErdPdfCanvas.Black, colX, y + 6);

            colX += colTypeWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            string length = GetMaxLength(property);
            canvas.DrawString(length, englishFont, 8, ErdPdfCanvas.Black, colX, y + 6);

            colX += colLengthWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            string required = property.IsNullable ? "可空" : "必填";
            if (property.IsPrimaryKey())
                required = "主鍵";
            else if (property.IsForeignKey())
                required = "外鍵";

            canvas.DrawString(required, chineseFont, 8, ErdPdfCanvas.Black, colX, y + 6);

            colX += colRequiredWidth;
            canvas.DrawLine(new Color(224, 224, 224), 0.5f, colX, y, colX, y + rowHeight);

            colX += 8;
            string description = GetDisplayName(property);
            if (string.IsNullOrEmpty(description))
                description = "-";

            canvas.DrawString(description, chineseFont, 8, ErdPdfCanvas.Black, colX, y + 6);

            canvas.DrawLine(new Color(224, 224, 224), 0.5f, x, y, x + tableWidth, y);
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
        /// 每頁結束時自動繪製頁尾（資料庫名稱／頁碼／時間），並用一個共用的 PdfTemplate 佔位「共 N 頁」，
        /// 在文件關閉時（此時才知道總頁數）一次性填入實際總頁數，讓所有頁面的頁尾同時更新。見檔案開頭註解。
        /// </summary>
        private sealed class TableFooterPageEvents : PdfPageEventHelper
        {
            private const float TotalTemplateWidth = 32f;
            private const float TotalTemplateHeight = 12f;

            private readonly string _dbName;
            private readonly BaseFont _chineseFont;
            private readonly BaseFont _englishFont;
            private readonly float _pageWidth;
            private readonly float _pageHeight;
            private PdfTemplate _totalPagesTemplate;

            public TableFooterPageEvents(string dbName, BaseFont chineseFont, BaseFont englishFont, float pageWidth, float pageHeight)
            {
                _dbName = dbName;
                _chineseFont = chineseFont;
                _englishFont = englishFont;
                _pageWidth = pageWidth;
                _pageHeight = pageHeight;
            }

            public override void OnOpenDocument(PdfWriter writer, Document document)
            {
                _totalPagesTemplate = writer.DirectContent.CreateTemplate(TotalTemplateWidth, TotalTemplateHeight);
            }

            public override void OnEndPage(PdfWriter writer, Document document)
            {
                PdfContentByte cb = writer.DirectContent;
                ErdPdfCanvas canvas = new ErdPdfCanvas(cb, _pageWidth, _pageHeight);
                float footerY = _pageHeight - 15;

                string dbText = $"資料庫: {_dbName}";
                canvas.DrawString(dbText, _chineseFont, 9, ErdPdfCanvas.Gray, 20, footerY);

                string prefix = $"第 {writer.PageNumber} 頁 / 共 ";
                float prefixWidth = canvas.MeasureWidth(prefix, _chineseFont, 9);
                string suffix = " 頁";
                float suffixWidth = canvas.MeasureWidth(suffix, _chineseFont, 9);
                float totalBlockWidth = prefixWidth + TotalTemplateWidth + suffixWidth;
                float startX = (_pageWidth - totalBlockWidth) / 2;

                canvas.DrawString(prefix, _chineseFont, 9, ErdPdfCanvas.Gray, startX, footerY);
                cb.AddTemplate(_totalPagesTemplate, startX + prefixWidth, canvas.FlipY(footerY) - 2);
                canvas.DrawString(suffix, _chineseFont, 9, ErdPdfCanvas.Gray, startX + prefixWidth + TotalTemplateWidth, footerY);

                string dateText = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                float dateWidth = canvas.MeasureWidth(dateText, _englishFont, 9);
                canvas.DrawString(dateText, _englishFont, 9, ErdPdfCanvas.Gray, _pageWidth - dateWidth - 20, footerY);
            }

            public override void OnCloseDocument(PdfWriter writer, Document document)
            {
                // OnCloseDocument fires with PageNumber == last real page + 1 (per IPdfPageEvent's own doc comment).
                int totalPages = Math.Max(1, writer.PageNumber - 1);

                _totalPagesTemplate.SetColorFill(ErdPdfCanvas.Gray);
                _totalPagesTemplate.BeginText();
                _totalPagesTemplate.SetFontAndSize(_chineseFont, 9);
                _totalPagesTemplate.SetTextMatrix(0, 2);
                _totalPagesTemplate.ShowText(totalPages.ToString());
                _totalPagesTemplate.EndText();
            }
        }
    }
}
