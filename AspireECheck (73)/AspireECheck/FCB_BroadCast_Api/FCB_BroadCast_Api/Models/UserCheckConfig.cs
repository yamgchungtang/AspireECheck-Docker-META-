using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Keyless]
    [Table("userCheckConfig")]
    public partial class UserCheckConfig
    {
        [Column("niChkPassDate")]
        [StringLength(4)]
        [Unicode(false)]
        public string? NiChkPassDate { get; set; }
        [Column("niChkPromptPassDate")]
        [StringLength(4)]
        [Unicode(false)]
        public string? NiChkPromptPassDate { get; set; }
        [Column("niChkPassLength")]
        [StringLength(3)]
        [Unicode(false)]
        public string? NiChkPassLength { get; set; }
        [Column("niChkErrorPassTimes")]
        [StringLength(3)]
        [Unicode(false)]
        public string? NiChkErrorPassTimes { get; set; }
        [Column("niChkNewPassCheckTimes")]
        [StringLength(3)]
        [Unicode(false)]
        public string? NiChkNewPassCheckTimes { get; set; }
        [Column("niChkPassCom")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NiChkPassCom { get; set; }
        [Column("niChkFirstLogin")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NiChkFirstLogin { get; set; }
        [Column("doorSill")]
        [StringLength(1)]
        [Unicode(false)]
        public string? DoorSill { get; set; }
        [Column("niChkMixvalue")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NiChkMixvalue { get; set; }
        [Column("niChkNouseDate")]
        [StringLength(5)]
        [Unicode(false)]
        public string? NiChkNouseDate { get; set; }
        [Column("niChkSuspend")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NiChkSuspend { get; set; }
        [Column("niChkSpacePass")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NiChkSpacePass { get; set; }
        [Column("SSOPasswd")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Ssopasswd { get; set; }
        [Column("niChkUserInPass")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NiChkUserInPass { get; set; }
        [Column("niQueryTimeAfter")]
        [StringLength(15)]
        [Unicode(false)]
        public string? NiQueryTimeAfter { get; set; }
        [Column("niQueryTimeBefore")]
        [StringLength(15)]
        [Unicode(false)]
        public string? NiQueryTimeBefore { get; set; }
        [Column("niChkTokenCode")]
        [StringLength(15)]
        [Unicode(false)]
        public string? NiChkTokenCode { get; set; }
    }
}
