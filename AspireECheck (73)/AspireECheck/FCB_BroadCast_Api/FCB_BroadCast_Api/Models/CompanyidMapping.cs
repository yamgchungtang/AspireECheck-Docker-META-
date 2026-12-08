using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Keyless]
    [Table("companyid_mapping")]
    public partial class CompanyidMapping
    {
        [Column("code")]
        [StringLength(10)]
        [Unicode(false)]
        public string Code { get; set; } = null!;
        [Column("name")]
        [StringLength(20)]
        public string? Name { get; set; }
        [Column("assign_branch")]
        [StringLength(4)]
        [Unicode(false)]
        public string? AssignBranch { get; set; }
        [Column("branch_ip")]
        [StringLength(50)]
        [Unicode(false)]
        public string? BranchIp { get; set; }
        [Column("printcount")]
        [StringLength(10)]
        public string? Printcount { get; set; }
        [Column("realbranchid")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Realbranchid { get; set; }
        [Column("userconfigfile")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Userconfigfile { get; set; }
        [Column("nickcode")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Nickcode { get; set; }
        [Column("limitipdata")]
        [StringLength(1024)]
        [Unicode(false)]
        public string? Limitipdata { get; set; }
        [Column("zone")]
        [StringLength(2)]
        [Unicode(false)]
        public string? Zone { get; set; }
        [Column("seal_ip")]
        [StringLength(50)]
        [Unicode(false)]
        public string? SealIp { get; set; }
        [Column("seal_port")]
        [StringLength(4)]
        [Unicode(false)]
        public string? SealPort { get; set; }
        [Column("ss_ip")]
        [StringLength(50)]
        [Unicode(false)]
        public string? SsIp { get; set; }
        [Column("ss_port")]
        [StringLength(4)]
        [Unicode(false)]
        public string? SsPort { get; set; }
        [Column("allowkeyinbrnach")]
        [StringLength(1024)]
        [Unicode(false)]
        public string? Allowkeyinbrnach { get; set; }
    }
}
