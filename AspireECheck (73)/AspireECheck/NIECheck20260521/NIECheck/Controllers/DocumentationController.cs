using Microsoft.AspNetCore.Mvc;
using NIECheck.Models;
using NIECheck.Services;
using System.Text;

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
        private readonly ILogger<DocumentationController> _logger;

        /// <summary>
        /// 建構子
        /// </summary>
        /// <param name="pdfGenerator">PDF 產生器服務</param>
        /// <param name="environment">主機環境資訊</param>
        /// <param name="logger">日誌記錄器</param>
        public DocumentationController(
            SwaggerPdfGenerator pdfGenerator,
            IWebHostEnvironment environment,
            ILogger<DocumentationController> logger)
        {
            _environment = environment;
            _pdfGenerator = pdfGenerator;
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
        public IActionResult GetStatus()
        {
            return Ok(new
            {
                service = "SwaggerPdfGenerator",
                status = "ready",
                timestamp = DateTime.Now
            });
        }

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
        public IActionResult GetProjectStructure()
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
        public IActionResult GetProjectStructureAsTree()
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
        public IActionResult GetProjectStructureAsMarkdown()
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
        public IActionResult DownloadProjectStructure()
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
            [FromQuery] string filePattern = "*.cs")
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
        public IActionResult GetProjectStatistics()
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
