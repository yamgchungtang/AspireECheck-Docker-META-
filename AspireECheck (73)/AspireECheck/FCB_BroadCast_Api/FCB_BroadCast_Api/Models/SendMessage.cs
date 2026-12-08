using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FCB_BroadCast_Api.Models
{
    [Table("sendmessages")]
    public partial class Sendmessage
    {
        [Key]
        public int Id { get; set; }
        [Column("cSource")]
        //[StringLength(10)]
        [StringLength(11)]
        public string? CSource { get; set; } = "";
        [Column("cTitle")]
        [StringLength(200)]
        public string? CTitle { get; set; } = "";
        [Column("cContent")]
        public string? CContent { get; set; } = "";
        [Column("cToBranch")]
        [StringLength(10)]
        public string? CToBranch { get; set; } = "";
        [Column("cTime", TypeName = "datetime")]
        public DateTime CTime { get; set; }
    }
}
