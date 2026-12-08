using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("accessto")]
    public partial class Accessto
    {
        [Key]
        [Column("nigroup")]
        [StringLength(50)]
        public string Nigroup { get; set; } = null!;
        [Column("niright")]
        [StringLength(256)]
        [Unicode(false)]
        public string? Niright { get; set; }
        [Column("code")]
        [StringLength(3)]
        [Unicode(false)]
        public string? Code { get; set; }
        [Column("hiddenflag")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Hiddenflag { get; set; }
    }
}
