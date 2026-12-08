using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("doc")]
    public partial class Doc
    {
        [Key]
        [Column("nilobid")]
        [StringLength(30)]
        [Unicode(false)]
        public string Nilobid { get; set; } = null!;
        [Column("nigroup")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Nigroup { get; set; }
        [Key]
        [Column("niver")]
        [StringLength(3)]
        [Unicode(false)]
        public string Niver { get; set; } = null!;
        [Column("niformat")]
        [StringLength(3)]
        [Unicode(false)]
        public string? Niformat { get; set; }
        [Column("nicdate")]
        public int? Nicdate { get; set; }
        [Column("nictime")]
        [StringLength(9)]
        [Unicode(false)]
        public string? Nictime { get; set; }
        [Column("nimdate")]
        public int? Nimdate { get; set; }
        [Column("nimtime")]
        [StringLength(9)]
        [Unicode(false)]
        public string? Nimtime { get; set; }
        [Column("nicuser")]
        [StringLength(12)]
        [Unicode(false)]
        public string? Nicuser { get; set; }
        [Column("nistatus")]
        [StringLength(5)]
        [Unicode(false)]
        public string? Nistatus { get; set; }
        [Column("nibranch")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Nibranch { get; set; }
        [Column("niaccount")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Niaccount { get; set; }
        [Column("nisubtype")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Nisubtype { get; set; }
        [Column("nitype")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Nitype { get; set; }
        [Column("nicusid")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Nicusid { get; set; }
        [Column("nihash")]
        [StringLength(30)]
        [Unicode(false)]
        public string? Nihash { get; set; }
        [Column("nivdata")]
        [StringLength(120)]
        public string? Nivdata { get; set; }
        [Column("nisdate")]
        public int? Nisdate { get; set; }
        [Column("nistime")]
        [StringLength(9)]
        [Unicode(false)]
        public string? Nistime { get; set; }
        [Column("nivdate")]
        public int? Nivdate { get; set; }
        [Column("niser")]
        [StringLength(50)]
        public string? Niser { get; set; }
        [Column("nicustype")]
        [StringLength(3)]
        public string? Nicustype { get; set; }
        [Column("niacctype")]
        [StringLength(3)]
        public string? Niacctype { get; set; }
        [Column("nicbranch")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Nicbranch { get; set; }
        [Column("nimbranch")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Nimbranch { get; set; }
        [Column("nires1")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Nires1 { get; set; }
        [Column("nires2")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Nires2 { get; set; }
        [Column("nires3")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Nires3 { get; set; }
        [Column("docsubject")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Docsubject { get; set; }
    }
}
