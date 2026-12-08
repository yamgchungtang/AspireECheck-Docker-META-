using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("nipdata")]
    public partial class Nipdatum
    {
        [Key]
        [Column("niid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Niid { get; set; } = null!;
        [Column("niname")]
        [StringLength(250)]
        public string? Niname { get; set; }
        [Column("nidate")]
        public int? Nidate { get; set; }
        [Column("res1")]
        [StringLength(25)]
        [Unicode(false)]
        public string? Res1 { get; set; }
        [Column("res2")]
        [StringLength(25)]
        [Unicode(false)]
        public string? Res2 { get; set; }
        [Column("res3")]
        [StringLength(25)]
        [Unicode(false)]
        public string? Res3 { get; set; }
        [Column("res4")]
        [StringLength(250)]
        [Unicode(false)]
        public string? Res4 { get; set; }
    }
}
