using Microsoft.AspNetCore.Mvc;
using NIECheck.Models;
using NIECheck.Services;
using NIECheckCommon.Pdf;
using NIECheckCommon.Services;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace NIECheck.Controllers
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

                var fileName = $"NIECheck-API-Docs-{DateTime.Now:yyyyMMdd-HHmmss}.pdf";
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
        private async Task<IActionResult> DownloadCustomPdf([FromQuery] bool includeModels = true, CancellationToken ct = default)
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
                var bom = _sbomGenerator.Generate("NIECheck");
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
                var bom = _sbomGenerator.Generate("NIECheck");
                var json = JsonSerializer.Serialize(bom, new JsonSerializerOptions { WriteIndented = true });
                var bytes = Encoding.UTF8.GetBytes(json);
                var fileName = $"NIECheck-sbom-{DateTime.Now:yyyyMMdd-HHmmss}.cdx.json";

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
                var bom = _sbomGenerator.Generate("NIECheck");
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
    }

    
}
