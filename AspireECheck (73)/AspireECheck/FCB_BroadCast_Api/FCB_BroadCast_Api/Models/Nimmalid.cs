using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("nimmalid")]
    public partial class Nimmalid
    {
        [Key]
        [Column("slpersonid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Slpersonid { get; set; } = null!;
        [Key]
        [Column("slmainid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Slmainid { get; set; } = null!;
        [Column("inputdate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Inputdate { get; set; }
        [Column("inputuser")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Inputuser { get; set; }
        [Column("passed")]
        [StringLength(3)]
        [Unicode(false)]
        public string? Passed { get; set; }
        [Column("passdate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Passdate { get; set; }
        [Column("passer")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Passer { get; set; }
        [Column("tomma")]
        [StringLength(3)]
        [Unicode(false)]
        public string? Tomma { get; set; }
        [Column("del")]
        [StringLength(3)]
        [Unicode(false)]
        public string? Del { get; set; }
        [Column("deldate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Deldate { get; set; }
        [Column("deluser")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Deluser { get; set; }
        [Column("delfromip")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Delfromip { get; set; }
        [Column("res1")]
        [StringLength(25)]
        [Unicode(false)]
        public string? Res1 { get; set; }
        [Key]
        [Column("res2")]
        [StringLength(25)]
        [Unicode(false)]
        public string Res2 { get; set; } = null!;
        [Column("res3")]
        [StringLength(25)]
        [Unicode(false)]
        public string Res3 { get; set; } = null!;
        [Column("res4")]
        [StringLength(25)]
        [Unicode(false)]
        public string? Res4 { get; set; }
    }
}
