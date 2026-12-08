namespace NIBankECheck.Models
{
    /// <summary>
    /// 專案結構資料模型
    /// </summary>
    public class ProjectStructure
    {
        /// <summary>
        /// 專案名稱
        /// </summary>
        public string ProjectName { get; set; } = string.Empty;

        /// <summary>
        /// 專案根目錄路徑
        /// </summary>
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// 產生時間
        /// </summary>
        public DateTime GeneratedAt { get; set; }

        /// <summary>
        /// 資料夾清單
        /// </summary>
        public List<FolderInfo> Folders { get; set; } = new();

        /// <summary>
        /// 根目錄檔案清單
        /// </summary>
        public List<string> RootFiles { get; set; } = new();
    }

    /// <summary>
    /// 資料夾資訊
    /// </summary>
    public class FolderInfo
    {
        /// <summary>
        /// 資料夾名稱
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 相對路徑
        /// </summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>
        /// 檔案清單
        /// </summary>
        public List<ProjectStructureFileInfo> Files { get; set; } = new();

        /// <summary>
        /// 子資料夾清單
        /// </summary>
        public List<FolderInfo> SubFolders { get; set; } = new();
    }

    /// <summary>
    /// 檔案資訊
    /// </summary>
    public class ProjectStructureFileInfo
    {
        /// <summary>
        /// 檔案名稱
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 副檔名
        /// </summary>
        public string Extension { get; set; } = string.Empty;

        /// <summary>
        /// 檔案大小 (bytes)
        /// </summary>
        public long Size { get; set; }

        /// <summary>
        /// 最後修改時間
        /// </summary>
        public DateTime LastModified { get; set; }
    }

    /// <summary>
    /// 類別結構資料模型
    /// </summary>
    public class ClassStructure
    {
        /// <summary>
        /// 專案名稱
        /// </summary>
        public string ProjectName { get; set; } = string.Empty;

        /// <summary>
        /// 產生時間
        /// </summary>
        public DateTime GeneratedAt { get; set; }

        /// <summary>
        /// 類別清單
        /// </summary>
        public List<ClassInfo> Classes { get; set; } = new();

        /// <summary>
        /// 介面清單
        /// </summary>
        public List<InterfaceInfo> Interfaces { get; set; } = new();

        /// <summary>
        /// 列舉清單
        /// </summary>
        public List<EnumInfo> Enums { get; set; } = new();

        /// <summary>
        /// 統計資訊
        /// </summary>
        public ClassStatistics Statistics { get; set; } = new();
    }

    /// <summary>
    /// 類別資訊
    /// </summary>
    public class ClassInfo
    {
        /// <summary>
        /// 類別名稱
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 命名空間
        /// </summary>
        public string Namespace { get; set; } = string.Empty;

        /// <summary>
        /// 完整類型名稱
        /// </summary>
        public string FullName => string.IsNullOrEmpty(Namespace) ? Name : $"{Namespace}.{Name}";

        /// <summary>
        /// 檔案路徑
        /// </summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// 相對路徑
        /// </summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>
        /// 存取修飾詞
        /// </summary>
        public string AccessModifier { get; set; } = string.Empty;

        /// <summary>
        /// 類別修飾詞 (abstract, sealed, static, partial)
        /// </summary>
        public List<string> Modifiers { get; set; } = new();

        /// <summary>
        /// 基底類別
        /// </summary>
        public string? BaseClass { get; set; }

        /// <summary>
        /// 實作的介面
        /// </summary>
        public List<string> Interfaces { get; set; } = new();

        /// <summary>
        /// 類別註解/摘要
        /// </summary>
        public string? XmlSummary { get; set; }

        /// <summary>
        /// 方法數量
        /// </summary>
        public int MethodCount { get; set; }

        /// <summary>
        /// 屬性數量
        /// </summary>
        public int PropertyCount { get; set; }

        /// <summary>
        /// 欄位數量
        /// </summary>
        public int FieldCount { get; set; }

        /// <summary>
        /// 建構子數量
        /// </summary>
        public int ConstructorCount { get; set; }

        /// <summary>
        /// 程式碼行數
        /// </summary>
        public int LineCount { get; set; }
    }

    /// <summary>
    /// 介面資訊
    /// </summary>
    public class InterfaceInfo
    {
        /// <summary>
        /// 介面名稱
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 命名空間
        /// </summary>
        public string Namespace { get; set; } = string.Empty;

        /// <summary>
        /// 檔案路徑
        /// </summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// 繼承的介面
        /// </summary>
        public List<string> BaseInterfaces { get; set; } = new();

        /// <summary>
        /// 方法數量
        /// </summary>
        public int MethodCount { get; set; }

        /// <summary>
        /// 屬性數量
        /// </summary>
        public int PropertyCount { get; set; }
    }

    /// <summary>
    /// 列舉資訊
    /// </summary>
    public class EnumInfo
    {
        /// <summary>
        /// 列舉名稱
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 命名空間
        /// </summary>
        public string Namespace { get; set; } = string.Empty;

        /// <summary>
        /// 檔案路徑
        /// </summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// 列舉值數量
        /// </summary>
        public int ValueCount { get; set; }

        /// <summary>
        /// 列舉值清單
        /// </summary>
        public List<string> Values { get; set; } = new();
    }

    /// <summary>
    /// 類別統計資訊
    /// </summary>
    public class ClassStatistics
    {
        /// <summary>
        /// 總類別數
        /// </summary>
        public int TotalClasses { get; set; }

        /// <summary>
        /// 總介面數
        /// </summary>
        public int TotalInterfaces { get; set; }

        /// <summary>
        /// 總列舉數
        /// </summary>
        public int TotalEnums { get; set; }

        /// <summary>
        /// Abstract 類別數
        /// </summary>
        public int AbstractClasses { get; set; }

        /// <summary>
        /// Sealed 類別數
        /// </summary>
        public int SealedClasses { get; set; }

        /// <summary>
        /// Static 類別數
        /// </summary>
        public int StaticClasses { get; set; }

        /// <summary>
        /// Partial 類別數
        /// </summary>
        public int PartialClasses { get; set; }

        /// <summary>
        /// Controller 類別數
        /// </summary>
        public int Controllers { get; set; }

        /// <summary>
        /// Service 類別數
        /// </summary>
        public int Services { get; set; }

        /// <summary>
        /// Model 類別數
        /// </summary>
        public int Models { get; set; }
    }
}
