using Microsoft.AspNetCore.Mvc;
using NIBankECheck.Models;
using NIBankECheck.Services;
//using NIECheck.Models;
//using NIECheck.Services;
using NIECheckCommon.Pdf;
using NIECheckCommon.Services;
using System.Text;
using System.Text.Json;

namespace NIBankECheck.Controllers
{
    /// <summary>
    /// 文件產生 Controller
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentationController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;
        private readonly SwaggerPdfGenerator _pdfGenerator;
        private readonly SbomGenerator _sbomGenerator;
        private readonly SbomVulnerabilityScanner _vulnerabilityScanner;
        private readonly MethodFlowDiagramGenerator _methodFlowDiagramGenerator;
        private readonly ILogger<DocumentationController> _logger;

        /// <summary>
        /// 建構子
        /// </summary>
        /// <param name="pdfGenerator">PDF 產生器服務</param>
        /// <param name="sbomGenerator">SBOM (軟體物料清單) 產生器服務</param>
        /// <param name="vulnerabilityScanner">SBOM 弱點掃描服務 (OSV.dev)</param>
        /// <param name="methodFlowDiagramGenerator">方法流程圖 (控制流程 + 資料流程) 產生器服務</param>
        /// <param name="environment">主機環境資訊</param>
        /// <param name="logger">日誌記錄器</param>
        public DocumentationController(
            SwaggerPdfGenerator pdfGenerator,
            SbomGenerator sbomGenerator,
            SbomVulnerabilityScanner vulnerabilityScanner,
            MethodFlowDiagramGenerator methodFlowDiagramGenerator,
            IWebHostEnvironment environment,
            ILogger<DocumentationController> logger)
        {
            _environment = environment;
            _pdfGenerator = pdfGenerator;
            _sbomGenerator = sbomGenerator;
            _vulnerabilityScanner = vulnerabilityScanner;
            _methodFlowDiagramGenerator = methodFlowDiagramGenerator;
            _logger = logger;
        }

        /// <summary>
        /// 下載 API 文件 PDF
        /// </summary>
        /// <returns>PDF 檔案</returns>
        /// <response code="200">成功產生 PDF</response>
        /// <response code="500">產生 PDF 時發生錯誤</response>
        [HttpGet("download-pdf")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DownloadPdf(CancellationToken ct = default)
        {
            try
            {
                _logger.LogInformation("開始產生 API 文件 PDF");

                var swaggerUrl = $"{Request.Scheme}://{Request.Host}/swagger/v1/swagger.json";
                var pdfBytes = await _pdfGenerator.GenerateDetailedPdfAsync(swaggerUrl);

                _logger.LogInformation("成功產生 API 文件 PDF，大小: {Size} bytes", pdfBytes.Length);

                var fileName = $"NIBankECheck-API-Docs-{DateTime.Now:yyyyMMdd-HHmmss}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "產生 PDF 時發生錯誤");
                return StatusCode(500, new { error = "產生 PDF 失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 產生自訂範圍的 API 文件
        /// </summary>
        /// <param name="includeModels">是否包含資料模型</param>
        /// <returns>PDF 檔案</returns>
        /// <response code="200">成功產生 PDF</response>
        /// <response code="500">產生 PDF 時發生錯誤</response>
        [HttpGet("download-custom-pdf")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        private async Task<IActionResult> DownloadCustomPdf([FromQuery] bool includeModels = true)
        {
            try
            {
                var swaggerUrl = $"{Request.Scheme}://{Request.Host}/swagger/v1/swagger.json";
                var pdfBytes = await _pdfGenerator.GenerateDetailedPdfAsync(swaggerUrl);

                return File(pdfBytes, "application/pdf",
                    $"NIBankECheck-Custom-API-Docs-{DateTime.Now:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "產生自訂 PDF 時發生錯誤");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// 取得 PDF 產生狀態
        /// </summary>
        /// <returns>服務狀態資訊</returns>
        /// <response code="200">服務正常運作</response>
        [HttpGet("status")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult GetStatus(CancellationToken ct = default)
        {
            return Ok(new
            {
                service = "SwaggerPdfGenerator",
                status = "ready",
                timestamp = DateTime.Now
            });
        }

        #region SBOM Generation

        /// <summary>
        /// 產生本應用程式的軟體物料清單 (SBOM)，CycloneDX 1.5 JSON 格式。
        /// 資料來源是執行中組件旁的 *.deps.json——.NET SDK 建置時自動產生的完整相依套件解析結果
        /// （含 transitive 相依），反映的是這個正在跑的程式實際鎖定的版本，不需要另外裝 SDK 或呼叫
        /// dotnet CLI。
        /// </summary>
        /// <returns>CycloneDX JSON</returns>
        /// <response code="200">成功產生 SBOM</response>
        /// <response code="500">產生 SBOM 時發生錯誤</response>
        [HttpGet("sbom")]
        [ProducesResponseType(typeof(CycloneDxBom), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetSbom(CancellationToken ct = default)
        {
            try
            {
                var bom = _sbomGenerator.Generate("NIBankECheck");
                _logger.LogInformation("SBOM generated successfully with {Count} components", bom.Components.Count);
                return Ok(bom);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "產生 SBOM 時發生錯誤");
                return StatusCode(500, new { error = "產生 SBOM 失敗", message = ex.Message });
            }
        }

        /// <summary>
        /// 下載本應用程式的 SBOM 檔案（CycloneDX 1.5 JSON，副檔名 .cdx.json 是 CycloneDX 官方建議的檔名慣例）。
        /// </summary>
        /// <returns>SBOM JSON 檔案</returns>
        /// <response code="200">成功產生 SBOM 檔案</response>
        /// <response code="500">產生 SBOM 檔案時發生錯誤</response>
        [HttpGet("sbom/download")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult DownloadSbom(CancellationToken ct = default)
        {
            try
            {
                var bom = _sbomGenerator.Generate("NIBankECheck");
                var json = JsonSerializer.Serialize(bom, new JsonSerializerOptions { WriteIndented = true });
                var bytes = Encoding.UTF8.GetBytes(json);
                var fileName = $"NIBankECheck-sbom-{DateTime.Now:yyyyMMdd-HHmmss}.cdx.json";

                _logger.LogInformation("SBOM download initiated with {Count} components", bom.Components.Count);
                return File(bytes, "application/json", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "下載 SBOM 時發生錯誤");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// 掃描本應用程式 SBOM 裡的 NuGet 套件，回報已知安全弱點 (CVE / GHSA)。
        /// 資料來源是 OSV.dev（Google 維護的開放弱點資料庫），伺服器需要能連到外部網路（api.osv.dev，
        /// HTTPS）才查得到——如果部署環境沒有對外網路，查詢失敗的套件會標記在對應項目的 queryError，
        /// 不會讓整個端點失敗，其餘查得到的套件照常回報。
        /// </summary>
        /// <returns>弱點掃描報告</returns>
        /// <response code="200">成功完成掃描（個別套件查詢失敗仍視為成功，錯誤記在該套件的 queryError）</response>
        /// <response code="500">產生 SBOM 或掃描時發生非預期錯誤</response>
        [HttpGet("sbom/vulnerabilities")]
        [ProducesResponseType(typeof(SbomVulnerabilityReport), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetSbomVulnerabilities(CancellationToken ct = default)
        {
            try
            {
                var bom = _sbomGenerator.Generate("NIBankECheck");
                var report = await _vulnerabilityScanner.ScanAsync(bom, ct);

                _logger.LogInformation(
                    "SBOM vulnerability scan completed: {Scanned} scanned, {Vulnerable} vulnerable, {TotalVulns} total vulnerabilities, {Failed} failed queries",
                    report.TotalComponentsScanned, report.VulnerableComponentCount, report.TotalVulnerabilityCount, report.FailedQueryCount);

                return Ok(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "掃描 SBOM 弱點時發生錯誤");
                return StatusCode(500, new { error = "掃描 SBOM 弱點失敗", message = ex.Message });
            }
        }

        #endregion

        #region Method Flow Diagram Generation

        /// <summary>
        /// 產生指定類別/成員函式的流程圖 PDF：一頁控制流程圖 (Control Flow，逐一敘述＋if/for/foreach/
        /// while/switch/try 分支)，接著一頁正式資料流程圖 (Data Flow，Roslyn SemanticModel.AnalyzeDataFlow
        /// 算出的參數/區域變數讀寫/流入/流出)。
        /// 掃描範圍是本專案的原始碼，加上透過 ProjectReference 遞迴拉進來的所有專案（NIECheckCommon、
        /// NIECheckCommon.Pdf、twPDF），所以也能畫這些共用專案裡的方法，不限本專案自己資料夾底下的類別。
        /// </summary>
        /// <param name="className">類別名稱（不含命名空間）</param>
        /// <param name="methodName">成員函式名稱（只支援一般方法；多載取第一個找到的）</param>
        /// <returns>PDF 檔案</returns>
        /// <response code="200">成功產生流程圖 PDF</response>
        /// <response code="400">缺少必填參數</response>
        /// <response code="404">掃描範圍內找不到指定的類別或成員函式</response>
        /// <response code="500">產生流程圖時發生非預期錯誤</response>
        [HttpGet("method-flow")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetMethodFlowDiagram([FromQuery] string className, [FromQuery] string methodName, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(className) || string.IsNullOrWhiteSpace(methodName))
            {
                return BadRequest(new { error = "className 與 methodName 都是必填參數。" });
            }

            try
            {
                var pdfBytes = _methodFlowDiagramGenerator.GeneratePdf(_environment.ContentRootPath, className, methodName);
                var fileName = $"{className}.{methodName}-flow-{DateTime.Now:yyyyMMdd-HHmmss}.pdf";

                _logger.LogInformation("Method flow diagram generated for {ClassName}.{MethodName}, {Size} bytes", className, methodName, pdfBytes.Length);
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (InvalidOperationException ex)
            {
                // 找不到指定的類別/方法是使用者輸入問題，回 404 而不是 500。
                _logger.LogWarning(ex, "找不到指定的方法：{ClassName}.{MethodName}", className, methodName);
                return NotFound(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "產生方法流程圖時發生錯誤");
                return StatusCode(500, new { error = "產生方法流程圖失敗", message = ex.Message });
            }
        }

        #endregion

        #region Project Structure Generation

        /// <summary>
        /// 取得專案結構 (JSON 格式)
        /// </summary>
        /// <returns>專案結構資料</returns>
        /// <response code="200">成功取得專案結構</response>
        /// <response code="500">取得專案結構時發生錯誤</response>
        [HttpGet("structure")]
        [ProducesResponseType(typeof(ProjectStructure), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetProjectStructure(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var structure = BuildProjectStructure(contentRoot);

                _logger.LogInformation("Project structure generated successfully");
                return Ok(structure);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate project structure");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// 取得專案結構 (樹狀文字格式)
        /// </summary>
        /// <returns>樹狀結構文字</returns>
        /// <response code="200">成功取得樹狀結構</response>
        /// <response code="500">取得樹狀結構時發生錯誤</response>
        [HttpGet("structure/tree")]
        [Produces("text/plain")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetProjectStructureAsTree(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var tree = BuildProjectTreeText(contentRoot);

                _logger.LogInformation("Project structure tree generated successfully");
                return Content(tree, "text/plain", Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate project structure tree");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 取得專案結構 (Markdown 格式)
        /// </summary>
        /// <returns>Markdown 格式文件</returns>
        /// <response code="200">成功取得 Markdown 文件</response>
        /// <response code="500">取得 Markdown 文件時發生錯誤</response>
        [HttpGet("structure/markdown")]
        [Produces("text/markdown")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetProjectStructureAsMarkdown(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var markdown = BuildProjectMarkdown(contentRoot);

                _logger.LogInformation("Project structure markdown generated successfully");
                return Content(markdown, "text/markdown", Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate project structure markdown");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 下載專案結構文字檔
        /// </summary>
        /// <returns>文字檔案</returns>
        /// <response code="200">成功下載檔案</response>
        /// <response code="500">下載檔案時發生錯誤</response>
        [HttpGet("structure/download")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult DownloadProjectStructure(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var tree = BuildProjectTreeText(contentRoot);
                var bytes = Encoding.UTF8.GetBytes(tree);

                _logger.LogInformation("Project structure download initiated");
                return File(bytes, "text/plain", $"ProjectStructure_{DateTime.Now:yyyyMMddHHmmss}.txt");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download project structure");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 取得篩選後的專案結構
        /// </summary>
        /// <param name="includeFiles">是否包含檔案資訊</param>
        /// <param name="includeBinObj">是否包含 bin/obj 資料夾</param>
        /// <param name="filePattern">檔案篩選模式 (例如: "*.cs")</param>
        /// <returns>篩選後的專案結構</returns>
        /// <response code="200">成功取得篩選結果</response>
        /// <response code="500">篩選時發生錯誤</response>
        [HttpGet("structure/filtered")]
        [ProducesResponseType(typeof(ProjectStructure), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetFilteredProjectStructure(
            [FromQuery] bool includeFiles = true,
            [FromQuery] bool includeBinObj = false,
            [FromQuery] string filePattern = "*.cs", CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var structure = BuildFilteredStructure(contentRoot, includeFiles, includeBinObj, filePattern);

                _logger.LogInformation("Filtered project structure generated with pattern: {Pattern}", filePattern);
                return Ok(structure);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate filtered project structure");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// 取得專案統計資訊
        /// </summary>
        /// <returns>專案統計資料</returns>
        /// <response code="200">成功取得統計資料</response>
        /// <response code="500">取得統計資料時發生錯誤</response>
        [HttpGet("structure/stats")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetProjectStatistics(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var stats = CalculateProjectStatistics(contentRoot);

                _logger.LogInformation("Project statistics calculated successfully");
                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to calculate project statistics");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        #endregion

        #region Class Structure Generation

        /// <summary>
        /// 取得專案所有類別結構 (JSON 格式)
        /// </summary>
        /// <returns>類別結構資料</returns>
        /// <response code="200">成功取得類別結構</response>
        /// <response code="500">取得類別結構時發生錯誤</response>
        [HttpGet("classes")]
        [ProducesResponseType(typeof(ClassStructure), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetClassStructure(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var classStructure = BuildClassStructure(contentRoot);

                _logger.LogInformation("Class structure generated successfully. Found {Count} classes",
                    classStructure.Classes.Count);
                return Ok(classStructure);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate class structure");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// 取得類別結構 (Markdown 格式)
        /// </summary>
        /// <returns>Markdown 格式的類別文件</returns>
        /// <response code="200">成功取得 Markdown</response>
        /// <response code="500">取得失敗</response>
        [HttpGet("classes/markdown")]
        [Produces("text/markdown")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetClassStructureAsMarkdown(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var markdown = BuildClassMarkdown(contentRoot);

                _logger.LogInformation("Class structure markdown generated successfully");
                return Content(markdown, "text/markdown", Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate class structure markdown");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 下載類別結構報告
        /// </summary>
        /// <returns>Markdown 檔案</returns>
        /// <response code="200">成功下載</response>
        /// <response code="500">下載失敗</response>
        [HttpGet("classes/download")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult DownloadClassStructure(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var markdown = BuildClassMarkdown(contentRoot);
                var bytes = Encoding.UTF8.GetBytes(markdown);

                _logger.LogInformation("Class structure download initiated");
                return File(bytes, "text/markdown", $"ClassStructure_{DateTime.Now:yyyyMMddHHmmss}.md");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download class structure");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 搜尋特定類別
        /// </summary>
        /// <param name="className">類別名稱 (支援部分匹配)</param>
        /// <returns>符合的類別清單</returns>
        /// <response code="200">成功搜尋</response>
        /// <response code="500">搜尋失敗</response>
        [HttpGet("classes/search")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult SearchClasses([FromQuery] string className, CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var classStructure = BuildClassStructure(contentRoot);

                var results = classStructure.Classes
                    .Where(c => c.Name.Contains(className, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                _logger.LogInformation("Class search for '{ClassName}' found {Count} results", className, results.Count);
                return Ok(new { searchTerm = className, count = results.Count, results });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to search classes");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// 取得類別關聯樹狀圖 (ASCII 藝術)
        /// </summary>
        /// <returns>樹狀結構文字</returns>
        /// <response code="200">成功取得樹狀圖</response>
        /// <response code="500">取得失敗</response>
        [HttpGet("classes/tree")]
        [Produces("text/plain")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetClassRelationshipTree(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var tree = BuildClassRelationshipTree(contentRoot);

                _logger.LogInformation("Class relationship tree generated successfully");
                return Content(tree, "text/plain", Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate class relationship tree");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 取得類別關聯圖 (Mermaid 格式)
        /// </summary>
        /// <returns>Mermaid 格式圖表</returns>
        /// <response code="200">成功取得 Mermaid 圖表</response>
        /// <response code="500">取得失敗</response>
        [HttpGet("classes/mermaid")]
        [Produces("text/plain")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetClassRelationshipMermaid(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var mermaid = BuildClassRelationshipMermaid(contentRoot);

                _logger.LogInformation("Class relationship mermaid diagram generated successfully");
                return Content(mermaid, "text/plain", Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate class relationship mermaid diagram");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 取得類別關聯圖 (HTML 視覺化)
        /// </summary>
        /// <returns>HTML 頁面</returns>
        /// <response code="200">成功取得視覺化頁面</response>
        /// <response code="500">取得失敗</response>
        [HttpGet("classes/visual")]
        [Produces("text/html")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetClassRelationshipVisual(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var mermaid = BuildClassRelationshipMermaid(contentRoot);
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var html = BuildMermaidHtml(mermaid, baseUrl);

                _logger.LogInformation("Class relationship visual page generated successfully");
                return Content(html, "text/html", Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate class relationship visual page");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// 下載類別關聯圖 HTML 檔案
        /// </summary>
        /// <returns>HTML 檔案</returns>
        /// <response code="200">成功下載 HTML 檔案</response>
        /// <response code="500">下載失敗</response>
        [HttpGet("classes/visual/download")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult DownloadClassRelationshipVisual(CancellationToken ct = default)
        {
            try
            {
                var contentRoot = _environment.ContentRootPath;
                var mermaid = BuildClassRelationshipMermaid(contentRoot);
                var baseUrl = $"{Request.Scheme}://{Request.Host}"; // ✅ 添加 baseUrl
                var html = BuildMermaidHtml(mermaid, baseUrl); // ✅ 傳入 baseUrl 參數
                var bytes = Encoding.UTF8.GetBytes(html);

                _logger.LogInformation("Class relationship visual HTML download initiated");
                
                // ✅ 使用 .html 副檔名
                return File(bytes, "text/html", $"ClassRelationshipDiagram_{DateTime.Now:yyyyMMddHHmmss}.html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download class relationship visual HTML");
                return StatusCode(500, ex.Message);
            }
        }

        #endregion

        #region Helper Methods

        private ProjectStructure BuildProjectStructure(string rootPath)
        {
            var structure = new ProjectStructure
            {
                ProjectName = "NIECheck",
                RootPath = rootPath,
                GeneratedAt = DateTime.Now,
                Folders = new List<FolderInfo>()
            };

            var directories = new[]
            {
                "Common", "Controllers", "Identity", "InputModels",
                "Migrations", "Models", "OutputModels", "Properties",
                "SealModels", "Services", "SignModels"
            };

            foreach (var dir in directories)
            {
                var dirPath = Path.Combine(rootPath, dir);
                if (Directory.Exists(dirPath))
                {
                    structure.Folders.Add(BuildFolderInfo(dirPath, rootPath));
                }
            }

            structure.RootFiles = Directory.GetFiles(rootPath, "*.cs")
                .Select(f => Path.GetFileName(f))
                .ToList();

            structure.RootFiles.AddRange(Directory.GetFiles(rootPath, "*.json")
                .Select(f => Path.GetFileName(f)));

            structure.RootFiles.AddRange(Directory.GetFiles(rootPath, "*.config")
                .Select(f => Path.GetFileName(f)));

            structure.RootFiles.AddRange(Directory.GetFiles(rootPath, "*.csproj")
                .Select(f => Path.GetFileName(f)));

            return structure;
        }

        private FolderInfo BuildFolderInfo(string folderPath, string rootPath)
        {
            var folderName = Path.GetFileName(folderPath);
            var folder = new FolderInfo
            {
                Name = folderName,
                RelativePath = Path.GetRelativePath(rootPath, folderPath),
                Files = Directory.GetFiles(folderPath, "*.cs")
                    .Select(f => new ProjectStructureFileInfo
                    {
                        Name = Path.GetFileName(f),
                        Extension = Path.GetExtension(f),
                        Size = new System.IO.FileInfo(f).Length,
                        LastModified = new System.IO.FileInfo(f).LastWriteTime
                    })
                    .ToList(),
                SubFolders = new List<FolderInfo>()
            };

            foreach (var subDir in Directory.GetDirectories(folderPath))
            {
                folder.SubFolders.Add(BuildFolderInfo(subDir, rootPath));
            }

            return folder;
        }

        private string BuildProjectTreeText(string rootPath)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"NIECheck Project Structure");
            sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Root: {rootPath}");
            sb.AppendLine();
            sb.AppendLine("NIECheck/");

            var directories = new[]
            {
                "Common", "Controllers", "Identity", "InputModels",
                "Migrations", "Models", "OutputModels", "Properties",
                "SealModels", "Services", "SignModels"
            };

            for (int i = 0; i < directories.Length; i++)
            {
                var dir = directories[i];
                var dirPath = Path.Combine(rootPath, dir);
                if (Directory.Exists(dirPath))
                {
                    var isLast = (i == directories.Length - 1);
                    BuildTreeRecursive(sb, dirPath, isLast ? "└── " : "├── ", isLast ? "    " : "│   ");
                }
            }

            var rootFiles = Directory.GetFiles(rootPath, "*.cs")
                .Concat(Directory.GetFiles(rootPath, "*.json"))
                .Concat(Directory.GetFiles(rootPath, "*.config"))
                .Concat(Directory.GetFiles(rootPath, "*.csproj"))
                .ToList();

            for (int i = 0; i < rootFiles.Count; i++)
            {
                var file = rootFiles[i];
                var isLast = (i == rootFiles.Count - 1);
                sb.AppendLine($"{(isLast ? "└── " : "├── ")}{Path.GetFileName(file)}");
            }

            return sb.ToString();
        }

        private void BuildTreeRecursive(StringBuilder sb, string path, string prefix, string indent)
        {
            var dirName = Path.GetFileName(path);
            sb.AppendLine($"{prefix}{dirName}/");

            var files = Directory.GetFiles(path, "*.cs");
            var subDirs = Directory.GetDirectories(path);

            for (int i = 0; i < files.Length; i++)
            {
                var file = files[i];
                var isLastFile = (i == files.Length - 1) && subDirs.Length == 0;
                sb.AppendLine($"{indent}{(isLastFile ? "└── " : "├── ")}{Path.GetFileName(file)}");
            }

            for (int i = 0; i < subDirs.Length; i++)
            {
                var subDir = subDirs[i];
                var isLast = (i == subDirs.Length - 1);
                BuildTreeRecursive(sb, subDir, $"{indent}{(isLast ? "└── " : "├── ")}", $"{indent}{(isLast ? "    " : "│   ")}");
            }
        }

        private string BuildProjectMarkdown(string rootPath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# NIECheck Project Structure");
            sb.AppendLine();
            sb.AppendLine($"**Generated:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"**Root Path:** `{rootPath}`");
            sb.AppendLine();

            var directories = new[]
            {
                "Common", "Controllers", "Identity", "InputModels",
                "Migrations", "Models", "OutputModels", "Properties",
                "SealModels", "Services", "SignModels"
            };

            foreach (var dir in directories)
            {
                var dirPath = Path.Combine(rootPath, dir);
                if (Directory.Exists(dirPath))
                {
                    BuildMarkdownRecursive(sb, dirPath, 2);
                }
            }

            sb.AppendLine();
            sb.AppendLine("## Root Files");
            sb.AppendLine();

            var rootFiles = Directory.GetFiles(rootPath, "*.cs")
                .Concat(Directory.GetFiles(rootPath, "*.json"))
                .Concat(Directory.GetFiles(rootPath, "*.config"))
                .Concat(Directory.GetFiles(rootPath, "*.csproj"));

            foreach (var file in rootFiles)
            {
                var fileInfo = new System.IO.FileInfo(file);
                sb.AppendLine($"- `{Path.GetFileName(file)}` ({fileInfo.Length / 1024.0:F2} KB)");
            }

            return sb.ToString();
        }

        private void BuildMarkdownRecursive(StringBuilder sb, string path, int level)
        {
            var dirName = Path.GetFileName(path);
            var heading = new string('#', level);

            sb.AppendLine();
            sb.AppendLine($"{heading} 📁 {dirName}");
            sb.AppendLine();

            var files = Directory.GetFiles(path, "*.cs");
            if (files.Length > 0)
            {
                foreach (var file in files)
                {
                    var fileName = Path.GetFileName(file);
                    var fileInfo = new System.IO.FileInfo(file);
                    sb.AppendLine($"- `{fileName}` ({fileInfo.Length / 1024.0:F2} KB)");
                }
                sb.AppendLine();
            }

            var subDirs = Directory.GetDirectories(path);
            foreach (var subDir in subDirs)
            {
                BuildMarkdownRecursive(sb, subDir, level + 1);
            }
        }

        private ProjectStructure BuildFilteredStructure(
            string rootPath,
            bool includeFiles,
            bool includeBinObj,
            string filePattern)
        {
            var structure = new ProjectStructure
            {
                ProjectName = "NIECheck",
                RootPath = rootPath,
                GeneratedAt = DateTime.Now,
                Folders = new List<FolderInfo>()
            };

            var excludeFolders = new List<string> { ".vs", "obj" };
            if (!includeBinObj)
            {
                excludeFolders.Add("bin");
            }

            foreach (var dir in Directory.GetDirectories(rootPath))
            {
                var dirName = Path.GetFileName(dir);
                if (!excludeFolders.Contains(dirName))
                {
                    structure.Folders.Add(BuildFilteredFolderInfo(dir, rootPath, includeFiles, filePattern, excludeFolders.ToArray()));
                }
            }

            if (includeFiles)
            {
                structure.RootFiles = Directory.GetFiles(rootPath, filePattern)
                    .Select(f => Path.GetFileName(f))
                    .ToList();
            }

            return structure;
        }

        private FolderInfo BuildFilteredFolderInfo(
            string folderPath,
            string rootPath,
            bool includeFiles,
            string filePattern,
            string[] excludeFolders)
        {
            var folder = new FolderInfo
            {
                Name = Path.GetFileName(folderPath),
                RelativePath = Path.GetRelativePath(rootPath, folderPath),
                Files = new List<ProjectStructureFileInfo>(),
                SubFolders = new List<FolderInfo>()
            };

            if (includeFiles)
            {
                folder.Files = Directory.GetFiles(folderPath, filePattern)
                    .Select(f => new ProjectStructureFileInfo
                    {
                        Name = Path.GetFileName(f),
                        Extension = Path.GetExtension(f),
                        Size = new System.IO.FileInfo(f).Length,
                        LastModified = new System.IO.FileInfo(f).LastWriteTime
                    })
                    .ToList();
            }

            foreach (var subDir in Directory.GetDirectories(folderPath))
            {
                var dirName = Path.GetFileName(subDir);
                if (!excludeFolders.Contains(dirName))
                {
                    folder.SubFolders.Add(BuildFilteredFolderInfo(subDir, rootPath, includeFiles, filePattern, excludeFolders));
                }
            }

            return folder;
        }

        private object CalculateProjectStatistics(string rootPath)
        {
            var csFiles = Directory.GetFiles(rootPath, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains("\\bin\\") && !f.Contains("\\obj\\") && !f.Contains("\\.vs\\"))
                .ToList();

            var totalSize = csFiles.Sum(f => new System.IO.FileInfo(f).Length);
            var totalLines = 0;

            try
            {
                totalLines = csFiles.Sum(f => System.IO.File.ReadAllLines(f).Length);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not read some files for line count");
            }

            var folderStats = new Dictionary<string, int>();
            foreach (var file in csFiles)
            {
                var folder = Path.GetFileName(Path.GetDirectoryName(file)) ?? "Root";
                folderStats[folder] = folderStats.GetValueOrDefault(folder, 0) + 1;
            }

            var controllersPath = Path.Combine(rootPath, "Controllers");
            var servicesPath = Path.Combine(rootPath, "Services");
            var modelsPath = Path.Combine(rootPath, "Models");

            return new
            {
                TotalFiles = csFiles.Count,
                TotalSizeKB = totalSize / 1024.0,
                TotalSizeMB = totalSize / (1024.0 * 1024.0),
                TotalLines = totalLines,
                AverageLinesPerFile = csFiles.Count > 0 ? totalLines / csFiles.Count : 0,
                FolderBreakdown = folderStats.OrderByDescending(x => x.Value),
                Controllers = Directory.Exists(controllersPath) ? Directory.GetFiles(controllersPath, "*.cs").Length : 0,
                Services = Directory.Exists(servicesPath) ? Directory.GetFiles(servicesPath, "*.cs").Length : 0,
                Models = Directory.Exists(modelsPath) ? Directory.GetFiles(modelsPath, "*.cs").Length : 0,
                GeneratedAt = DateTime.Now
            };
        }

        #endregion

        #region Class Structure Methods

        private ClassStructure BuildClassStructure(string rootPath)
        {
            var structure = new ClassStructure
            {
                ProjectName = "NIBankECheck",
                GeneratedAt = DateTime.Now
            };

            var csFiles = Directory.GetFiles(rootPath, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains("\\bin\\") && !f.Contains("\\obj\\") && !f.Contains("\\.vs\\") &&
                            !f.Contains("\\Migrations\\"))
                .ToList();

            foreach (var file in csFiles)
            {
                try
                {
                    var lines = System.IO.File.ReadAllLines(file);
                    var relativePath = Path.GetRelativePath(rootPath, file);

                    AnalyzeFile(file, relativePath, lines, structure);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to analyze file: {File}", file);
                }
            }

            // 計算統計
            structure.Statistics = new ClassStatistics
            {
                TotalClasses = structure.Classes.Count,
                TotalInterfaces = structure.Interfaces.Count,
                TotalEnums = structure.Enums.Count,
                AbstractClasses = structure.Classes.Count(c => c.Modifiers.Contains("abstract")),
                SealedClasses = structure.Classes.Count(c => c.Modifiers.Contains("sealed")),
                StaticClasses = structure.Classes.Count(c => c.Modifiers.Contains("static")),
                PartialClasses = structure.Classes.Count(c => c.Modifiers.Contains("partial")),
                Controllers = structure.Classes.Count(c => c.Name.EndsWith("Controller")),
                Services = structure.Classes.Count(c => c.Name.EndsWith("Service") || c.RelativePath.Contains("Services")),
                Models = structure.Classes.Count(c => c.RelativePath.Contains("Models"))
            };

            return structure;
        }

        private void AnalyzeFile(string filePath, string relativePath, string[] lines, ClassStructure structure)
        {
            string currentNamespace = "";
            string? xmlSummary = null;

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();

                // 提取命名空間
                if (line.StartsWith("namespace "))
                {
                    currentNamespace = line.Replace("namespace ", "").Replace("{", "").Trim();
                    continue;
                }

                // 提取 XML 註解
                if (line.StartsWith("/// <summary>"))
                {
                    xmlSummary = ExtractXmlSummary(lines, ref i);
                    continue;
                }

                // 分析類別
                if (line.Contains(" class "))
                {
                    var classInfo = ParseClassDeclaration(line, currentNamespace, filePath, relativePath, xmlSummary, lines, i);
                    if (classInfo != null)
                    {
                        structure.Classes.Add(classInfo);
                    }
                    xmlSummary = null;
                }

                // 分析介面
                if (line.Contains(" interface "))
                {
                    var interfaceInfo = ParseInterfaceDeclaration(line, currentNamespace, filePath, lines, i);
                    if (interfaceInfo != null)
                    {
                        structure.Interfaces.Add(interfaceInfo);
                    }
                    xmlSummary = null;
                }

                // 分析列舉
                if (line.Contains(" enum "))
                {
                    var enumInfo = ParseEnumDeclaration(line, currentNamespace, filePath, lines, i);
                    if (enumInfo != null)
                    {
                        structure.Enums.Add(enumInfo);
                    }
                    xmlSummary = null;
                }
            }
        }

        private ClassInfo? ParseClassDeclaration(string line, string ns, string filePath, string relativePath,
            string? xmlSummary, string[] lines, int startIndex)
        {
            try
            {
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var classIndex = Array.IndexOf(parts, "class");

                if (classIndex == -1) return null;

                var classInfo = new ClassInfo
                {
                    Namespace = ns,
                    FilePath = filePath,
                    RelativePath = relativePath,
                    XmlSummary = xmlSummary
                };

                // 提取修飾詞
                for (int i = 0; i < classIndex; i++)
                {
                    var modifier = parts[i];
                    if (modifier == "public" || modifier == "internal" || modifier == "private" || modifier == "protected")
                    {
                        classInfo.AccessModifier = modifier;
                    }
                    else if (modifier == "abstract" || modifier == "sealed" || modifier == "static" || modifier == "partial")
                    {
                        classInfo.Modifiers.Add(modifier);
                    }
                }

                // 提取類別名稱
                var nameAndInheritance = string.Join(" ", parts.Skip(classIndex + 1));
                var colonIndex = nameAndInheritance.IndexOf(':');

                if (colonIndex > 0)
                {
                    classInfo.Name = nameAndInheritance.Substring(0, colonIndex).Trim();
                    var inheritance = nameAndInheritance.Substring(colonIndex + 1).Trim();

                    var inheritedTypes = inheritance.Split(',').Select(t => t.Trim()).ToList();
                    foreach (var type in inheritedTypes)
                    {
                        var cleanType = type.Replace("{", "").Trim();
                        if (cleanType.StartsWith("I") && char.IsUpper(cleanType[1]))
                        {
                            classInfo.Interfaces.Add(cleanType);
                        }
                        else
                        {
                            classInfo.BaseClass = cleanType;
                        }
                    }
                }
                else
                {
                    classInfo.Name = nameAndInheritance.Replace("{", "").Trim();
                }

                // 計算成員數量
                CountClassMembers(lines, startIndex, classInfo);

                return classInfo;
            }
            catch
            {
                return null;
            }
        }

        private InterfaceInfo? ParseInterfaceDeclaration(string line, string ns, string filePath, string[] lines, int startIndex)
        {
            try
            {
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var interfaceIndex = Array.IndexOf(parts, "interface");

                if (interfaceIndex == -1) return null;

                var interfaceInfo = new InterfaceInfo
                {
                    Namespace = ns,
                    FilePath = filePath
                };

                var nameAndInheritance = string.Join(" ", parts.Skip(interfaceIndex + 1));
                var colonIndex = nameAndInheritance.IndexOf(':');

                if (colonIndex > 0)
                {
                    interfaceInfo.Name = nameAndInheritance.Substring(0, colonIndex).Trim();
                    var inheritance = nameAndInheritance.Substring(colonIndex + 1).Trim().Replace("{", "");
                    interfaceInfo.BaseInterfaces = inheritance.Split(',').Select(t => t.Trim()).ToList();
                }
                else
                {
                    interfaceInfo.Name = nameAndInheritance.Replace("{", "").Trim();
                }

                CountInterfaceMembers(lines, startIndex, interfaceInfo);

                return interfaceInfo;
            }
            catch
            {
                return null;
            }
        }

        private EnumInfo? ParseEnumDeclaration(string line, string ns, string filePath, string[] lines, int startIndex)
        {
            try
            {
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var enumIndex = Array.IndexOf(parts, "enum");

                if (enumIndex == -1) return null;

                var enumInfo = new EnumInfo
                {
                    Namespace = ns,
                    FilePath = filePath,
                    Name = parts[enumIndex + 1].Replace("{", "").Trim()
                };

                // 計算列舉值
                int braceCount = 0;
                for (int i = startIndex; i < lines.Length; i++)
                {
                    var l = lines[i];
                    if (l.Contains("{")) braceCount++;
                    if (l.Contains("}")) braceCount--;

                    if (braceCount == 0 && i > startIndex) break;

                    var trimmed = l.Trim();
                    if (trimmed.Length > 0 && !trimmed.StartsWith("//") && !trimmed.StartsWith("/*") &&
                        !trimmed.Contains("enum ") && !trimmed.Contains("{") && !trimmed.Contains("}"))
                    {
                        var valueName = trimmed.Split('=', ',')[0].Trim();
                        if (!string.IsNullOrEmpty(valueName))
                        {
                            enumInfo.Values.Add(valueName);
                        }
                    }
                }

                enumInfo.ValueCount = enumInfo.Values.Count;
                return enumInfo;
            }
            catch
            {
                return null;
            }
        }

        private void CountClassMembers(string[] lines, int startIndex, ClassInfo classInfo)
        {
            int braceCount = 0;
            int methodCount = 0, propertyCount = 0, fieldCount = 0, constructorCount = 0, lineCount = 0;

            for (int i = startIndex; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.Contains("{")) braceCount++;
                if (line.Contains("}")) braceCount--;

                if (braceCount == 0 && i > startIndex)
                {
                    classInfo.LineCount = lineCount;
                    break;
                }

                lineCount++;
                var trimmed = line.Trim();

                if (trimmed.Contains($"{classInfo.Name}(")) constructorCount++;
                else if (trimmed.Contains(" get;") || trimmed.Contains(" set;")) propertyCount++;
                else if (trimmed.Contains("(") && trimmed.Contains(")") && (trimmed.Contains("public ") || trimmed.Contains("private "))) methodCount++;
                else if ((trimmed.StartsWith("private ") || trimmed.StartsWith("protected ")) &&
                         trimmed.Contains("=") && !trimmed.Contains("(")) fieldCount++;
            }

            classInfo.MethodCount = methodCount;
            classInfo.PropertyCount = propertyCount;
            classInfo.FieldCount = fieldCount;
            classInfo.ConstructorCount = constructorCount;
        }

        private void CountInterfaceMembers(string[] lines, int startIndex, InterfaceInfo interfaceInfo)
        {
            int braceCount = 0;
            for (int i = startIndex; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Contains("{")) braceCount++;
                if (line.Contains("}")) braceCount--;

                if (braceCount == 0 && i > startIndex) break;

                if (line.Contains(" get;") || line.Contains(" set;")) interfaceInfo.PropertyCount++;
                else if (line.Contains("(") && line.Contains(")") && line.EndsWith(";")) interfaceInfo.MethodCount++;
            }
        }

        private string? ExtractXmlSummary(string[] lines, ref int index)
        {
            var summary = new StringBuilder();

            while (index < lines.Length)
            {
                var line = lines[index].Trim();
                if (!line.StartsWith("///")) break;

                var content = line.Replace("///", "").Trim();
                if (!content.Contains("<summary>") && !content.Contains("</summary>") && !string.IsNullOrEmpty(content))
                {
                    summary.Append(content).Append(" ");
                }
                index++;
            }
            index--; // 回退一行

            return summary.Length > 0 ? summary.ToString().Trim() : null;
        }

        private string BuildClassMarkdown(string rootPath)
        {
            var structure = BuildClassStructure(rootPath);
            var sb = new StringBuilder();

            sb.AppendLine("# NIBankECheck 類別構造分析");
            sb.AppendLine();
            sb.AppendLine($"**產生時間:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            // 統計資訊
            sb.AppendLine("## 📊 統計總覽");
            sb.AppendLine();
            sb.AppendLine($"- **總類別數:** {structure.Statistics.TotalClasses}");
            sb.AppendLine($"- **總介面數:** {structure.Statistics.TotalInterfaces}");
            sb.AppendLine($"- **總列舉數:** {structure.Statistics.TotalEnums}");
            sb.AppendLine($"- **Controllers:** {structure.Statistics.Controllers}");
            sb.AppendLine($"- **Services:** {structure.Statistics.Services}");
            sb.AppendLine($"- **Models:** {structure.Statistics.Models}");
            sb.AppendLine($"- **Abstract 類別:** {structure.Statistics.AbstractClasses}");
            sb.AppendLine($"- **Sealed 類別:** {structure.Statistics.SealedClasses}");
            sb.AppendLine($"- **Static 類別:** {structure.Statistics.StaticClasses}");
            sb.AppendLine($"- **Partial 類別:** {structure.Statistics.PartialClasses}");
            sb.AppendLine();

            // 類別清單
            sb.AppendLine("## 📦 類別清單");
            sb.AppendLine();

            var groupedClasses = structure.Classes.GroupBy(c => c.RelativePath.Contains("\\")
                ? c.RelativePath.Split('\\')[0]
                : "Root");

            foreach (var group in groupedClasses.OrderBy(g => g.Key))
            {
                sb.AppendLine($"### 📁 {group.Key}");
                sb.AppendLine();

                foreach (var cls in group.OrderBy(c => c.Name))
                {
                    sb.AppendLine($"#### `{cls.Name}`");
                    sb.AppendLine();
                    if (!string.IsNullOrEmpty(cls.XmlSummary))
                    {
                        sb.AppendLine($"> {cls.XmlSummary}");
                        sb.AppendLine();
                    }
                    sb.AppendLine($"- **命名空間:** `{cls.Namespace}`");
                    sb.AppendLine($"- **檔案:** `{cls.RelativePath}`");
                    sb.AppendLine($"- **存取:** `{cls.AccessModifier}`");
                    if (cls.Modifiers.Any())
                    {
                        sb.AppendLine($"- **修飾詞:** `{string.Join(", ", cls.Modifiers)}`");
                    }
                    if (cls.BaseClass != null)
                    {
                        sb.AppendLine($"- **繼承:** `{cls.BaseClass}`");
                    }
                    if (cls.Interfaces.Any())
                    {
                        sb.AppendLine($"- **介面:** `{string.Join(", ", cls.Interfaces)}`");
                    }
                    sb.AppendLine($"- **成員:** {cls.PropertyCount} 屬性, {cls.MethodCount} 方法, {cls.ConstructorCount} 建構子");
                    sb.AppendLine($"- **程式碼:** {cls.LineCount} 行");
                    sb.AppendLine();
                }
            }

            // 介面清單
            if (structure.Interfaces.Any())
            {
                sb.AppendLine("## 🔌 介面清單");
                sb.AppendLine();

                foreach (var intf in structure.Interfaces.OrderBy(i => i.Name))
                {
                    sb.AppendLine($"### `{intf.Name}`");
                    sb.AppendLine($"- **命名空間:** `{intf.Namespace}`");
                    sb.AppendLine($"- **成員:** {intf.PropertyCount} 屬性, {intf.MethodCount} 方法");
                    if (intf.BaseInterfaces.Any())
                    {
                        sb.AppendLine($"- **繼承:** `{string.Join(", ", intf.BaseInterfaces)}`");
                    }
                    sb.AppendLine();
                }
            }

            // 列舉清單
            if (structure.Enums.Any())
            {
                sb.AppendLine("## 🔢 列舉清單");
                sb.AppendLine();

                foreach (var enm in structure.Enums.OrderBy(e => e.Name))
                {
                    sb.AppendLine($"### `{enm.Name}`");
                    sb.AppendLine($"- **命名空間:** `{enm.Namespace}`");
                    sb.AppendLine($"- **值數量:** {enm.ValueCount}");
                    if (enm.Values.Any())
                    {
                        sb.AppendLine($"- **值:** `{string.Join(", ", enm.Values)}`");
                    }
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        #endregion

        #region Class Relationship Tree Methods

        private string BuildClassRelationshipTree(string rootPath)
        {
            var structure = BuildClassStructure(rootPath);
            var sb = new StringBuilder();

            sb.AppendLine("╔══════════════════════════════════════════════════════════════╗");
            sb.AppendLine("║        NIBankECheck 類別關聯結構樹狀圖                      ║");
            sb.AppendLine("╚══════════════════════════════════════════════════════════════╝");
            sb.AppendLine();
            sb.AppendLine($"產生時間: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"總類別數: {structure.Statistics.TotalClasses}");
            sb.AppendLine($"總介面數: {structure.Statistics.TotalInterfaces}");
            sb.AppendLine();

            // 按架構層級分組
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine("📁 專案架構層級結構");
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine();

            // Controllers 層
            sb.AppendLine("🎮 CONTROLLERS (控制器層)");
            sb.AppendLine("│");
            var controllers = structure.Classes.Where(c => c.Name.EndsWith("Controller")).OrderBy(c => c.Name).ToList();
            for (int i = 0; i < controllers.Count; i++)
            {
                var controller = controllers[i];
                var isLast = i == controllers.Count - 1;
                var prefix = isLast ? "└──" : "├──";

                sb.AppendLine($"│{prefix} 📄 {controller.Name}");
                if (controller.BaseClass != null && controller.BaseClass != "ControllerBase")
                {
                    sb.AppendLine($"│    │   └─ 繼承: {controller.BaseClass}");
                }
                if (controller.Interfaces.Any())
                {
                    sb.AppendLine($"│    │   ✓ 實作: {string.Join(", ", controller.Interfaces.Take(2))}");
                }
                sb.AppendLine($"│    └─ {controller.MethodCount} 個端點方法");
            }
            sb.AppendLine("│");

            // Services 層
            sb.AppendLine("⚙️  SERVICES (服務層)");
            sb.AppendLine("│");
            var services = structure.Classes.Where(c => c.RelativePath.Contains("Services")).OrderBy(c => c.Name).ToList();
            for (int i = 0; i < services.Count; i++)
            {
                var service = services[i];
                var isLast = i == services.Count - 1;
                var prefix = isLast ? "└──" : "├──";

                sb.AppendLine($"│{prefix} 🔧 {service.Name}");
                if (service.Interfaces.Any())
                {
                    sb.AppendLine($"│    │   ✓ 實作: {string.Join(", ", service.Interfaces)}");
                }
                sb.AppendLine($"│    └─ {service.MethodCount} 方法, {service.PropertyCount} 屬性");
            }
            sb.AppendLine("│");

            // Models 層
            sb.AppendLine("📦 MODELS (資料模型層)");
            sb.AppendLine("│");
            var models = structure.Classes.Where(c => c.RelativePath.Contains("Models")).OrderBy(c => c.Name).ToList();

            // 按子資料夾分組
            var modelGroups = models.GroupBy(m =>
                m.RelativePath.Contains("\\") && m.RelativePath.Split('\\').Length > 1
                ? m.RelativePath.Split('\\')[1]
                : "Models");

            foreach (var group in modelGroups.OrderBy(g => g.Key))
            {
                sb.AppendLine($"│├── 📁 {group.Key}/");
                var groupModels = group.ToList();
                for (int i = 0; i < Math.Min(groupModels.Count, 10); i++)
                {
                    var model = groupModels[i];
                    var isLast = i == groupModels.Count - 1 || i == 9;
                    var prefix = isLast ? "└──" : "├──";

                    sb.AppendLine($"│    {prefix} 📊 {model.Name}");
                    if (model.PropertyCount > 0)
                    {
                        sb.AppendLine($"│         └─ {model.PropertyCount} 屬性");
                    }
                }
                if (groupModels.Count > 10)
                {
                    sb.AppendLine($"│         ... 及其他 {groupModels.Count - 10} 個模型");
                }
            }
            sb.AppendLine("│");

            // Identity & Common 層
            sb.AppendLine("🔐 IDENTITY & COMMON (認證與共用層)");
            sb.AppendLine("│");
            var identityClasses = structure.Classes
                .Where(c => c.RelativePath.Contains("Identity") || c.RelativePath.Contains("Common"))
                .OrderBy(c => c.Name)
                .ToList();

            for (int i = 0; i < Math.Min(identityClasses.Count, 8); i++)
            {
                var cls = identityClasses[i];
                var isLast = i == identityClasses.Count - 1 || i == 7;
                var prefix = isLast ? "└──" : "├──";

                sb.AppendLine($"│{prefix} 🛡️  {cls.Name}");
            }
            if (identityClasses.Count > 8)
            {
                sb.AppendLine($"│    ... 及其他 {identityClasses.Count - 8} 個類別");
            }
            sb.AppendLine();

            // 介面定義
            if (structure.Interfaces.Any())
            {
                sb.AppendLine("═══════════════════════════════════════════════════════════════");
                sb.AppendLine("🔌 INTERFACES (介面定義)");
                sb.AppendLine("═══════════════════════════════════════════════════════════════");
                sb.AppendLine();

                foreach (var intf in structure.Interfaces.OrderBy(i => i.Name))
                {
                    sb.AppendLine($"├── {intf.Name}");
                    sb.AppendLine($"│   ├─ 命名空間: {intf.Namespace}");
                    sb.AppendLine($"│   └─ 成員: {intf.MethodCount} 方法, {intf.PropertyCount} 屬性");

                    // 找出實作此介面的類別
                    var implementers = structure.Classes
                        .Where(c => c.Interfaces.Contains(intf.Name))
                        .Select(c => c.Name)
                        .ToList();

                    if (implementers.Any())
                    {
                        sb.AppendLine($"│       👉 實作者: {string.Join(", ", implementers.Take(3))}");
                        if (implementers.Count > 3)
                        {
                            sb.AppendLine($"│          ... 及其他 {implementers.Count - 3} 個");
                        }
                    }
                    sb.AppendLine("│");
                }
            }

            // 繼承關係樹
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine("🌳 INHERITANCE TREE (繼承關係樹)");
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine();

            var baseClasses = structure.Classes
                .Where(c => c.BaseClass != null && c.BaseClass != "ControllerBase")
                .GroupBy(c => c.BaseClass)
                .OrderByDescending(g => g.Count());

            foreach (var baseGroup in baseClasses.Take(5))
            {
                sb.AppendLine($"📘 {baseGroup.Key}");
                foreach (var derived in baseGroup.OrderBy(c => c.Name))
                {
                    sb.AppendLine($"   └──▶ {derived.Name}");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }

        private string BuildClassRelationshipMermaid(string rootPath)
        {
            var structure = BuildClassStructure(rootPath);
            var sb = new StringBuilder();

            sb.AppendLine("```mermaid");
            sb.AppendLine("graph TB");
            sb.AppendLine("    %% NIBankECheck 類別關聯圖");
            sb.AppendLine();

            // ✅ 節點大小增加到極大（移除無效的 min-width/min-height）
            sb.AppendLine("    classDef controller fill:#e3f2fd,stroke:#1976d2,stroke-width:6px,padding:120px,font-size:28px");
            sb.AppendLine("    classDef service fill:#fff3e0,stroke:#f57c00,stroke-width:6px,padding:120px,font-size:28px");
            sb.AppendLine("    classDef model fill:#f3e5f5,stroke:#7b1fa2,stroke-width:6px,padding:120px,font-size:28px");
            sb.AppendLine("    classDef interface fill:#e8f5e9,stroke:#388e3c,stroke-width:6px,padding:120px,font-size:28px");
            sb.AppendLine("    classDef independent fill:#fff9c4,stroke:#f57f17,stroke-width:6px,stroke-dasharray:5 5,padding:120px,font-size:28px");
            sb.AppendLine();

            // 輔助方法：清理 ID
            string SanitizeId(string input)
            {
                return System.Text.RegularExpressions.Regex.Replace(input, @"[^a-zA-Z0-9_]", "");
            }

            var controllers = structure.Classes.Where(c => c.Name.EndsWith("Controller")).Take(15).ToList();
            var services = structure.Classes.Where(c => c.RelativePath.Contains("Services")).Take(10).ToList();
            var mainModels = structure.Classes
                .Where(c => c.RelativePath.Contains("Models") &&
                       (c.Name.Contains("DB") || c.Name.Contains("Model") || c.Name.Contains("Info")))
                .Take(12)
                .ToList();
            var interfaces = structure.Interfaces.Take(5).ToList();

            // ✅ 先追蹤有連接的類別
            var connectedClasses = new HashSet<string>();

            // 預先計算連接關係
            foreach (var controller in controllers)
            {
                var ctrlId = SanitizeId(controller.Name);
                var usedServices = services.Where(s =>
                    controller.Name.Replace("Controller", "").Contains(s.Name.Replace("Service", ""))
                ).Take(2);

                if (usedServices.Any())
                {
                    connectedClasses.Add(ctrlId);
                    foreach (var service in usedServices)
                    {
                        connectedClasses.Add(SanitizeId(service.Name));
                    }
                }
            }

            foreach (var service in services.Take(8))
            {
                var svcId = SanitizeId(service.Name);
                var relatedModels = mainModels.Where(m =>
                    service.Name.Contains(m.Name.Replace("DB", "").Replace("Info", "").Replace("Model", ""))
                ).Take(2);

                if (relatedModels.Any())
                {
                    connectedClasses.Add(svcId);
                    foreach (var model in relatedModels)
                    {
                        connectedClasses.Add(SanitizeId(model.Name));
                    }
                }
            }

            foreach (var intf in interfaces.Take(3))
            {
                var intfId = SanitizeId(intf.Name);
                var implementers = structure.Classes
                    .Where(c => c.Interfaces.Contains(intf.Name))
                    .Take(3);

                if (implementers.Any())
                {
                    connectedClasses.Add(intfId);
                    foreach (var impl in implementers)
                    {
                        connectedClasses.Add(SanitizeId(impl.Name));
                    }
                }
            }

            // 分離有連接和獨立的類別
            var connectedControllers = controllers.Where(c => connectedClasses.Contains(SanitizeId(c.Name))).ToList();
            var connectedServices = services.Where(s => connectedClasses.Contains(SanitizeId(s.Name))).ToList();
            var connectedModels = mainModels.Where(m => connectedClasses.Contains(SanitizeId(m.Name))).ToList();

            var independentControllers = controllers.Where(c => !connectedClasses.Contains(SanitizeId(c.Name))).ToList();
            var independentServices = services.Where(s => !connectedClasses.Contains(SanitizeId(s.Name))).ToList();
            var independentModels = mainModels.Where(m => !connectedClasses.Contains(SanitizeId(m.Name))).ToList();

            // 有連接的 Controllers
            if (connectedControllers.Any())
            {
                sb.AppendLine("    %% ===== CONNECTED CONTROLLERS =====");
                sb.AppendLine("    subgraph Controllers[\"🎮 CONTROLLERS (已連接)\"]");
                sb.AppendLine("        direction TB");
                foreach (var controller in connectedControllers)
                {
                    var safeId = SanitizeId(controller.Name);
                    var displayName = controller.Name.Length > 18 
                        ? controller.Name.Replace("Controller", "<br/>Controller")
                        : controller.Name;
                    sb.AppendLine($"        {safeId}[\"<b>{displayName}</b><br/><small>{controller.MethodCount} methods</small>\"]");
                    sb.AppendLine($"        class {safeId} controller");
                }
                sb.AppendLine("    end");
                sb.AppendLine();
            }

            // 有連接的 Services
            if (connectedServices.Any())
            {
                sb.AppendLine("    %% ===== CONNECTED SERVICES =====");
                sb.AppendLine("    subgraph Services[\"⚙️ SERVICES (已連接)\"]");
                sb.AppendLine("        direction TB");
                foreach (var service in connectedServices)
                {
                    var safeId = SanitizeId(service.Name);
                    var displayName = service.Name.Length > 18 
                        ? service.Name.Replace("Service", "<br/>Service")
                        : service.Name;
                    sb.AppendLine($"        {safeId}[\"<b>{displayName}</b><br/><small>{service.MethodCount}m, {service.PropertyCount}p</small>\"]");
                    sb.AppendLine($"        class {safeId} service");
                }
                sb.AppendLine("    end");
                sb.AppendLine();
            }

            // 有連接的 Models
            if (connectedModels.Any())
            {
                sb.AppendLine("    %% ===== CONNECTED MODELS =====");
                sb.AppendLine("    subgraph Models[\"📦 MODELS (已連接)\"]");
                sb.AppendLine("        direction TB");
                foreach (var model in connectedModels)
                {
                    var safeId = SanitizeId(model.Name);
                    var displayName = model.Name.Length > 20 
                        ? model.Name.Replace("DB", "<br/>DB").Replace("Info", "<br/>Info").Replace("Model", "<br/>Model")
                        : model.Name;
                    sb.AppendLine($"        {safeId}[\"<b>{displayName}</b><br/><small>{model.PropertyCount} properties</small>\"]");
                    sb.AppendLine($"        class {safeId} model");
                }
                sb.AppendLine("    end");
                sb.AppendLine();
            }

            // Interfaces
            if (interfaces.Any())
            {
                sb.AppendLine("    %% ===== INTERFACES =====");
                sb.AppendLine("    subgraph Interfaces[\"🔌 INTERFACES\"]");
                sb.AppendLine("        direction TB");
                foreach (var intf in interfaces)
                {
                    var safeId = SanitizeId(intf.Name);
                    sb.AppendLine($"        {safeId}{{\"<b>{intf.Name}</b><br/><small>{intf.MethodCount}m, {intf.PropertyCount}p</small>\"}}");
                    sb.AppendLine($"        class {safeId} interface");
                }
                sb.AppendLine("    end");
                sb.AppendLine();
            }

            // 關聯關係
            sb.AppendLine("    %% ===== RELATIONSHIPS =====");
            if (connectedControllers.Any() && connectedServices.Any())
            {
                sb.AppendLine("    Controllers -.-> Services");
            }
            if (connectedServices.Any() && connectedModels.Any())
            {
                sb.AppendLine("    Services -.-> Models");
            }
            if (connectedServices.Any() && interfaces.Any())
            {
                sb.AppendLine("    Services -.-> Interfaces");
            }
            sb.AppendLine();

            sb.AppendLine("    %% Controller to Service");
            foreach (var controller in connectedControllers)
            {
                var ctrlId = SanitizeId(controller.Name);
                var usedServices = connectedServices.Where(s =>
                    controller.Name.Replace("Controller", "").Contains(s.Name.Replace("Service", ""))
                ).Take(2);

                foreach (var service in usedServices)
                {
                    var svcId = SanitizeId(service.Name);
                    sb.AppendLine($"    {ctrlId} ==>|uses| {svcId}");
                }
            }
            sb.AppendLine();

            sb.AppendLine("    %% Service to Model");
            foreach (var service in connectedServices.Take(8))
            {
                var svcId = SanitizeId(service.Name);
                var relatedModels = connectedModels.Where(m =>
                    service.Name.Contains(m.Name.Replace("DB", "").Replace("Info", "").Replace("Model", ""))
                ).Take(2);

                foreach (var model in relatedModels)
                {
                    var mdlId = SanitizeId(model.Name);
                    sb.AppendLine($"    {svcId} ==>|data| {mdlId}");
                }
            }
            sb.AppendLine();

            sb.AppendLine("    %% Interface Implementation");
            foreach (var intf in interfaces.Take(3))
            {
                var intfId = SanitizeId(intf.Name);
                var implementers = structure.Classes
                    .Where(c => c.Interfaces.Contains(intf.Name))
                    .Take(3);

                foreach (var impl in implementers)
                {
                    var implId = SanitizeId(impl.Name);
                    if (connectedClasses.Contains(implId))
                    {
                        sb.AppendLine($"    {implId} -.->|impl| {intfId}");
                    }
                }
            }
            sb.AppendLine();

            // ✅ 獨立類別 - 二維陣列排列（每行 3 個）
            var allIndependent = new List<(string type, string name, string id, int methods, int properties)>();
            
            foreach (var controller in independentControllers)
            {
                allIndependent.Add(("controller", controller.Name, SanitizeId(controller.Name), controller.MethodCount, 0));
            }
            foreach (var service in independentServices)
            {
                allIndependent.Add(("service", service.Name, SanitizeId(service.Name), service.MethodCount, service.PropertyCount));
            }
            foreach (var model in independentModels)
            {
                allIndependent.Add(("model", model.Name, SanitizeId(model.Name), 0, model.PropertyCount));
            }

            if (allIndependent.Any())
            {
                sb.AppendLine("    %% ===== INDEPENDENT CLASSES (二維陣列排列) =====");
                sb.AppendLine("    subgraph Independent[\"📦 獨立類別 (無連接)\"]");
                sb.AppendLine("        direction TB");
                
                // ✅ 每 3 個一行，使用 subgraph 強制水平排列
                const int itemsPerRow = 3;
                int rowCount = (int)Math.Ceiling(allIndependent.Count / (double)itemsPerRow);
                
                for (int row = 0; row < rowCount; row++)
                {
                    var rowItems = allIndependent.Skip(row * itemsPerRow).Take(itemsPerRow).ToList();
                    
                    if (rowItems.Count > 1)
                    {
                        // 創建一個水平 subgraph
                        sb.AppendLine($"        subgraph Row{row}[\" \"]");
                        sb.AppendLine("            direction LR");
                        
                        foreach (var item in rowItems)
                        {
                            var displayName = item.name.Length > 18
                                ? item.name.Replace("Controller", "<br/>Controller")
                                           .Replace("Service", "<br/>Service")
                                           .Replace("DB", "<br/>DB")
                                : item.name;
                            
                            string stats = item.type switch
                            {
                                "controller" => $"{item.methods} methods",
                                "service" => $"{item.methods}m, {item.properties}p",
                                "model" => $"{item.properties} properties",
                                _ => ""
                            };
                            
                            sb.AppendLine($"            {item.id}[\"<b>{displayName}</b><br/><small>{stats}</small>\"]");
                            sb.AppendLine($"            class {item.id} independent");
                        }
                        
                        sb.AppendLine("        end");
                    }
                    else if (rowItems.Count == 1)
                    {
                        // 單個項目直接放置
                        var item = rowItems[0];
                        var displayName = item.name.Length > 18
                            ? item.name.Replace("Controller", "<br/>Controller")
                                       .Replace("Service", "<br/>Service")
                                       .Replace("DB", "<br/>DB")
                            : item.name;
                        
                        string stats = item.type switch
                        {
                            "controller" => $"{item.methods} methods",
                            "service" => $"{item.methods}m, {item.properties}p",
                            "model" => $"{item.properties} properties",
                            _ => ""
                        };
                        
                        sb.AppendLine($"        {item.id}[\"<b>{displayName}</b><br/><small>{stats}</small>\"]");
                        sb.AppendLine($"        class {item.id} independent");
                    }
                }
                
                sb.AppendLine("    end");
                sb.AppendLine();
            }

            sb.AppendLine("```");
            return sb.ToString();
        }

        private string BuildMermaidHtml(string mermaidCode, string baseUrl)
        {
            return $@"
<!DOCTYPE html>
<html lang=""zh-TW"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>NIBankECheck 類別關聯圖</title>
    <script src=""https://cdn.jsdelivr.net/npm/mermaid@10/dist/mermaid.min.js""></script>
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
            padding: 30px;
            max-width: 1400px;
            margin: 0 auto;
        }}
        h1 {{
            color: #333;
            border-bottom: 3px solid #1976d2;
            padding-bottom: 10px;
            margin-top: 0;
        }}
        .toolbar {{
            margin: 20px 0;
            padding: 15px;
            background-color: #f9f9f9;
            border-radius: 4px;
        }}
        .toolbar a {{
            display: inline-block;
            margin-right: 10px;
            margin-bottom: 10px;
            padding: 8px 16px;
            background-color: #1976d2;
            color: white;
            text-decoration: none;
            border-radius: 4px;
        }}
        .toolbar a:hover {{
            background-color: #1565c0;
        }}
        .toolbar a.download {{
            background-color: #4caf50;
        }}
        .toolbar a.download:hover {{
            background-color: #45a049;
        }}
        .legend {{
            margin: 20px 0;
            padding: 15px;
            background-color: #fff3e0;
            border-left: 4px solid #f57c00;
            border-radius: 4px;
        }}
        .legend-item {{
            display: inline-block;
            margin-right: 20px;
            padding: 5px 10px;
            border-radius: 4px;
            font-size: 14px;
        }}
        .legend-controller {{ background-color: #e3f2fd; }}
        .legend-service {{ background-color: #fff3e0; }}
        .legend-model {{ background-color: #f3e5f5; }}
        .legend-interface {{ background-color: #e8f5e9; }}
        .legend-independent {{ background-color: #fff9c4; }}
        #mermaid-diagram {{
            text-align: center;
            margin: 30px 0;
            overflow-x: auto;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>🏗️ NIBankECheck 類別關聯結構圖</h1>
        
        <div class=""toolbar"">
            <a href=""{baseUrl}/api/Documentation/classes/tree"">📄 ASCII 樹狀圖</a>
            <a href=""{baseUrl}/api/Documentation/classes/mermaid"">📊 Mermaid 原始碼</a>
            <a href=""{baseUrl}/api/Documentation/classes/markdown"">📝 Markdown 報告</a>
            <a href=""{baseUrl}/api/Documentation/classes"">🔍 JSON 資料</a>
            <a href=""{baseUrl}/api/Documentation/classes/visual/download"" class=""download"">💾 下載此 HTML</a>
        </div>

        <div class=""legend"">
            <strong>圖例：</strong>
            <span class=""legend-item legend-controller"">🎮 控制器</span>
            <span class=""legend-item legend-service"">⚙️ 服務</span>
            <span class=""legend-item legend-model"">📦 模型</span>
            <span class=""legend-item legend-interface"">🔌 介面</span>
            <span class=""legend-item legend-independent"">📦 獨立類別</span>
        </div>

        <div id=""mermaid-diagram"">
            <pre class=""mermaid"">
{System.Security.SecurityElement.Escape(mermaidCode.Replace("```mermaid", "").Replace("```", "").Trim())}
            </pre>
        </div>

        <div style=""margin-top: 30px; padding: 15px; background-color: #e3f2fd; border-radius: 4px;"">
            <h3>📖 說明</h3>
            <ul>
                <li><strong>實線箭頭 (→)</strong>：直接使用關係 (Controller 使用 Service)</li>
                <li><strong>虛線箭頭 (⇢)</strong>：資料操作關係 (Service 操作 Model)</li>
                <li><strong>虛線箭頭 (⇢)</strong>：介面實作關係</li>
            </ul>
            <p><strong>產生時間：</strong>{DateTime.Now:yyyy-MM-dd HH:mm:ss}</p>
        </div>
    </div>

    <script>
        mermaid.initialize({{ 
            startOnLoad: true,
            theme: 'default',
            flowchart: {{
                useMaxWidth: true,
                htmlLabels: true,
                curve: 'basis'
            }}
        }});
    </script>
</body>
</html>";
}
    } // ← 最後一行是 }
}

#endregion
