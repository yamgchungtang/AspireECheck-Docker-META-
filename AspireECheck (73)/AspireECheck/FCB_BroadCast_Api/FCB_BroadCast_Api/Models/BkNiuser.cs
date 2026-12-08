using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("bk_niusers")]
    public partial class BkNiuser
    {
        [Key]
        [Column("uid")]
        [StringLength(15)]
        [Unicode(false)]
        public string Uid { get; set; } = null!;
        [Column("upass")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Upass { get; set; }
        [Column("uallowed")]
        [StringLength(200)]
        [Unicode(false)]
        public string? Uallowed { get; set; }
        [Column("ucontrol")]
        [StringLength(254)]
        [Unicode(false)]
        public string? Ucontrol { get; set; }
        [Column("urel")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Urel { get; set; }
        [Column("umacro")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Umacro { get; set; }
        [Column("udate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Udate { get; set; }
        [Column("ustatus")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Ustatus { get; set; }
        [Column("utime")]
        [StringLength(15)]
        [Unicode(false)]
        public string? Utime { get; set; }
        [Column("sealcode")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Sealcode { get; set; }
        [Column("msealcode")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Msealcode { get; set; }
        [Column("businesscode")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Businesscode { get; set; }
        [Column("mbusinesscode")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Mbusinesscode { get; set; }
        [Column("companycode")]
        [StringLength(500)]
        [Unicode(false)]
        public string? Companycode { get; set; }
        [Column("uname")]
        [StringLength(50)]
        [Unicode(false)]
        public string? Uname { get; set; }
        [Column("ugroup")]
        [StringLength(50)]
        public string? Ugroup { get; set; }
        [Column("clientip")]
        [StringLength(16)]
        [Unicode(false)]
        public string? Clientip { get; set; }
        [Column("ubuild")]
        [StringLength(20)]
        [Unicode(false)]
        public string? Ubuild { get; set; }
        [Column("initials")]
        [StringLength(1)]
        [Unicode(false)]
        public string? Initials { get; set; }
        [Column("niLoginErrorTimes")]
        [StringLength(3)]
        [Unicode(false)]
        public string? NiLoginErrorTimes { get; set; }
        [Column("niChkLoginDate")]
        [StringLength(8)]
        [Unicode(false)]
        public string? NiChkLoginDate { get; set; }
        [Column("niChkSuspendStatus")]
        [StringLength(1)]
        [Unicode(false)]
        public string? NiChkSuspendStatus { get; set; }
        [Column("niChgPassDate")]
        [StringLength(8)]
        [Unicode(false)]
        public string? NiChgPassDate { get; set; }
        [Column("niChgPassList")]
        [StringLength(1024)]
        [Unicode(false)]
        public string? NiChgPassList { get; set; }
        [Column("niApproveStatus")]
        [StringLength(20)]
        [Unicode(false)]
        public string? NiApproveStatus { get; set; }
        [Column("niApproveData")]
        [StringLength(100)]
        [Unicode(false)]
        public string? NiApproveData { get; set; }
        [Column("res1")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res1 { get; set; }
        [Column("res2")]
        [StringLength(100)]
        public string? Res2 { get; set; }
        [Column("res3")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res3 { get; set; }
        [Column("res4")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res4 { get; set; }
        [Column("res5")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res5 { get; set; }
        [Column("res6")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res6 { get; set; }
        [Column("res7")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res7 { get; set; }
        [Column("res8")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res8 { get; set; }
        [Column("res9")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res9 { get; set; }
        [Column("res10")]
        [StringLength(100)]
        [Unicode(false)]
        public string? Res10 { get; set; }
        [Column("lastWorkDate")]
        [StringLength(15)]
        [Unicode(false)]
        public string? LastWorkDate { get; set; }
        [Column("ISUBJECT")]
        [StringLength(254)]
        [Unicode(false)]
        public string? Isubject { get; set; }
        [Column("ESUBJECT")]
        [StringLength(254)]
        [Unicode(false)]
        public string? Esubject { get; set; }
    }
}
