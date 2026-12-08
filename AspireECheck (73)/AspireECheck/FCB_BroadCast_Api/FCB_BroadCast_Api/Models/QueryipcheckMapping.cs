using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Keyless]
    [Table("queryipcheck_mapping")]
    public partial class QueryipcheckMapping
    {
        [Column("code")]
        [StringLength(20)]
        [Unicode(false)]
        public string Code { get; set; } = null!;
        [Column("name")]
        [StringLength(50)]
        public string? Name { get; set; }
        [Column("apid")]
        [StringLength(20)]
        public string? Apid { get; set; }
    }
}
