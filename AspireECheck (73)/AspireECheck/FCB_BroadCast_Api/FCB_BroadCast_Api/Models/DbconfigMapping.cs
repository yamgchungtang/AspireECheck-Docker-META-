using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("dbconfig_mapping")]
    public partial class DbconfigMapping
    {
        [Key]
        [Column("code")]
        [StringLength(10)]
        [Unicode(false)]
        public string Code { get; set; } = null!;
        [Column("name")]
        [StringLength(50)]
        public string? Name { get; set; }
        [Column("datasourcename")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Datasourcename { get; set; }
        [Column("datasourcepath")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Datasourcepath { get; set; }
        [Column("encdatapath")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Encdatapath { get; set; }
        [Column("dbconfigpath")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Dbconfigpath { get; set; }
        [StringLength(10)]
        [Unicode(false)]
        public string? YearS { get; set; }
        [StringLength(10)]
        [Unicode(false)]
        public string? YearE { get; set; }
        [Column("nistatus")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Nistatus { get; set; }
    }
}
