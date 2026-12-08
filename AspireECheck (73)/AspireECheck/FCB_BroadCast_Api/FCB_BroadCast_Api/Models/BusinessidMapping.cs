using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("businessid_mapping")]
    public partial class BusinessidMapping
    {
        [Key]
        [Column("code")]
        [StringLength(10)]
        [Unicode(false)]
        public string Code { get; set; } = null!;
        [Column("name")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Name { get; set; }
        [Column("type")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Type { get; set; }
        [Column("nBranch")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NBranch { get; set; }
        [Column("nSubj")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NSubj { get; set; }
        [Column("nAcc")]
        [StringLength(2)]
        [Unicode(false)]
        public string? NAcc { get; set; }
        [Column("nCheck")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NCheck { get; set; }
        [Column("nExt")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NExt { get; set; }
        [Column("nCheckformat")]
        [StringLength(2)]
        [Unicode(false)]
        public string? NCheckformat { get; set; }
        [Column("mcode")]
        [StringLength(4)]
        [Unicode(false)]
        public string? Mcode { get; set; }
        [Column("mname")]
        [StringLength(200)]
        public string? Mname { get; set; }
        [StringLength(20)]
        [Unicode(false)]
        public string? DocCode { get; set; }
        [StringLength(15)]
        [Unicode(false)]
        public string? DocBarCode { get; set; }
        [StringLength(1)]
        [Unicode(false)]
        public string? DocMode { get; set; }
    }
}
