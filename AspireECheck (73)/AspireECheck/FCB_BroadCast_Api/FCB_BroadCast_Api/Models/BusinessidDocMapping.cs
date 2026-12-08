using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("businessidDoc_mapping")]
    public partial class BusinessidDocMapping
    {
        [Key]
        [Column("mcode")]
        [StringLength(5)]
        [Unicode(false)]
        public string Mcode { get; set; } = null!;
        [Column("mname")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Mname { get; set; }
        [StringLength(100)]
        [Unicode(false)]
        public string? AccGroup { get; set; }
    }
}
