using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Keyless]
    [Table("errorcode_mapping")]
    public partial class ErrorcodeMapping
    {
        [Column("optype")]
        [StringLength(20)]
        [Unicode(false)]
        public string Optype { get; set; } = null!;
        [Column("code")]
        [StringLength(8)]
        [Unicode(false)]
        public string Code { get; set; } = null!;
        [Column("message")]
        [StringLength(100)]
        public string? Message { get; set; }
        [Column("res1")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res1 { get; set; }
        [Column("res2")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res2 { get; set; }
        [Column("res3")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res3 { get; set; }
    }
}
