using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("jourtotlcn")]
    public partial class Jourtotlcn
    {
        [Key]
        [Column("serial")]
        public long Serial { get; set; }
        [Column("slmainid")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Slmainid { get; set; }
        [Column("slsealno")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Slsealno { get; set; }
        [Column("slunique")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Slunique { get; set; }
        [Column("recordid")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Recordid { get; set; }
        [Column("slgroup")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Slgroup { get; set; }
        [Column("grule")]
        [StringLength(5)]
        [Unicode(false)]
        public string? Grule { get; set; }
        [Column("optype")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Optype { get; set; }
        [Column("sluser")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Sluser { get; set; }
        [Column("sludate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Sludate { get; set; }
        [Column("slutime")]
        [StringLength(8)]
        [Unicode(false)]
        public string? Slutime { get; set; }
        [Column("pass")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Pass { get; set; }
        [Column("slpasser")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Slpasser { get; set; }
        [Column("slpdate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Slpdate { get; set; }
        [Column("slptime")]
        [StringLength(8)]
        [Unicode(false)]
        public string? Slptime { get; set; }
        [Column("nibranch")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Nibranch { get; set; }
        [Column("slimgtype")]
        [StringLength(24)]
        [Unicode(false)]
        public string? Slimgtype { get; set; }
        [Column("tag1")]
        [StringLength(120)]
        [Unicode(false)]
        public string? Tag1 { get; set; }
        [Column("tagvalue1")]
        [StringLength(120)]
        [Unicode(false)]
        public string? Tagvalue1 { get; set; }
        [Column("tag2")]
        [StringLength(120)]
        [Unicode(false)]
        public string? Tag2 { get; set; }
        [Column("tagvalue2")]
        [StringLength(256)]
        [Unicode(false)]
        public string? Tagvalue2 { get; set; }
        [Column("tag3")]
        [StringLength(120)]
        [Unicode(false)]
        public string? Tag3 { get; set; }
        [Column("tagvalue3")]
        [StringLength(256)]
        [Unicode(false)]
        public string? Tagvalue3 { get; set; }
        [Column("tag4")]
        [StringLength(150)]
        [Unicode(false)]
        public string? Tag4 { get; set; }
        [Column("tagvalue4")]
        [StringLength(256)]
        [Unicode(false)]
        public string? Tagvalue4 { get; set; }
        [Column("remark")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Remark { get; set; }
        [Column("res1")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Res1 { get; set; }
        [Column("res2")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Res2 { get; set; }
        [Column("res3")]
        [StringLength(60)]
        [Unicode(false)]
        public string? Res3 { get; set; }
        [Column("res4")]
        [StringLength(20)]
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
        [Column("slcuser")]
        [StringLength(30)]
        public string? Slcuser { get; set; }
        [Column("slcpasser")]
        [StringLength(30)]
        public string? Slcpasser { get; set; }
    }
}
