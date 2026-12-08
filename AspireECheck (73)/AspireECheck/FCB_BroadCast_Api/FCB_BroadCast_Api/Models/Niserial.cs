using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("niserial")]
    public partial class Niserial
    {
        [Key]
        [Column("companyno")]
        [StringLength(10)]
        public string Companyno { get; set; } = null!;
        [Key]
        [Column("accountno")]
        [StringLength(20)]
        [Unicode(false)]
        public string Accountno { get; set; } = null!;
        [Key]
        [Column("serialno")]
        [StringLength(10)]
        public string Serialno { get; set; } = null!;
        [Column("inputdate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Inputdate { get; set; }
    }
}
