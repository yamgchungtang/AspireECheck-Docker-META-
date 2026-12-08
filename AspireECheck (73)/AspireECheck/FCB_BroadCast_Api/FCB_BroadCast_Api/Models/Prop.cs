using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("prop")]
    public partial class Prop
    {
        [Key]
        [Column("nitype")]
        [StringLength(20)]
        [Unicode(false)]
        public string Nitype { get; set; } = null!;
        [Key]
        [Column("nitypename")]
        [StringLength(20)]
        public string Nitypename { get; set; } = null!;
        [Column("nitypevalue")]
        [StringLength(255)]
        public string? Nitypevalue { get; set; }
        [Column("niglob")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Niglob { get; set; }
    }
}
