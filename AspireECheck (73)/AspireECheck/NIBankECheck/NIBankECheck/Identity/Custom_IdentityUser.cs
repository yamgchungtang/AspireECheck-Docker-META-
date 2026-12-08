using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.Identity
{
    // Add profile data for application users by adding properties to the WebApiFirstBankV3User class
    public class Custom_IdentityUser : IdentityUser
    {
        [Column("uid")]
        [StringLength(15)]
        public string Uid { get; set; } = null!;
        [Column("upass")]
        [StringLength(50)]
        public string? Upass { get; set; }
        [Column("uallowed")]
        [StringLength(200)]
        public string? Uallowed { get; set; }
        [Column("ucontrol")]
        [StringLength(254)]
        public string? Ucontrol { get; set; }
        [Column("urel")]
        [StringLength(50)]
        public string? Urel { get; set; }
        [Column("umacro")]
        [StringLength(100)]
        public string? Umacro { get; set; }
        [Column("udate")]
        [StringLength(15)]
        public string? Udate { get; set; }
        /// <summary>
        /// 
        /// </summary>
        [Column("ustatus")]
        [StringLength(50)]
        public string? Ustatus { get; set; }
        [Column("utime")]
        [StringLength(15)]
        [Unicode(false)] public string? Utime { get; set; }
        [Column("sealcode")]
        [StringLength(50)]
        public string? Sealcode { get; set; }
        [Column("msealcode")]
        [StringLength(50)]
        [Unicode(false)] public string? Msealcode { get; set; }
        [Column("businesscode")]
        [StringLength(1024)]
        public string? Businesscode { get; set; }
        [Column("mbusinesscode")]
        [StringLength(100)]
        public string? Mbusinesscode { get; set; }
        [Column("companycode")]
        [StringLength(500)]
        public string? Companycode { get; set; }
        [Column("uname")]
        [StringLength(50)]
        public string? Uname { get; set; }
        [Column("ugroup")]
        [StringLength(50)]
        public string? Ugroup { get; set; }
        [Column("clientip")]
        [StringLength(16)]
        public string? Clientip { get; set; }
        [Column("ubuild")]
        [StringLength(20)]
        public string? Ubuild { get; set; }
        [Column("initials")]
        [StringLength(1)]
        public string? Initials { get; set; }
        [Column("niLoginErrorTimes")]
        [StringLength(3)]
        public string? NiLoginErrorTimes { get; set; }
        [Column("niChkLoginDate")]
        [StringLength(8)]
        public string? NiChkLoginDate { get; set; }
        [Column("niChkSuspendStatus")]
        [StringLength(1)]
        public string? NiChkSuspendStatus { get; set; }
        [Column("niChgPassDate")]
        [StringLength(8)]
        public string? NiChgPassDate { get; set; }
        [Column("niChgPassList")]
        [StringLength(1024)]
        public string? NiChgPassList { get; set; }
        [Column("niApproveStatus")]
        [StringLength(20)]
        public string? NiApproveStatus { get; set; }
        [Column("niApproveData")]
        [StringLength(100)]
        public string? NiApproveData { get; set; }
        [Column("res1")]
        [StringLength(100)]
        public string? Res1 { get; set; }
        [Column("res2")]
        [StringLength(100)]
        public string? Res2 { get; set; }
        [Column("res3")]
        [StringLength(100)]
        public string? Res3 { get; set; }
        [Column("res4")]
        [StringLength(100)]
        public string? Res4 { get; set; }
        [Column("res5")]
        [StringLength(100)]
        public string? Res5 { get; set; }
        [Column("lastWorkDate")]
        [StringLength(15)]
        public string? LastWorkDate { get; set; }
        [Column("RefreshToken")]
        public string? RefreshToken { get; set; } = "";
        [Column("RefreshTokenExpiryTime")]
        public DateTimeOffset RefreshTokenExpiryTime { get; set; }

        /// <summary>
        /// 取得所有公開屬性及其對應值的字典，包含繼承自 <see cref="IdentityUser"/> 的屬性。
        /// </summary>
        /// <param name="includeInherited">是否包含父類別 IdentityUser 的屬性，預設為 true。</param>
        /// <returns><c>Dictionary&lt;string, object?&gt;</c>，Key 為屬性名稱，Value 為屬性值。</returns>
        public Dictionary<string, object?> GetAllProperties(bool includeInherited = true)
        {
            var bindingFlags = BindingFlags.Public | BindingFlags.Instance;

            var properties = includeInherited
                ? typeof(Custom_IdentityUser).GetProperties(bindingFlags)
                : typeof(Custom_IdentityUser).GetProperties(bindingFlags | BindingFlags.DeclaredOnly);

            return properties
                .Where(p => p.CanRead)
                .ToDictionary(
                    p => p.Name,
                    p => p.GetValue(this)
                );
        }
    }
}