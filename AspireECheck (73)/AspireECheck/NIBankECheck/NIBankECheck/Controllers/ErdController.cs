using Microsoft.AspNetCore.Mvc;
using NIBankECheck.Services;
using NIECheck.Services;
using NIECheckCommon.Pdf;
using NIGateV3._1.Identity;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// ERD (實體關聯圖) Controller
    /// 提供資料庫結構視覺化功能，支援進站/出站資料庫及 PDF/SVG 輸出
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class ErdController : ControllerBase
    {
        private readonly ErdGeneratorService _erdGenerator;
        private readonly ILogger<ErdController> _logger;

        //public ErdController(ErdGeneratorService erdGenerator, ILogger<ErdController> logger)
        //{
        //    _erdGenerator = erdGenerator;
        //    _logger = logger;
        //}

        private readonly ErdGeneratorServiceSingle<Identity_DbContext> _erdGeneratorSimple;
        private readonly ErdGeneratorServiceSingleEnhanced<Identity_DbContext> _erdGeneratorSingleEnhanced;
        private readonly ErdGeneratorServiceTableView<Identity_DbContext> _tableViewGenerator;
        private readonly ErdGeneratorServiceCombined<Identity_DbContext> _combinedGenerator;

        private readonly ErdGeneratorServiceSingle<Identity_DbContextOut> _erdGeneratorSimpleOut;
        private readonly ErdGeneratorServiceSingleEnhanced<Identity_DbContextOut> _erdGeneratorSingleEnhancedOut;
        private readonly ErdGeneratorServiceTableView<Identity_DbContextOut> _tableViewGeneratorOut;
        private readonly ErdGeneratorServiceCombined<Identity_DbContextOut> _combinedGeneratorOut;

        public ErdController(ErdGeneratorService erdGenerator,
        ErdGeneratorServiceSingle<Identity_DbContext> erdGeneratorSimple,
        ErdGeneratorServiceSingleEnhanced<Identity_DbContext> erdGeneratorSingleEnhanced,
        ErdGeneratorServiceCombined<Identity_DbContext> combinedGenerator,
        ErdGeneratorServiceTableView<Identity_DbContext> tableViewGenerator,

        ErdGeneratorServiceSingle<Identity_DbContextOut> erdGeneratorSimpleOut,
        ErdGeneratorServiceSingleEnhanced<Identity_DbContextOut> erdGeneratorSingleEnhancedOut,
        ErdGeneratorServiceCombined<Identity_DbContextOut> combinedGeneratorOut,
        ErdGeneratorServiceTableView<Identity_DbContextOut> tableViewGeneratorOut,
        ILogger<ErdController> logger)
        {
            _erdGenerator = erdGenerator;
            _erdGeneratorSimple = erdGeneratorSimple;
            _erdGeneratorSingleEnhanced = erdGeneratorSingleEnhanced;
            _tableViewGenerator = tableViewGenerator;
            _combinedGenerator = combinedGenerator;

            _erdGeneratorSimpleOut = erdGeneratorSimpleOut;
            _erdGeneratorSingleEnhancedOut = erdGeneratorSingleEnhancedOut;
            _tableViewGeneratorOut = tableViewGeneratorOut;
            _combinedGeneratorOut = combinedGeneratorOut;
            _logger = logger;
        }

        /// <summary>
        /// 下載 ERD SVG 檔案
        /// </summary>
        /// <param name="db">資料庫名稱：In（進站）、Out（出站）或 Combined（合併）</param>
        /// <returns>SVG 檔案</returns>
        [HttpGet("download-svg")]
        [Produces("image/svg+xml")]
        public IActionResult DownloadErdSvg([FromQuery] string db = "In", CancellationToken ct = default)
        {
            try
            {
                _logger.LogInformation("開始生成 {Db} 資料庫 ERD SVG", db);

                string svgContent = db.ToLower() == "combined" 
                    ? _erdGenerator.GenerateCombinedErdSvg() 
                    : _erdGenerator.GenerateErdSvg(db);

                var svgBytes = System.Text.Encoding.UTF8.GetBytes(svgContent);
                var fileName = $"NIBankECheck-ERD-{db}-{DateTime.Now:yyyyMMdd-HHmmss}.svg";

                _logger.LogInformation("成功生成 ERD SVG，大小: {Size} bytes", svgBytes.Length);

                return File(svgBytes, "image/svg+xml", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD SVG 時發生錯誤");
                return StatusCode(500, new
                {
                    error = "生成 ERD 失敗",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// 下載 ERD PDF 檔案
        /// </summary>
        /// <param name="db">資料庫名稱：In（進站）、Out（出站）或 Combined（合併）</param>
        /// <returns>PDF 檔案</returns>
        [HttpGet("download-pdf")]
        [Produces("application/pdf")]
        public IActionResult DownloadErdPdf([FromQuery] string db = "In", CancellationToken ct = default)
        {
            try
            {
                _logger.LogInformation("開始生成 {Db} 資料庫 ERD PDF", db);

                var pdfBytes = _erdGenerator.GenerateErdPdf(db);
                var fileName = $"NIBankECheck-ERD-{db}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf";

                _logger.LogInformation("成功生成 ERD PDF，大小: {Size} bytes", pdfBytes.Length);

                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD PDF 時發生錯誤");
                return StatusCode(500, new
                {
                    error = "生成 ERD PDF 失敗",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// 在瀏覽器中預覽 ERD
        /// </summary>
        /// <param name="db">資料庫名稱：In（進站）、Out（出站）或 Combined（合併）</param>
        /// <returns>HTML 頁面，內嵌 SVG</returns>
        [HttpGet("preview")]
        [Produces("text/html")]
        public IActionResult PreviewErd([FromQuery] string db = "In", CancellationToken ct = default)
        {
            try
            {
                string svgContent = db.ToLower() == "combined" 
                    ? _erdGenerator.GenerateCombinedErdSvg() 
                    : _erdGenerator.GenerateErdSvg(db);

                string dbTitle = db.ToLower() switch
                {
                    "combined" => "合併（進站 + 出站）",
                    "out" => "出站資料庫",
                    _ => "進站資料庫"
                };

                var html = $@"
<!DOCTYPE html>
<html lang=""zh-TW"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>NIBankECheck ERD 預覽 - {dbTitle}</title>
    <style>
        body {{
            font-family: 'Microsoft JhengHei', Arial, sans-serif;
            margin: 0;
            padding: 20px;
            background-color: #f5f5f5;
        }}
        .container {{
            background-color: white;
            border-radius: 8px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
            padding: 20px;
            overflow: auto;
        }}
        h1 {{
            color: #333;
            margin-top: 0;
        }}
        .toolbar {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-radius: 4px;
            display: flex;
            gap: 15px;
            flex-wrap: wrap;
        }}
        .toolbar a {{
            padding: 10px 20px;
            background-color: #4CAF50;
            color: white;
            text-decoration: none;
            border-radius: 4px;
            transition: background-color 0.3s;
        }}
        .toolbar a:hover {{
            background-color: #45a049;
        }}
        .toolbar a.pdf {{
            background-color: #FF5722;
        }}
        .toolbar a.pdf:hover {{
            background-color: #E64A19;
        }}
        .legend {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-left: 4px solid #4682b4;
        }}
        .legend-item {{
            display: inline-block;
            margin-right: 20px;
            font-size: 14px;
        }}
        .svg-container {{
            border: 1px solid #ddd;
            border-radius: 4px;
            overflow: auto;
            background-color: white;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>📊 NIBankECheck 資料庫實體關聯圖 (ERD) - {dbTitle}</h1>
        
        <div class=""toolbar"">
            <a href=""/api/erd/preview?db=In"">📥 進站資料庫</a>
            <a href=""/api/erd/preview?db=Out"">📤 出站資料庫</a>
            <a href=""/api/erd/preview?db=Combined"">🔗 合併顯示</a>
            <a href=""/api/erd/download-svg?db={db}"">💾 下載 SVG</a>
            <a href=""/api/erd/download-pdf?db={db}"" class=""pdf"">📄 下載 PDF</a>
        </div>

        <div class=""legend"">
            <div class=""legend-item""><strong>🔑</strong> 主鍵 (Primary Key)</div>
            <div class=""legend-item""><strong>🔗</strong> 外鍵 (Foreign Key)</div>
            <div class=""legend-item""><strong>○</strong> 一般欄位</div>
            <div class=""legend-item""><strong>*</strong> 必填欄位</div>
        </div>

        <div class=""svg-container"">
            {svgContent}
        </div>
    </div>
</body>
</html>";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "預覽 ERD 時發生錯誤");
                return Content($"<h1>錯誤</h1><p>{ex.Message}</p>", "text/html");
            }
        }

        /// <summary>
        /// 在瀏覽器中預覽 表格視圖InGoing
        /// </summary>
        /// <returns>HTML 頁面，內嵌 SVG</returns>
        [HttpGet("table-view-html-in")]
        [Produces("text/html")]
        public IActionResult PreviewTableViewHTMLIn(CancellationToken ct = default)
        {
            try
            {
                //string svgContent = db.ToLower() == "combined"
                //    ? _erdGenerator.GenerateCombinedErdSvg()
                //    : _erdGenerator.GenerateErdSvg(db);

                string svgContent = _tableViewGenerator.GenerateTableViewSvg();

                //string dbTitle = db.ToLower() switch
                //{
                //    "combined" => "合併（進站 + 出站）",
                //    "out" => "出站資料庫",
                //    _ => "進站資料庫"
                //};

                string dbTitle = "資料庫";
                string db = "資料庫";

                var html = $@"
<!DOCTYPE html>
<html lang=""zh-TW"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>NIECheck ERD 預覽 - {dbTitle}</title>
    <style>
        body {{
            font-family: 'Microsoft JhengHei', Arial, sans-serif;
            margin: 0;
            padding: 20px;
            background-color: #f5f5f5;
        }}
        .container {{
            background-color: white;
            border-radius: 8px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
            padding: 20px;
            overflow: auto;
        }}
        h1 {{
            color: #333;
            margin-top: 0;
        }}
        .toolbar {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-radius: 4px;
            display: flex;
            gap: 15px;
            flex-wrap: wrap;
        }}
        .toolbar a {{
            padding: 10px 20px;
            background-color: #4CAF50;
            color: white;
            text-decoration: none;
            border-radius: 4px;
            transition: background-color 0.3s;
        }}
        .toolbar a:hover {{
            background-color: #45a049;
        }}
        .toolbar a.pdf {{
            background-color: #FF5722;
        }}
        .toolbar a.pdf:hover {{
            background-color: #E64A19;
        }}
        .legend {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-left: 4px solid #4682b4;
        }}
        .legend-item {{
            display: inline-block;
            margin-right: 20px;
            font-size: 14px;
        }}
        .svg-container {{
            border: 1px solid #ddd;
            border-radius: 4px;
            overflow: auto;
            background-color: white;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>📊 NIECheck 資料庫實體關聯圖 (ERD) - {dbTitle}</h1>
        
        <div class=""legend"">
            <div class=""legend-item""><strong>🔑</strong> 主鍵 (Primary Key)</div>
            <div class=""legend-item""><strong>🔗</strong> 外鍵 (Foreign Key)</div>
            <div class=""legend-item""><strong>○</strong> 一般欄位</div>
            <div class=""legend-item""><strong>*</strong> 必填欄位</div>
        </div>

        <div class=""svg-container"">
            {svgContent}
        </div>
    </div>
</body>
</html>";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "預覽 ERD 時發生錯誤");
                return Content($"<h1>錯誤</h1><p>{ex.Message}</p>", "text/html");
            }
        }
        /// <summary>
        /// 在瀏覽器中預覽 表格視圖OutGoing
        /// </summary>
        /// <returns>HTML 頁面，內嵌 SVG</returns>
        [HttpGet("table-view-html-out")]
        [Produces("text/html")]
        public IActionResult PreviewTableViewHTMLOut(CancellationToken ct = default)
        {
            try
            {
                //string svgContent = db.ToLower() == "combined"
                //    ? _erdGenerator.GenerateCombinedErdSvg()
                //    : _erdGenerator.GenerateErdSvg(db);

                string svgContent = _tableViewGeneratorOut.GenerateTableViewSvg();

                //string dbTitle = db.ToLower() switch
                //{
                //    "combined" => "合併（進站 + 出站）",
                //    "out" => "出站資料庫",
                //    _ => "進站資料庫"
                //};

                string dbTitle = "資料庫";
                string db = "資料庫";

                var html = $@"
<!DOCTYPE html>
<html lang=""zh-TW"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>NIECheck ERD 預覽 - {dbTitle}</title>
    <style>
        body {{
            font-family: 'Microsoft JhengHei', Arial, sans-serif;
            margin: 0;
            padding: 20px;
            background-color: #f5f5f5;
        }}
        .container {{
            background-color: white;
            border-radius: 8px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
            padding: 20px;
            overflow: auto;
        }}
        h1 {{
            color: #333;
            margin-top: 0;
        }}
        .toolbar {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-radius: 4px;
            display: flex;
            gap: 15px;
            flex-wrap: wrap;
        }}
        .toolbar a {{
            padding: 10px 20px;
            background-color: #4CAF50;
            color: white;
            text-decoration: none;
            border-radius: 4px;
            transition: background-color 0.3s;
        }}
        .toolbar a:hover {{
            background-color: #45a049;
        }}
        .toolbar a.pdf {{
            background-color: #FF5722;
        }}
        .toolbar a.pdf:hover {{
            background-color: #E64A19;
        }}
        .legend {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-left: 4px solid #4682b4;
        }}
        .legend-item {{
            display: inline-block;
            margin-right: 20px;
            font-size: 14px;
        }}
        .svg-container {{
            border: 1px solid #ddd;
            border-radius: 4px;
            overflow: auto;
            background-color: white;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>📊 NIECheck 資料庫實體關聯圖 (ERD) - {dbTitle}</h1>
        
        <div class=""legend"">
            <div class=""legend-item""><strong>🔑</strong> 主鍵 (Primary Key)</div>
            <div class=""legend-item""><strong>🔗</strong> 外鍵 (Foreign Key)</div>
            <div class=""legend-item""><strong>○</strong> 一般欄位</div>
            <div class=""legend-item""><strong>*</strong> 必填欄位</div>
        </div>

        <div class=""svg-container"">
            {svgContent}
        </div>
    </div>
</body>
</html>";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "預覽 ERD 時發生錯誤");
                return Content($"<h1>錯誤</h1><p>{ex.Message}</p>", "text/html");
            }
        }

        /// <summary>
        /// 透過 HTTP 回應傳回表示組合視圖的HTML-SVG 映像。InGoing
        /// </summary>
        /// <returns>HTML 頁面，內嵌 SVG</returns>
        [HttpGet("combined-svg-html-in")]
        [Produces("text/html")]
        public IActionResult PreviewCombinedViewHTMLIn(CancellationToken ct = default)
        {
            try
            {
                //string svgContent = db.ToLower() == "combined"
                //    ? _erdGenerator.GenerateCombinedErdSvg()
                //    : _erdGenerator.GenerateErdSvg(db);

                string svgContent = _combinedGenerator.GenerateCombinedViewSvg();

                //string dbTitle = db.ToLower() switch
                //{
                //    "combined" => "合併（進站 + 出站）",
                //    "out" => "出站資料庫",
                //    _ => "進站資料庫"
                //};

                string dbTitle = "資料庫InGoing";
                string db = "資料庫InGoing";

                var html = $@"
<!DOCTYPE html>
<html lang=""zh-TW"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>NIBankECheck ERD 預覽 - {dbTitle}</title>
    <style>
        body {{
            font-family: 'Microsoft JhengHei', Arial, sans-serif;
            margin: 0;
            padding: 20px;
            background-color: #f5f5f5;
        }}
        .container {{
            background-color: white;
            border-radius: 8px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
            padding: 20px;
            overflow: auto;
        }}
        h1 {{
            color: #333;
            margin-top: 0;
        }}
        .toolbar {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-radius: 4px;
            display: flex;
            gap: 15px;
            flex-wrap: wrap;
        }}
        .toolbar a {{
            padding: 10px 20px;
            background-color: #4CAF50;
            color: white;
            text-decoration: none;
            border-radius: 4px;
            transition: background-color 0.3s;
        }}
        .toolbar a:hover {{
            background-color: #45a049;
        }}
        .toolbar a.pdf {{
            background-color: #FF5722;
        }}
        .toolbar a.pdf:hover {{
            background-color: #E64A19;
        }}
        .legend {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-left: 4px solid #4682b4;
        }}
        .legend-item {{
            display: inline-block;
            margin-right: 20px;
            font-size: 14px;
        }}
        .svg-container {{
            border: 1px solid #ddd;
            border-radius: 4px;
            overflow: auto;
            background-color: white;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>📊 NIBankECheck 資料庫實體關聯圖 (ERD) - {dbTitle}</h1>
        
        <div class=""legend"">
            <div class=""legend-item""><strong>🔑</strong> 主鍵 (Primary Key)</div>
            <div class=""legend-item""><strong>🔗</strong> 外鍵 (Foreign Key)</div>
            <div class=""legend-item""><strong>○</strong> 一般欄位</div>
            <div class=""legend-item""><strong>*</strong> 必填欄位</div>
        </div>

        <div class=""svg-container"">
            {svgContent}
        </div>
    </div>
</body>
</html>";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "預覽 ERD 時發生錯誤");
                return Content($"<h1>錯誤</h1><p>{ex.Message}</p>", "text/html");
            }
        }


        /// <summary>
        /// 透過 HTTP 回應傳回表示組合視圖的HTML-SVG 映像。OutGoing
        /// </summary>
        /// <returns>HTML 頁面，內嵌 SVG</returns>
        [HttpGet("combined-svg-html-out")]
        [Produces("text/html")]
        public IActionResult PreviewCombinedViewHTMLOut(CancellationToken ct = default)
        {
            try
            {
                //string svgContent = db.ToLower() == "combined"
                //    ? _erdGenerator.GenerateCombinedErdSvg()
                //    : _erdGenerator.GenerateErdSvg(db);

                string svgContent = _combinedGeneratorOut.GenerateCombinedViewSvg();

                //string dbTitle = db.ToLower() switch
                //{
                //    "combined" => "合併（進站 + 出站）",
                //    "out" => "出站資料庫",
                //    _ => "進站資料庫"
                //};

                string dbTitle = "資料庫OutGoing";
                string db = "資料庫OutGoing";

                var html = $@"
<!DOCTYPE html>
<html lang=""zh-TW"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>NIBankECheck ERD 預覽 - {dbTitle}</title>
    <style>
        body {{
            font-family: 'Microsoft JhengHei', Arial, sans-serif;
            margin: 0;
            padding: 20px;
            background-color: #f5f5f5;
        }}
        .container {{
            background-color: white;
            border-radius: 8px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
            padding: 20px;
            overflow: auto;
        }}
        h1 {{
            color: #333;
            margin-top: 0;
        }}
        .toolbar {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-radius: 4px;
            display: flex;
            gap: 15px;
            flex-wrap: wrap;
        }}
        .toolbar a {{
            padding: 10px 20px;
            background-color: #4CAF50;
            color: white;
            text-decoration: none;
            border-radius: 4px;
            transition: background-color 0.3s;
        }}
        .toolbar a:hover {{
            background-color: #45a049;
        }}
        .toolbar a.pdf {{
            background-color: #FF5722;
        }}
        .toolbar a.pdf:hover {{
            background-color: #E64A19;
        }}
        .legend {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-left: 4px solid #4682b4;
        }}
        .legend-item {{
            display: inline-block;
            margin-right: 20px;
            font-size: 14px;
        }}
        .svg-container {{
            border: 1px solid #ddd;
            border-radius: 4px;
            overflow: auto;
            background-color: white;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>📊 NIBankECheck 資料庫實體關聯圖 (ERD) - {dbTitle}</h1>
        
        <div class=""legend"">
            <div class=""legend-item""><strong>🔑</strong> 主鍵 (Primary Key)</div>
            <div class=""legend-item""><strong>🔗</strong> 外鍵 (Foreign Key)</div>
            <div class=""legend-item""><strong>○</strong> 一般欄位</div>
            <div class=""legend-item""><strong>*</strong> 必填欄位</div>
        </div>

        <div class=""svg-container"">
            {svgContent}
        </div>
    </div>
</body>
</html>";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "預覽 ERD 時發生錯誤");
                return Content($"<h1>錯誤</h1><p>{ex.Message}</p>", "text/html");
            }
        }




        /// <summary>
        /// 下載 ERD PDF 檔案with enhancements
        /// </summary>
        /// <returns>PDF 檔案</returns>
        [HttpGet("download-pdf-simple-enhanced-in")]
        [Produces("application/pdf")]
        public IActionResult DownloadErdPdfSimpleEnhanced(CancellationToken ct = default)
        {
            try
            {
                _logger.LogInformation("開始生成 資料庫 ERD PDF");

                var pdfBytes = _erdGeneratorSingleEnhanced.GenerateErdPdf();
                var fileName = $"NIBankECheck-InGoing-ERD-{DateTime.Now:yyyyMMdd-HHmmss}.pdf";

                _logger.LogInformation("成功生成 ERD PDF，大小: {Size} bytes", pdfBytes.Length);

                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD PDF 時發生錯誤");
                return StatusCode(500, new
                {
                    error = "生成 ERD PDF 失敗",
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// 下載 ERD PDF 檔案with enhancements
        /// </summary>
        /// <returns>PDF 檔案</returns>
        [HttpGet("download-pdf-simple-enhanced-out")]
        [Produces("application/pdf")]
        public IActionResult DownloadErdPdfSimpleEnhancedOut(CancellationToken ct = default)
        {
            try
            {
                _logger.LogInformation("開始生成 資料庫 ERD PDF");

                var pdfBytes = _erdGeneratorSingleEnhancedOut.GenerateErdPdf();
                var fileName = $"NIBankECheck-OutGoing-ERD-{DateTime.Now:yyyyMMdd-HHmmss}.pdf";

                _logger.LogInformation("成功生成 ERD PDF，大小: {Size} bytes", pdfBytes.Length);

                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成 ERD PDF 時發生錯誤");
                return StatusCode(500, new
                {
                    error = "生成 ERD PDF 失敗",
                    message = ex.Message
                });
            }
        }
        /// <summary>
        /// 產生並傳回一個包含完整資料庫文件的組合 PDF 文檔，作為
        /// 可下載檔案。
        /// </summary>
        /// <remarks>The response includes headers to prompt file download with a filename containing the
        /// current date. The PDF content is generated by the underlying documentation generator service. The method logs
        /// errors and returns detailed error information in the response body if PDF generation fails.</remarks>
        /// <returns>An <see cref="IActionResult"/> that, on success, contains the generated PDF file with appropriate headers for
        /// download. Returns a 400 Bad Request if PDF generation fails or produces no content, or a 500 Internal Server
        /// Error if an unexpected error occurs.</returns>
        [HttpGet("combined-pdf")]
        public IActionResult GetCombinedPdf(CancellationToken ct = default)
        {
            try
            {
                var pdf = _combinedGenerator.GenerateCombinedViewPdf();

                if (pdf == null || pdf.Length == 0)
                {
                    return BadRequest("PDF generation returned empty result");
                }

                // ✅ Add explicit headers
                Response.Headers.Add("Content-Disposition", $"attachment; filename=\"NIBankECheck-Database-Complete-{DateTime.Now:yyyyMMdd}.pdf\"");
                Response.Headers.Add("Content-Length", pdf.Length.ToString());
                Response.Headers.Add("Cache-Control", "no-cache, no-store, must-revalidate");

                return File(pdf, "application/pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PDF generation failed");
                return StatusCode(500, new { error = ex.Message, details = ex.StackTrace });
            }
        }



    }




}