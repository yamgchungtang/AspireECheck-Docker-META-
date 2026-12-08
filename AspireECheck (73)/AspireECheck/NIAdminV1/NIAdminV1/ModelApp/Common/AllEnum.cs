using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace NIAdminV1.ModelApp.Common
{
    /// <summary>
    /// 身分類別選擇
    /// </summary>
    public enum IdentityType
    {
        [Display(Name = "本國成年人")]
        NativeAdult = 1,

        [Display(Name = "本國未成年人(18歲以下)")]
        NativeChild = 2
    }

    /// <summary>
    /// 類別細項選擇-本國成年人
    /// </summary>
    public enum IdentityTypeSubAdult
    {
        [Display(Name = "持本國身分證")]
        持本國身分證 = 1,

        [Display(Name = "完全行為能力(身障者(含視障)")]
        完全行為能力 = 2,

        [Display(Name = "無行為能力(受監護宣告者)")]
        無行為能力 = 3,

        [Display(Name = "政治獻金專戶")]
        政治獻金專戶 = 4,

        [Display(Name = "籌備處")]
        籌備處 = 5
    }

    /// <summary>
    /// 類別細項選擇-本國未成年人
    /// </summary>
    public enum IdentityTypeSubMinor
    {
        [Display(Name = "７～１８歲（限制行為能力）")]
        限制行為能力 = 1,

        [Display(Name = "７歲以下（無行為能力）")]
        無行為能力 = 2,

        [Display(Name = "接受安置之兒童及少年")]
        接受安置之兒童及少年 = 3
    }

    /// <summary>
    /// 拍攝證件類型-本國成年人
    /// </summary>
    public enum CustomerDocumentTypeAdult
    {
        [Display(Name = "身分證")]
        IdentityCard = 1
    }

    /// <summary>
    /// //拍攝證件類型-本國未成年人
    /// </summary>
    public enum CustomerDocumentTypeMinor
    {
        [Display(Name = "身分證")]
        IdentityCard = 1,

        [Display(Name = "戶口名簿")]
        HouseholdRegister = 2,

        [Display(Name = "戶籍謄本")]
        TranscriptOfHouseholdRegistration = 3
    }

    /// <summary>
    /// 發證狀態
    /// </summary>
    public enum CertificationStatus
    {
        [Display(Name = "初領")]
        FirstCollar = 1,

        [Display(Name = "補發")]
        Reissue = 2,

        [Display(Name = "換發")]
        Change = 3
    }

    /// <summary>
    /// 發證地點
    /// </summary>
    public enum CertificationPlace
    {
        [Display(Name = "臺北市")]
        臺北市,

        [Display(Name = "基隆市")]
        基隆市,

        [Display(Name = "新北市")]
        新北市,

        [Display(Name = "桃園市")]
        桃園市,

        [Display(Name = "新竹市")]
        新竹市,

        [Display(Name = "新竹縣")]
        新竹縣,

        [Display(Name = "苗栗縣")]
        苗栗縣,

        [Display(Name = "臺中市")]
        臺中市,

        [Display(Name = "彰化縣")]
        彰化縣,

        [Display(Name = "南投縣")]
        南投縣,

        [Display(Name = "嘉義市")]
        嘉義市,

        [Display(Name = "嘉義縣")]
        嘉義縣,

        [Display(Name = "雲林縣")]
        雲林縣,

        [Display(Name = "臺南市")]
        臺南市,

        [Display(Name = "高雄市")]
        高雄市,

        [Display(Name = "屏東縣")]
        屏東縣,

        [Display(Name = "宜蘭縣")]
        宜蘭縣,

        [Display(Name = "花蓮縣")]
        花蓮縣,

        [Display(Name = "臺東縣")]
        臺東縣,

        [Display(Name = "澎湖縣")]
        澎湖縣,

        [Display(Name = "金門縣")]
        金門縣,

        [Display(Name = "連江縣")]
        連江縣
    }

    /// <summary>
    /// 有無照片
    /// </summary>
    public enum CertificationPhoto
    {
        [Display(Name = "有")]
        Yes = 1,

        [Display(Name = "無")]
        No = 2
    }

    /// <summary>
    /// 國家
    /// </summary>
    public enum CustomerCountry
    {
        [Display(Name = "中華民國")]
        TW
    }

    /// <summary>
    /// 第二證件類別-本國成年人
    /// </summary>
    public enum Customer2ndDocumentTypeAdult
    {
        [Display(Name = "健保卡")]
        nicode1 = 1,

        [Display(Name = "駕照")]
        nicode2 = 2,

        [Display(Name = "學生證")]
        nicode3 = 3,

        [Display(Name = "行員")]
        nicode5 = 5,

        [Display(Name = "其他證明文件")]
        nicode4 = 4
    }

    /// <summary>
    /// 第二證件類別-本國未成年人
    /// </summary>
    public enum Customer2ndDocumentTypeMinor
    {
        [Display(Name = "健保卡")]
        nicode1 = 1,

        [Display(Name = "兒童健康手冊")]
        nicode6 = 6,

        [Display(Name = "其他證明文件")]
        nicode4 = 4
    }

    #region [ 選項 ]

    /// <summary>
    /// 是/否
    /// </summary>
    public enum HasIt
    {
        [Display(Name = "否")]
        No,

        [Display(Name = "是")]
        Yes
    }

    /// <summary>
    /// 有/無
    /// </summary>
    public enum HasIt1
    {
        [Display(Name = "無")]
        None,

        [Display(Name = "有")]
        have
    }

    /// <summary>
    /// 具有/不具有
    /// </summary>
    public enum HasIt2
    {
        [Display(Name = "不具有")]
        None,

        [Display(Name = "具有")]
        have
    }

    /// <summary>
    /// 同意/不同意
    /// </summary>
    public enum HasIt3
    {
        [Display(Name = "不同意")]
        Disagree,

        [Display(Name = "同意")]
        Agree
    }

    /// <summary>
    /// 正常/異常/不適用
    /// </summary>
    public enum Status
    {
        [Display(Name = "正常")]
        Normal,

        [Display(Name = "異常")]
        Abnormal,

        [Display(Name = "不適用")]
        NotApplicable
    }

    /// <summary>
    /// 合理/異常
    /// </summary>
    public enum Status2
    {
        [Display(Name = "合理")]
        Normal,

        [Display(Name = "異常")]
        Abnormal
    }

    /// <summary>
    /// 合理/異常/無此情況
    /// </summary>
    public enum Status3
    {
        [Display(Name = "合理")]
        Normal,

        [Display(Name = "異常")]
        Abnormal,

        [Display(Name = "無此情況")]
        NoSuchSituation,
    }

    /// <summary>
    /// 相符/異常/無法提供
    /// </summary>
    public enum Status4
    {
        [Display(Name = "相符")]
        Normal,

        [Display(Name = "異常")]
        Abnormal,

        [Display(Name = "無法提供")]
        NotProvide
    }

    /// <summary>
    /// 受理/拒絕
    /// </summary>
    public enum Status5{
        [Display(Name = "受理")]
        Accept,

        [Display(Name = "拒絕")]
        Refuse
    }

    /// <summary>
    /// 本次已取得/前次已徵提
    /// </summary>
    public enum Status6
    {
        [Display(Name = "本次已取得")]
        Now,

        [Display(Name = "前次已徵提")]
        Before
    }

    #endregion

    public class AllEnum
    {

    }
}
