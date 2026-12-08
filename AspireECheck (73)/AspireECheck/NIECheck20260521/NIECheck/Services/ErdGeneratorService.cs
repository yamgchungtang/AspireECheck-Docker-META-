using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Reflection;
using NIGateV3._1.Identity;
using Microsoft.EntityFrameworkCore.Metadata;
using Spire.Pdf;
using Spire.Pdf.Graphics;
using System.Drawing;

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

                // 創建 PDF 文件
                PdfDocument pdf = new PdfDocument();
                
                // 設定文件資訊
                pdf.DocumentInformation.Title = $"NIECheck ERD - {dbName}";
                pdf.DocumentInformation.Author = "NIECheck System";
                pdf.DocumentInformation.Subject = "Database Entity Relationship Diagram";
                pdf.DocumentInformation.Creator = "ErdGeneratorService";

                // ✅ 正確載入字型
                string fontPath = GetChineseFontPath();
                PdfTrueTypeFont chineseTitleFont, chineseHeaderFont, chineseBodyFont, chineseSmallFont;
                PdfTrueTypeFont englishTitleFont, englishHeaderFont, englishBodyFont, englishSmallFont;
                
                if (!string.IsNullOrEmpty(fontPath) && File.Exists(fontPath))
                {
                    // ✅ 使用 TTF 文件 - 正確的構造函數
                    chineseTitleFont = new PdfTrueTypeFont(fontPath, 20f);
                    chineseHeaderFont = new PdfTrueTypeFont(fontPath, 14f);
                    chineseBodyFont = new PdfTrueTypeFont(fontPath, 10f);
                    chineseSmallFont = new PdfTrueTypeFont(fontPath, 9f);
                    
                    _logger.LogInformation("使用中文字型文件: {FontPath}", fontPath);
                }
                else
                {
                    // 使用系統字型
                    chineseTitleFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 20, FontStyle.Bold));
                    chineseHeaderFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 14, FontStyle.Bold));
                    chineseBodyFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 10, FontStyle.Regular));
                    chineseSmallFont = new PdfTrueTypeFont(new Font("Microsoft JhengHei", 9, FontStyle.Regular));
                    
                    _logger.LogInformation("使用系統中文字型");
                }
                
                // 英文字型
                englishTitleFont = new PdfTrueTypeFont(new Font("Arial", 20, FontStyle.Bold));
                englishHeaderFont = new PdfTrueTypeFont(new Font("Arial", 14, FontStyle.Bold));
                englishBodyFont = new PdfTrueTypeFont(new Font("Arial", 10, FontStyle.Regular));
                englishSmallFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));

                // 取得實體
                List<IEntityType> entities = new List<IEntityType>();
                string titleText = "";
                
                if (dbName.ToLower() == "combined")
                {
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

                // ✅ 直接在 PDF 上繪製 ERD
                DrawErdDirectlyOnPdf(pdf, entities, titleText, chineseTitleFont, chineseHeaderFont, 
                    chineseBodyFont, chineseSmallFont, englishBodyFont, englishSmallFont);

                // 添加頁尾
                AddPdfFooterDirect(pdf, dbName, chineseSmallFont, englishSmallFont);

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
                return GenerateErrorPdf(dbName, ex);
            }
        }

        /// <summary>
        /// 取得中文字型路徑
        /// </summary>
        private string GetChineseFontPath()
        {
            var fontFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            
            // 嘗試常見的中文字型
            string[] fontFiles = {
                "kaiu.ttf",       // 標楷體
                "mingliu.ttf",    // 細明體
                "msjh.ttc",       // 微軟正黑體
                "msyh.ttc",       // 微軟雅黑
                "simsun.ttc"      // 宋體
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
        /// 從 SVG 內容解析寬度和高度
        /// </summary>
        private (float width, float height) ParseSvgDimensions(string svgContent)
        {
            try
            {
                // 從 SVG 標籤中提取 width 和 height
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

            // 預設值
            return (800f, 600f);
        }

        /// <summary>
        /// 添加 SVG 資訊和實體列表（備用方案）
        /// </summary>
        private void AddSvgInfoAndEntityList(PdfPageBase page, string dbName, string svgContent, PdfTrueTypeFont chineseFont)
        {
            // ✅ 為中文和英文分別使用適當字型
            Font titleSystemFont = new Font("Microsoft JhengHei", 20, FontStyle.Bold);
            Font headerSystemFont = new Font("Microsoft JhengHei", 14, FontStyle.Bold);
            Font bodySystemFont = new Font("Microsoft JhengHei", 10, FontStyle.Regular);
            Font englishFont = new Font("Arial", 10, FontStyle.Regular);  // ✅ 英文使用 Arial
    
            PdfTrueTypeFont titleFont = new PdfTrueTypeFont(titleSystemFont);
            PdfTrueTypeFont headerFont = new PdfTrueTypeFont(headerSystemFont);
            PdfTrueTypeFont bodyFont = new PdfTrueTypeFont(bodySystemFont);
            PdfTrueTypeFont englishBodyFont = new PdfTrueTypeFont(englishFont);  // ✅ 英文字型

            float y = 30;

            // 標題
            string title = dbName.ToLower() switch
            {
                "combined" => "NIBankECheck 完整資料庫 ERD",
                "out" => "NIBankECheck 出站資料庫 ERD",
                _ => "NIBankECheck 進站資料庫 ERD"
            };

            page.Canvas.DrawString(title, titleFont, PdfBrushes.DarkBlue, new PointF(30, y));
            y += 40;

            // 說明（混合中英文）
            page.Canvas.DrawString("此文件包含資料庫實體關聯圖", bodyFont, PdfBrushes.Black, new PointF(30, y));
            y += 25;
            
            page.Canvas.DrawString("提示：", headerFont, PdfBrushes.DarkBlue, new PointF(30, y));
            y += 25;
            
            page.Canvas.DrawString("• 建議使用 SVG 版本以獲得最佳視覺化效果", bodyFont, PdfBrushes.Black, new PointF(40, y));
            y += 20;
            
            string svgLink = $"• 訪問 /api/erd/download-svg?db={dbName} 下載向量圖";
            page.Canvas.DrawString(svgLink, bodyFont, PdfBrushes.Black, new PointF(40, y));
            y += 20;
            
            string previewLink = $"• 訪問 /api/erd/preview?db={dbName} 在瀏覽器預覽";
            page.Canvas.DrawString(previewLink, bodyFont, PdfBrushes.Black, new PointF(40, y));
            y += 40;

            // 實體列表
            page.Canvas.DrawString("資料庫實體清單", headerFont, PdfBrushes.DarkBlue, new PointF(30, y));
            y += 30;

            // 取得實體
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

            // 繪製實體列表（兩欄）
            float columnX = 30;
            float columnWidth = (page.Canvas.ClientSize.Width - 90) / 2;
            int columnCount = 0;

            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                if (y > page.Canvas.ClientSize.Height - 60)
                {
                    page = page.Document.Pages.Add(new SizeF(page.Canvas.ClientSize.Width, page.Canvas.ClientSize.Height), new PdfMargins(30));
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

                // ✅ 實體名稱（可能包含英文）
                page.Canvas.DrawString($"• {entityName}", englishBodyFont, PdfBrushes.Black, new PointF(columnX, y));
                
                // ✅ 統計資訊（中文）
                string stats = $"  ({properties.Count()} 欄位, {pkCount} PK, {fkCount} FK)";
                page.Canvas.DrawString(stats, bodyFont, PdfBrushes.Gray, new PointF(columnX + 120, y));

                y += 25;
                columnCount++;
            }
        }

        /// <summary>
        /// 添加 PDF 頁尾（支援中文）
        /// </summary>
        private void AddPdfFooterWithFont(PdfDocument pdf, string dbName, PdfTrueTypeFont chineseFont)
        {
            try
            {
                // ✅ 修正：正確創建字型
                Font footerSystemFont = new Font("Microsoft JhengHei", 8, FontStyle.Regular);
                PdfTrueTypeFont footerFont = new PdfTrueTypeFont(footerSystemFont);

                for (int i = 0; i < pdf.Pages.Count; i++)
                {
                    var page = pdf.Pages[i];
                    float footerY = page.Canvas.ClientSize.Height - 20;

                    // 左側：資料庫名稱
                    string dbText = $"資料庫: {dbName}";
                    page.Canvas.DrawString(dbText, footerFont, PdfBrushes.Gray, new PointF(30, footerY));

                    // 中間：頁碼
                    string pageText = $"第 {i + 1} 頁 / 共 {pdf.Pages.Count} 頁";
                    var pageSize = footerFont.MeasureString(pageText);
                    page.Canvas.DrawString(pageText, footerFont, PdfBrushes.Gray,
                        new PointF((page.Canvas.ClientSize.Width - pageSize.Width) / 2, footerY));

                    // 右側：生成時間
                    string dateText = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    var dateSize = footerFont.MeasureString(dateText);
                    page.Canvas.DrawString(dateText, footerFont, PdfBrushes.Gray,
                        new PointF(page.Canvas.ClientSize.Width - dateSize.Width - 30, footerY));
                }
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
                PdfDocument errorPdf = new PdfDocument();
                PdfPageBase errorPage = errorPdf.Pages.Add();
                
                var titleFont = new PdfTrueTypeFont(new Font("Arial", 16, FontStyle.Bold));
                var bodyFont = new PdfTrueTypeFont(new Font("Arial", 10, FontStyle.Regular));
                
                float y = 50;
                
                errorPage.Canvas.DrawString("❌ ERD 生成失敗", titleFont, PdfBrushes.Red, 
                    new PointF(50, y));
                y += 40;
                
                string errorInfo = $"資料庫: {dbName}\n\n" +
                                  $"錯誤訊息:\n{ex.Message}\n\n" +
                                  $"錯誤類型: {ex.GetType().Name}\n\n" +
                                  $"時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n" +
                                  $"建議:\n" +
                                  $"1. 檢查資料庫連線是否正常\n" +
                                  $"2. 確認 DbContext 已正確設定\n" +
                                  $"3. 嘗試使用 SVG 格式: /api/erd/download-svg?db={dbName}";
        
                errorPage.Canvas.DrawString(errorInfo, bodyFont, PdfBrushes.Black, 
                    new RectangleF(50, y, 500, 600));
        
                using var ms = new MemoryStream();
                errorPdf.SaveToStream(ms);
                return ms.ToArray();
            }
            catch
            {
                // 如果連錯誤 PDF 都無法生成，返回空陣列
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

            // ✅ 修正：明確指定元組的命名欄位
            var adjustedOutLayout = outLayout.ToDictionary(
                kvp => kvp.Key,
                kvp => (x: kvp.Value.x + inMaxX + 50, y: kvp.Value.y)  // ✅ 添加 x: 和 y: 命名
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

        // 修正 CalculateLayout 方法的返回類型和內容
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

                layout[entityType.Name] = (x, y);  // ✅ 正確：元組有兩個命名元素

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
        /// 生成 PDF 格式的 ERD（使用 SVG 嵌入）
        /// </summary>
        /// <param name="dbName">資料庫名稱：In（進站）、Out（出站）或 Combined（合併）</param>
        public byte[] GenerateErdPdf00(string dbName = "In")
        {
            try
            {
                _logger.LogInformation("開始生成 {DbName} 資料庫 ERD PDF...", dbName);

                // 生成 SVG 內容
                string svgContent = dbName.ToLower() == "combined" 
                    ? GenerateCombinedErdSvg() 
                    : GenerateErdSvg(dbName);

                // 創建 PDF 文件
                PdfDocument pdf = new PdfDocument();
                
                // 設定文件資訊
                pdf.DocumentInformation.Title = $"NIBankECheck ERD - {dbName}";
                pdf.DocumentInformation.Author = "NIBankECheck System";
                pdf.DocumentInformation.Subject = "Database Entity Relationship Diagram";
                pdf.DocumentInformation.Creator = "ErdGeneratorService";

                // ✅ 正確載入中文字型
                string fontPath = GetChineseFontPath();
                PdfTrueTypeFont chineseFont;
                
                if (!string.IsNullOrEmpty(fontPath) && File.Exists(fontPath))
                {
                    chineseFont = new PdfTrueTypeFont(fontPath, 12f);
                }
                else
                {
                    // 使用 System.Drawing.Font 創建
                    Font systemFont = new Font("Microsoft JhengHei", 12, FontStyle.Regular);
                    chineseFont = new PdfTrueTypeFont(systemFont);
                }

                // 計算 SVG 尺寸
                var (svgWidth, svgHeight) = ParseSvgDimensions(svgContent);
                
                // 根據 SVG 大小決定頁面方向
                bool isLandscape = svgWidth > svgHeight;
                
                // 創建適當大小的頁面
                SizeF pageSize;
                if (svgWidth > 2000 || svgHeight > 2000)
                {
                    pageSize = isLandscape ? new SizeF(1684, 1190) : new SizeF(1190, 1684); // A2
                }
                else if (svgWidth > 1200 || svgHeight > 1200)
                {
                    pageSize = isLandscape ? new SizeF(1190, 842) : new SizeF(842, 1190); // A3
                }
                else
                {
                    pageSize = isLandscape ? new SizeF(842, 595) : new SizeF(595, 842); // A4
                }

                PdfPageBase page = pdf.Pages.Add(pageSize, new PdfMargins(20));

                // ✅ 使用 Spire.PDF 正確的 SVG 支援方式
                try
                {
                    // 將 SVG 寫入臨時文件
                    string tempSvgFile = Path.Combine(Path.GetTempPath(), $"erd_{Guid.NewGuid()}.svg");
                    File.WriteAllText(tempSvgFile, svgContent);

                    try
                    {
                        // ✅ 使用 PdfImage.FromSvg (Spire.PDF 的正確方法)
                        using (FileStream svgStream = new FileStream(tempSvgFile, FileMode.Open, FileAccess.Read))
                        {
                            PdfImage svgImage = PdfImage.FromStream(svgStream);
                            
                            // 計算縮放比例
                            float availableWidth = page.Canvas.ClientSize.Width - 40;
                            float availableHeight = page.Canvas.ClientSize.Height - 40;
                            float scaleX = availableWidth / svgWidth;
                            float scaleY = availableHeight / svgHeight;
                            float scale = Math.Min(scaleX, scaleY);

                            float drawWidth = svgWidth * scale;
                            float drawHeight = svgHeight * scale;
                            float x = (page.Canvas.ClientSize.Width - drawWidth) / 2;
                            float y = (page.Canvas.ClientSize.Height - drawHeight) / 2;

                            // 繪製 SVG 圖像
                            page.Canvas.DrawImage(svgImage, x, y, drawWidth, drawHeight);
                            
                            _logger.LogInformation("SVG 成功嵌入 PDF，縮放比例: {Scale:P0}", scale);
                        }
                    }
                    finally
                    {
                        // 清理臨時文件
                        if (File.Exists(tempSvgFile))
                        {
                            try { File.Delete(tempSvgFile); } catch { }
                        }
                    }
                }
                catch (Exception svgEx)
                {
                    _logger.LogWarning(svgEx, "嵌入 SVG 失敗，使用備用方法");
                    
                    // 備用方案：顯示實體列表
                    AddSvgInfoAndEntityList(page, dbName, svgContent, chineseFont);
                }

                // 添加頁尾
                AddPdfFooterWithFont(pdf, dbName, chineseFont);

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
                return GenerateErrorPdf(dbName, ex);
            }
        }

        /// <summary>
        /// 直接在 PDF 上繪製 ERD（類似 SVG 的視覺效果）
        /// </summary>
        private void DrawErdDirectlyOnPdf(PdfDocument pdf, List<IEntityType> entities, string title,
            PdfTrueTypeFont chineseTitleFont, PdfTrueTypeFont chineseHeaderFont,
            PdfTrueTypeFont chineseBodyFont, PdfTrueTypeFont chineseSmallFont,
            PdfTrueTypeFont englishBodyFont, PdfTrueTypeFont englishSmallFont)
        {
            // 計算佈局
            var layout = CalculateLayout(entities);
            
            // ✅ 修正：計算實際需要的畫布大小（不限制）
            int maxX = layout.Any() ? layout.Values.Max(v => v.x) + EntityWidth + Padding * 2 : 800;
            int maxY = layout.Any() ? layout.Values.Max(v => v.y) + 400 : 600;
            
            // ✅ 修正：根據實際內容大小創建頁面，使用更大的尺寸
            float headerFooterSpace = 150; // 標題和頁尾空間
            float pageWidth = maxX + 40;  // 不再限制最大寬度
            float pageHeight = maxY + headerFooterSpace;
            
            // 如果太大，分割成多頁（暫時先用一個大頁面）
            if (pageWidth > 3000) pageWidth = 3000; // 設定合理上限
            if (pageHeight > 3000) pageHeight = 3000;
            
            SizeF pageSize = new SizeF(pageWidth, pageHeight);
            PdfPageBase page = pdf.Pages.Add(pageSize, new PdfMargins(20));
            
            float startY = 20;
    
            // 繪製標題
            var titleSize = chineseTitleFont.MeasureString(title);
            float titleX = (page.Canvas.ClientSize.Width - titleSize.Width) / 2;
            page.Canvas.DrawString(title, chineseTitleFont, PdfBrushes.DarkBlue, new PointF(titleX, startY));
            startY += 40;
    
            // 繪製說明
            string info = $"共 {entities.Count} 個實體 | 產生時間: {DateTime.Now:yyyy-MM-dd HH:mm}";
            var infoSize = chineseSmallFont.MeasureString(info);
            float infoX = (page.Canvas.ClientSize.Width - infoSize.Width) / 2;
            page.Canvas.DrawString(info, chineseSmallFont, PdfBrushes.Gray, new PointF(infoX, startY));
            startY += 30;
    
            // 繪製分隔線
            page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(180, 180, 180), 1),
                new PointF(20, startY), new PointF(page.Canvas.ClientSize.Width - 20, startY));
            startY += 20;
    
            // ✅ 先繪製關聯線（在實體框下層）
            DrawRelationshipLines(page, entities, layout, (int)startY);
    
            // ✅ 再繪製所有實體（在關聯線上層）
            foreach (var entity in entities.OrderBy(e => e.Name))
            {
                if (layout.TryGetValue(entity.Name, out var position))
                {
                    DrawEntityBox(page, entity, position.x, position.y + (int)startY, 
                        englishBodyFont, englishSmallFont, chineseSmallFont);
                }
            }
            
        }

        /// <summary>
        /// 繪製單個實體框（類似 SVG 的樣式）
        /// </summary>
        private void DrawEntityBox(PdfPageBase page, IEntityType entity, int x, int y,
            PdfTrueTypeFont englishBodyFont, PdfTrueTypeFont englishSmallFont, PdfTrueTypeFont chineseSmallFont)
        {
            var properties = entity.GetProperties().ToList();
            int entityHeight = EntityHeaderHeight + Math.Min(properties.Count, 10) * PropertyHeight + 10;
            
            // 實體框背景
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(240, 248, 255)),
                new RectangleF(x, y, EntityWidth, entityHeight));
            
            // 實體框邊框
            page.Canvas.DrawRectangle(new PdfPen(new PdfRGBColor(70, 130, 180), 2),
                new RectangleF(x, y, EntityWidth, entityHeight));
            
            // 標題欄背景
            page.Canvas.DrawRectangle(new PdfSolidBrush(new PdfRGBColor(70, 130, 180)),
                new RectangleF(x, y, EntityWidth, EntityHeaderHeight));
            
            // 實體名稱
            string entityName = GetEntityShortName(entity.Name);
            var nameSize = englishBodyFont.MeasureString(entityName);
            float nameX = x + (EntityWidth - nameSize.Width) / 2;
            page.Canvas.DrawString(entityName, englishBodyFont, PdfBrushes.White,
                new PointF(nameX, y + 12));
    
            // 屬性列表（最多顯示 10 個）
            int currentY = y + EntityHeaderHeight + 5;
            int displayCount = 0;
    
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
                displayCount++;
            }
            
            // 如果屬性太多，顯示 "..."
            if (properties.Count > 10)
            {
                page.Canvas.DrawString($"... 及其他 {properties.Count - 10} 個欄位", chineseSmallFont,
                    PdfBrushes.Gray, new PointF(x + 5, currentY));
            }
        }

        /// <summary>
        /// 繪製關聯線（修正版本）
        /// </summary>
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
                        // ✅ 修正：計算實體中心點
                        int fromX = fromPos.x + EntityWidth / 2;
                        int fromY = fromPos.y + offsetY + EntityHeaderHeight;  // 從實體框底部出發
                        
                        int toX = toPos.x + EntityWidth / 2;
                        int toY = toPos.y + offsetY + EntityHeaderHeight;  // 到實體框底部
                        
                        // 繪製關聯線
                        page.Canvas.DrawLine(new PdfPen(new PdfRGBColor(100, 100, 100), 1.5f),
                            new PointF(fromX, fromY), new PointF(toX, toY));
                        
                        // 繪製箭頭
                        DrawArrow(page, fromX, fromY, toX, toY);
                        
                        // ✅ 添加關係標籤
                        int labelX = (fromX + toX) / 2;
                        int labelY = (fromY + toY) / 2 - 10;
                        string cardinality = fk.IsUnique ? "1:1" : "N:1";
                        
                        // 繪製標籤背景（白色，讓文字清晰）
                        var labelFont = new PdfTrueTypeFont(new Font("Arial", 9, FontStyle.Regular));
                        var labelSize = labelFont.MeasureString(cardinality);
                        page.Canvas.DrawRectangle(PdfBrushes.White, 
                            new RectangleF(labelX - labelSize.Width/2 - 2, labelY - 2, 
                                           labelSize.Width + 4, labelSize.Height + 4));
                        
                        page.Canvas.DrawString(cardinality, labelFont, 
                            new PdfSolidBrush(new PdfRGBColor(100, 100, 100)),
                            new PointF(labelX - labelSize.Width/2, labelY));
                    }
                }
            }
        }

        /// <summary>
        /// 繪製箭頭
        /// </summary>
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

        /// <summary>
        /// 添加 PDF 頁尾（直接版本）
        /// </summary>
        private void AddPdfFooterDirect(PdfDocument pdf, string dbName, 
            PdfTrueTypeFont chineseFont, PdfTrueTypeFont englishFont)
        {
            try
            {
                for (int i = 0; i < pdf.Pages.Count; i++)
                {
                    var page = pdf.Pages[i];
                    float footerY = page.Canvas.ClientSize.Height - 15;
                    
                    // 左側：資料庫名稱（中文）
                    string dbText = $"資料庫: {dbName}";
                    page.Canvas.DrawString(dbText, chineseFont, PdfBrushes.Gray, new PointF(20, footerY));
                    
                    // 中間：頁碼（中文）
                    string pageText = $"第 {i + 1} 頁 / 共 {pdf.Pages.Count} 頁";
                    var pageSize = chineseFont.MeasureString(pageText);
                    page.Canvas.DrawString(pageText, chineseFont, PdfBrushes.Gray,
                        new PointF((page.Canvas.ClientSize.Width - pageSize.Width) / 2, footerY));
                    
                    // 右側：時間（英文）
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
}