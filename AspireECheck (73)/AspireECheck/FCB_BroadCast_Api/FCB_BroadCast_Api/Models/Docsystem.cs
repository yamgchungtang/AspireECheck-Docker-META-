using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("docsystem")]
    public partial class Docsystem
    {
        [Key]
        [Column("nilobid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Nilobid { get; set; } = null!;
        [Key]
        [Column("niver")]
        [StringLength(3)]
        [Unicode(false)]
        public string Niver { get; set; } = null!;
        [Column("nilob")]
        public byte[]? Nilob { get; set; }
        [Column("nisec")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Nisec { get; set; }
        [Column("nismode")]
        [StringLength(2)]
        [Unicode(false)]
        public string? Nismode { get; set; }
        [Column("nipath")]
        [StringLength(255)]
        [Unicode(false)]
        public string? Nipath { get; set; }
        [Column("nilocktime")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Nilocktime { get; set; }
        [Column("nilockuser")]
        [StringLength(12)]
        [Unicode(false)]
        public string? Nilockuser { get; set; }
        [Column("nisize")]
        public long? Nisize { get; set; }
        [Column("nilobhash")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Nilobhash { get; set; }
        [Column("niacl")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Niacl { get; set; }
        [Column("ninode")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Ninode { get; set; }
        [Column("niflow")]
        [StringLength(8)]
        [Unicode(false)]
        public string? Niflow { get; set; }
        [Column("nistatus")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Nistatus { get; set; }
    }
}
