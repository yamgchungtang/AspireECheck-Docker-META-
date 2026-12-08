using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("ftp_mapping")]
    public partial class FtpMapping
    {
        [Key]
        [Column("code")]
        [StringLength(3)]
        [Unicode(false)]
        public string Code { get; set; } = null!;
        [Column("name")]
        [StringLength(50)]
        public string? Name { get; set; }
        [Column("userid")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Userid { get; set; }
        [Column("pwd")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Pwd { get; set; }
        [Column("ftpip")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Ftpip { get; set; }
        [Column("ftpfold")]
        [StringLength(1024)]
        [Unicode(false)]
        public string? Ftpfold { get; set; }
        [Column("port")]
        [StringLength(5)]
        [Unicode(false)]
        public string? Port { get; set; }
        [Column("type")]
        [StringLength(10)]
        [Unicode(false)]
        public string? Type { get; set; }
        [Column("explicit")]
        [StringLength(2)]
        [Unicode(false)]
        public string? Explicit { get; set; }
    }
}
