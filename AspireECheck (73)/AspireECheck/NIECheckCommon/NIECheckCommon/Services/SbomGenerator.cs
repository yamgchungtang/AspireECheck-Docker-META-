using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NIECheckCommon.Services
{
    // 依執行中組件旁的 *.deps.json（.NET SDK 建置/發布時自動產生，記錄了完整的相依套件解析結果，
    // 含 transitive 相依）產生 CycloneDX 1.5 格式的軟體物料清單 (SBOM)。
    //
    // 為什麼讀 deps.json 而不是解析 .csproj 或呼叫 dotnet CLI：
    // 1. deps.json 反映的是「這個正在跑的程式實際解析、鎖定的版本」——包含所有 transitive 相依，
    //    這是 NuGet 還原時就算好的最終結果，不用自己重新做一次版本解析。
    // 2. .csproj 裡的 PackageReference 版本可能只是範圍或最低版本，且完全不含 transitive 相依。
    // 3. 伺服器上通常沒裝 .NET SDK（只有執行期），呼叫 dotnet CLI 不可靠；deps.json 只要應用程式
    //    有建置/發布過就一定存在，純讀檔案，不需要额外裝任何工具。
    //
    // 純 BCL（System.IO / System.Reflection / System.Text.Json），不依賴任何原生／非 WASM 相容套件，
    // 所以放在 WASM-safe 的 NIECheckCommon，而不是拉了 twPDF/SkiaSharp 等原生相依的 NIECheckCommon.Pdf。
    //
    // 只實作 SBOM 端點會用到的 CycloneDX 1.5 欄位子集，不是完整規格實作。完整規格見
    // https://cyclonedx.org/docs/1.5/json/ 。

    /// <summary>
    /// 從執行中應用程式自己的 <c>*.deps.json</c> 產生 CycloneDX 1.5 SBOM。
    /// </summary>
    public class SbomGenerator
    {
        /// <summary>
        /// 產生目前執行中應用程式的 CycloneDX SBOM。
        /// </summary>
        /// <param name="applicationName">SBOM metadata 裡標示的應用程式名稱（例如 "NIECheck"），
        /// 同時用來從 deps.json 的相依清單裡排除「應用程式自己」，避免它同時出現在 metadata.component
        /// 又出現在 components 清單裡。</param>
        /// <param name="applicationVersion">應用程式版本；沒指定的話用進入點組件的 AssemblyVersion，
        /// 兩者都沒有就填 "1.0.0"。</param>
        /// <exception cref="InvalidOperationException">找不到進入點組件時擲回。</exception>
        /// <exception cref="FileNotFoundException">找不到對應的 deps.json 時擲回——通常代表應用程式
        /// 只還原過（dotnet restore）沒有真的建置/發布過。</exception>
        public CycloneDxBom Generate(string applicationName, string? applicationVersion = null)
        {
            var entryAssembly = Assembly.GetEntryAssembly()
                ?? throw new InvalidOperationException("找不到進入點組件 (Assembly.GetEntryAssembly() 回傳 null)，無法定位 deps.json。");

            var depsJsonPath = Path.ChangeExtension(entryAssembly.Location, ".deps.json");
            if (!File.Exists(depsJsonPath))
            {
                throw new FileNotFoundException(
                    $"找不到 {Path.GetFileName(depsJsonPath)}。這個檔案是 .NET SDK 建置/發布時自動產生的完整相依" +
                    "套件解析結果，只有真的建置/發布過才會存在，請確認部署時有一併包含這個檔案。",
                    depsJsonPath);
            }

            using var stream = File.OpenRead(depsJsonPath);
            using var doc = JsonDocument.Parse(stream);

            var components = new List<CycloneDxComponent>();

            if (doc.RootElement.TryGetProperty("libraries", out var libraries))
            {
                foreach (var lib in libraries.EnumerateObject())
                {
                    // key 格式固定是「套件名稱/版本」，例如 "Microsoft.EntityFrameworkCore/10.0.9"。
                    var slashIndex = lib.Name.LastIndexOf('/');
                    if (slashIndex < 0) continue;

                    var name = lib.Name[..slashIndex];
                    var version = lib.Name[(slashIndex + 1)..];

                    // type 是 "package"（真正的 NuGet 套件）或 "project"（方案內的專案參照，例如
                    // NIECheckCommon、NIECheckCommon.Pdf、twPDF，或應用程式自己）。
                    var libType = lib.Value.TryGetProperty("type", out var typeEl) ? typeEl.GetString() : null;

                    if (string.Equals(libType, "project", StringComparison.OrdinalIgnoreCase))
                    {
                        // 應用程式自己（跟 applicationName 同名）放進 metadata.component，不重複列進 components。
                        if (string.Equals(name, applicationName, StringComparison.OrdinalIgnoreCase)) continue;

                        components.Add(new CycloneDxComponent
                        {
                            Type = "application",
                            Name = name,
                            Version = version,
                            BomRef = $"project:{name}@{version}",
                        });
                        continue;
                    }

                    var purl = $"pkg:nuget/{Uri.EscapeDataString(name)}@{Uri.EscapeDataString(version)}";
                    components.Add(new CycloneDxComponent
                    {
                        Type = "library",
                        Name = name,
                        Version = version,
                        Purl = purl,
                        BomRef = purl,
                    });
                }
            }

            components = components
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Version, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new CycloneDxBom
            {
                SerialNumber = $"urn:uuid:{Guid.NewGuid()}",
                Metadata = new CycloneDxMetadata
                {
                    Timestamp = DateTime.UtcNow,
                    Component = new CycloneDxComponent
                    {
                        Type = "application",
                        Name = applicationName,
                        Version = applicationVersion ?? entryAssembly.GetName().Version?.ToString() ?? "1.0.0",
                        BomRef = $"project:{applicationName}",
                    },
                },
                Components = components,
            };
        }
    }

    /// <summary>CycloneDX 1.5 BOM 文件根節點（僅此端點會用到的欄位子集）。</summary>
    public class CycloneDxBom
    {
        [JsonPropertyName("bomFormat")]
        public string BomFormat { get; set; } = "CycloneDX";

        [JsonPropertyName("specVersion")]
        public string SpecVersion { get; set; } = "1.5";

        [JsonPropertyName("serialNumber")]
        public string SerialNumber { get; set; } = "";

        [JsonPropertyName("version")]
        public int Version { get; set; } = 1;

        [JsonPropertyName("metadata")]
        public CycloneDxMetadata Metadata { get; set; } = new();

        [JsonPropertyName("components")]
        public List<CycloneDxComponent> Components { get; set; } = new();
    }

    /// <summary>CycloneDX metadata 區塊：描述這份 SBOM 本身是在描述哪個應用程式。</summary>
    public class CycloneDxMetadata
    {
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("component")]
        public CycloneDxComponent Component { get; set; } = new();
    }

    /// <summary>CycloneDX 元件（一個 NuGet 套件、一個內部專案參照，或應用程式本身）。</summary>
    public class CycloneDxComponent
    {
        /// <summary>CycloneDX 元件型別，例如 "library"（NuGet 套件）或 "application"（內部專案／應用程式本身）。</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = "library";

        [JsonPropertyName("bom-ref")]
        public string BomRef { get; set; } = "";

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("version")]
        public string Version { get; set; } = "";

        /// <summary>Package URL（<see href="https://github.com/package-url/purl-spec"/>）。內部專案參照
        /// 沒有對應的 NuGet 套件，所以是 null。</summary>
        [JsonPropertyName("purl")]
        public string? Purl { get; set; }
    }
}
