using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NIAdminV1.Identity.Models
{
    /// <summary>
    /// 通用的數位字典
    /// </summary>
    [Table("NIDictionary")]
    [Index("Key", Name = "IX_NIDictionary_Key")]
    [Index("Volumn", Name = "IX_NIDictionary_Volumn")]
    public partial class NIDictionary
    {
        public Int64 Id { get; set; }
        /// <summary>
        /// 卷
        /// </summary>
        [StringLength(500)]

        public string? Volumn { get; set; }
        /// <summary>
        /// 鍵
        /// </summary>


        public string? Key { get; set; }
        /// <summary>
        /// 值
        /// </summary>

        public string? Value { get; set; }

        //[DeleteBehavior(DeleteBehavior.SetNull)]
        //public List<NIDictionary>? Children { get; set; } = new List<NIDictionary>();   

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }

    }
}
