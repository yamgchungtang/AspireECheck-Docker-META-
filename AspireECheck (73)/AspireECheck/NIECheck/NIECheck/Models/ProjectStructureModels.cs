namespace NIECheck.Models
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
}
