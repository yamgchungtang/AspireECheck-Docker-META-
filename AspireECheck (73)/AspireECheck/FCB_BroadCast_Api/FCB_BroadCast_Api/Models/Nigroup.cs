using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("nigroup")]
    public partial class Nigroup
    {
        [Key]
        [Column("nirole")]
        [StringLength(100)]
        public string Nirole { get; set; } = null!;
        [Column("nigroup")]
        [StringLength(512)]
        public string? Nigroup1 { get; set; }
        [Column("hiddenflag")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Hiddenflag { get; set; }
        [Column("niroletype")]
        [StringLength(3)]
        [Unicode(false)]
        public string? Niroletype { get; set; }
    }
}
