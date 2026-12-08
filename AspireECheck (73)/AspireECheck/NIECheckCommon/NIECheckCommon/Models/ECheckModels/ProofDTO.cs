using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NIECheckCommon.Models.ECheckModels
{
    /// <summary>
    /// 單據憑證資料傳輸物件
    /// Proof document data transfer object
    /// </summary>
    /// <remarks>
    /// 用於交換單據憑證資訊，包含單據名稱、號碼、日期及附件檔案。
    /// 附件檔案須以 Base64 編碼，每個檔案不得超過 1 MB。
    /// </remarks>
    public class ProofDTO : IValidatableObject
    {
        /// <summary>
        /// 單據名稱 (必要欄位，長度 1-80)
        /// Proof document name (Required, length 1-80)
        /// </summary>
        /// <example>統一發票、銷貨單號、出貨單號、進貨單號、提貨單號、報關號碼</example>
        [Required(ErrorMessage = "單據名稱為必要欄位")]
        [StringLength(80, MinimumLength = 1, ErrorMessage = "單據名稱長度必須在 1-80 字元之間")]
        [Display(Name = "單據名稱")]
        public string ProofName { get; set; } = string.Empty;

        /// <summary>
        /// 單據號碼 (必要欄位，長度 1-50)
        /// Proof document number (Required, length 1-50)
        /// </summary>
        [Required(ErrorMessage = "單據號碼為必要欄位")]
        [StringLength(50, MinimumLength = 1, ErrorMessage = "單據號碼長度必須在 1-50 字元之間")]
        [Display(Name = "單據號碼")]
        public string ProofNumber { get; set; } = string.Empty;

        /// <summary>
        /// 單據日期 (必要欄位，格式 yyyyMMdd，固定 8 碼)
        /// Proof document date (Required, format yyyyMMdd, fixed 8 characters)
        /// </summary>
        /// <example>20260204</example>
        [Required(ErrorMessage = "單據日期為必要欄位")]
        [StringLength(8, MinimumLength = 8, ErrorMessage = "單據日期必須為 8 碼 (yyyyMMdd)")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "單據日期格式必須為 yyyyMMdd (8 位數字)")]
        [Display(Name = "單據日期")]
        public string ProofDate { get; set; } = string.Empty;

        /// <summary>
        /// 附件檔案陣列 (選填，暫不使用，最多 3 個檔案)
        /// Attachment files array (Optional, not in use, max 3 files)
        /// </summary>
        /// <remarks>
        /// <para><strong>⚠️ 暫不使用此欄位</strong></para>
        /// <para>每個附件檔案內容必須以 Base64 編碼。</para>
        /// <para>編碼後的長度不得大於 1 MB (1,048,576 bytes)。</para>
        /// <para>陣列最多包含 3 個元素。</para>
        /// </remarks>
        [NotMapped]
        [MaxLength(3, ErrorMessage = "附件檔案最多 3 個")]
        [Display(Name = "附件檔案")]
        public List<string>? AttachFiles { get; set; } = null;

        // ✅ 自訂驗證邏輯
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // 驗證附件檔案大小
            if (AttachFiles != null)
            {
                for (int i = 0; i < AttachFiles.Count; i++)
                {
                    var fileSize = AttachFiles[i].Length * 0.75; // Base64 轉 bytes
                    if (fileSize > 1048576) // 1MB
                    {
                        yield return new ValidationResult(
                            $"附件 {i + 1} 超過 1MB 限制",
                            new[] { nameof(AttachFiles) }
                        );
                    }
                }
            }

            // 驗證日期格式
            if (!string.IsNullOrEmpty(ProofDate))
            {
                if (!DateTime.TryParseExact(ProofDate, "yyyyMMdd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out _))
                {
                    yield return new ValidationResult(
                        "日期格式必須為 yyyyMMdd",
                        new[] { nameof(ProofDate) }
                    );
                }
            }
        }

        public ProofDB toDB()
        {
            ProofDB proofDB = new();
            proofDB.ProofName = this.ProofName;
            proofDB.ProofDate = this.ProofDate;
            proofDB.ProofNumber = this.ProofNumber;
            int order = 0;
            foreach(var item in this.AttachFiles)
            {
                ProofAttachFileDB proofAttachFileDB = new ProofAttachFileDB();
                proofAttachFileDB.FileContent = item;
                proofAttachFileDB.FileOrder = order++;
                proofAttachFileDB.CreateDateTime = DateTimeOffset.Now;
                proofDB.listAttachFiles.Add(proofAttachFileDB);
            }
            return proofDB;
        }
    }

    /// <summary>
    /// 包含單據憑證陣列的資料傳輸物件
    /// Data transfer object containing proof documents array
    /// </summary>
    /// <remarks>
    /// 當無單據憑證資料時，proofs 可為 null 或空陣列。
    /// </remarks>
    public class ProofsContainerDTO
    {
        /// <summary>
        /// 單據憑證陣列 (選填，無資料時可為 null)
        /// Proof documents array (Optional, can be null if no data)
        /// </summary>
        [Display(Name = "單據憑證")]
        public List<ProofDTO>? Proofs { get; set; }
    }

    /// <summary>
    /// 單據憑證查詢條件 DTO
    /// Proof document query criteria DTO
    /// </summary>
    public class ProofQueryDTO
    {
        /// <summary>
        /// 單據名稱 (部分比對)
        /// Proof name (partial match)
        /// </summary>
        [StringLength(80)]
        [Display(Name = "單據名稱")]
        public string? ProofName { get; set; }

        /// <summary>
        /// 單據號碼 (部分比對)
        /// Proof number (partial match)
        /// </summary>
        [StringLength(50)]
        [Display(Name = "單據號碼")]
        public string? ProofNumber { get; set; }

        /// <summary>
        /// 查詢起始日期 (格式 yyyyMMdd)
        /// Query start date (format yyyyMMdd)
        /// </summary>
        [StringLength(8, MinimumLength = 8, ErrorMessage = "日期必須為 8 碼 (yyyyMMdd)")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "日期格式必須為 yyyyMMdd")]
        [Display(Name = "起始日期")]
        public string? StartDate { get; set; }

        /// <summary>
        /// 查詢結束日期 (格式 yyyyMMdd)
        /// Query end date (format yyyyMMdd)
        /// </summary>
        [StringLength(8, MinimumLength = 8, ErrorMessage = "日期必須為 8 碼 (yyyyMMdd)")]
        [RegularExpression(@"^\d{8}$", ErrorMessage = "日期格式必須為 yyyyMMdd")]
        [Display(Name = "結束日期")]
        public string? EndDate { get; set; }
    }

    /// <summary>
    /// 單據憑證建立/更新回應 DTO
    /// Proof document create/update response DTO
    /// </summary>
    public class ProofResponseDTO
    {
        /// <summary>
        /// 操作是否成功
        /// Whether the operation succeeded
        /// </summary>
        [Display(Name = "成功")]
        public bool Success { get; set; }

        /// <summary>
        /// 回應代碼
        /// Response code
        /// </summary>
        [Display(Name = "回應代碼")]
        public string? Code { get; set; }

        /// <summary>
        /// 回應訊息
        /// Response message
        /// </summary>
        [Display(Name = "回應訊息")]
        public string? Message { get; set; }

        /// <summary>
        /// 建立/更新的單據資料
        /// Created/updated proof data
        /// </summary>
        [Display(Name = "單據資料")]
        public ProofDTO? Data { get; set; }
    }
}