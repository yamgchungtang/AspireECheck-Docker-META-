using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Keyless]
    [Table("jourtotl_doc")]
    public partial class JourtotlDoc
    {
        [Column("nilobid")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Nilobid { get; set; }
        [Column("optype")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Optype { get; set; }
        [Column("pass")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Pass { get; set; }
        [Column("slpasser")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Slpasser { get; set; }
        [Column("slpdate")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Slpdate { get; set; }
        [Column("sealset")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Sealset { get; set; }
        [Column("seal")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Seal { get; set; }
        [Column("tag")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Tag { get; set; }
        [Column("newvalue")]
        [StringLength(250)]
        public string? Newvalue { get; set; }
        [Column("oldvalue")]
        [StringLength(250)]
        public string? Oldvalue { get; set; }
        [Column("datetime")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Datetime { get; set; }
        [Column("operator")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Operator { get; set; }
        [Column("sealsetu")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Sealsetu { get; set; }
        [Column("sealu")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Sealu { get; set; }
        [Column("res1")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Res1 { get; set; }
        [Column("res2")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Res2 { get; set; }
        [Column("res3")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Res3 { get; set; }
        [Column("res4")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Res4 { get; set; }
        [Column("res5")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Res5 { get; set; }
        [Column("res6")]
        [StringLength(60)]
        [Unicode(false)]
        public string? Res6 { get; set; }
    }
}
