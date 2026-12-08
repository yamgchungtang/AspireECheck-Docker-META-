using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Keyless]
    [Table("doctype_mapping")]
    public partial class DoctypeMapping
    {
        [Column("code")]
        [StringLength(3)]
        [Unicode(false)]
        public string Code { get; set; } = null!;
        [Column("name")]
        [StringLength(50)]
        public string? Name { get; set; }
    }
}
