using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("BatchDatasystem")]
    public partial class BatchDatasystem
    {
        [Key]
        [Column("nilobid")]
        [StringLength(50)]
        [Unicode(false)]
        public string Nilobid { get; set; } = null!;
        [Column("doctype")]
        [StringLength(15)]
        [Unicode(false)]
        public string Doctype { get; set; } = null!;
        [Column("blobJPG")]
        public byte[]? BlobJpg { get; set; }
        [Column("TXT")]
        [Unicode(false)]
        public string? Txt { get; set; }
        [Column("nicdate")]
        [StringLength(8)]
        [Unicode(false)]
        public string? Nicdate { get; set; }
        [Column("nictime")]
        [StringLength(6)]
        [Unicode(false)]
        public string? Nictime { get; set; }
        [Column("nimdate")]
        [StringLength(8)]
        [Unicode(false)]
        public string? Nimdate { get; set; }
        [Column("nimtime")]
        [StringLength(6)]
        [Unicode(false)]
        public string? Nimtime { get; set; }
        [Column("nicuser")]
        [StringLength(12)]
        [Unicode(false)]
        public string? Nicuser { get; set; }
        [StringLength(20)]
        [Unicode(false)]
        public string? DocCode { get; set; }
        [StringLength(10)]
        [Unicode(false)]
        public string? DocBarCode { get; set; }
        [StringLength(8)]
        [Unicode(false)]
        public string? DocMode { get; set; }
        [Column("nistatus")]
        [StringLength(3)]
        [Unicode(false)]
        public string? Nistatus { get; set; }
    }
}
