using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NIAdminV1.Models
{
    [Index("DName1", Name = "IX_NISynonym_DName1")]
    public class NISynonym
    {
        public Int64 Id { get; set; }
        /// <summary>
        /// Synonym firt
        /// </summary>
        public string? DName1 { get; set; } = "";

        /// <summary>
        /// Description1 0f DName1
        /// </summary>
        public string? Description1 { get; set; } = "";
        /// <summary>
        /// Synonym firt
        /// </summary>
        public string? DName2 { get; set; } = "";
        /// <summary>
        /// Description1 0f DName2
        /// </summary>
        public string? Description2 { get; set; } = "";

        /// <summary>
        /// 用於樂觀鎖(For optimistic locking)
        /// </summary>
        [Timestamp]
        public byte[]? RowRevision { get; set; }
    }
}
