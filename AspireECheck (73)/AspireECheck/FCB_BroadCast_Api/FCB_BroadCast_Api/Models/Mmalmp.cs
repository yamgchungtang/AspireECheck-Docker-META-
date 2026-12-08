using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("mmalmp")]
    public partial class Mmalmp
    {
        [Key]
        [Column("nislid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Nislid { get; set; } = null!;
        [Key]
        [Column("nimainid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Nimainid { get; set; } = null!;
        [Key]
        [Column("niformat")]
        [StringLength(3)]
        [Unicode(false)]
        public string Niformat { get; set; } = null!;
        [Column("nicdate")]
        public int? Nicdate { get; set; }
        [Column("nictime")]
        [StringLength(9)]
        [Unicode(false)]
        public string? Nictime { get; set; }
        [Column("nistatus")]
        [StringLength(5)]
        [Unicode(false)]
        public string? Nistatus { get; set; }
        [Column("nicuser")]
        [StringLength(12)]
        [Unicode(false)]
        public string? Nicuser { get; set; }
        [Column("nimdate")]
        public int? Nimdate { get; set; }
        [Column("nimtime")]
        [StringLength(9)]
        [Unicode(false)]
        public string? Nimtime { get; set; }
    }
}
