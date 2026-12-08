using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("userpcdatas")]
    public partial class Userpcdata
    {
        [Key]
        [StringLength(20)]
        public string MachineName { get; set; } = null!;
        [Column("MachineIP")]
        [StringLength(50)]
        public string? MachineIp { get; set; }
        [StringLength(50)]
        public string? Branch { get; set; }
        [Column("Create_Time", TypeName = "datetime")]
        public DateTime? CreateTime { get; set; }
        [Column("Update_Time", TypeName = "datetime")]
        public DateTime? UpdateTime { get; set; }
    }
}
