using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity;
using NIAdminV1.Identity.MegaModels;


namespace NIAdminV1.MegaController
{
    [Route("/api/[controller]/[action]")]
    [ApiController]
    public class PreJobSettingController : NIController //中心主管_作業管理_前置作業設定
    {
        private readonly MegaContext _context;

        public PreJobSettingController(MegaContext context)
        {
            _context = context;
        }


        [HttpGet]
        public async Task<ActionResult<PreJobSettingDTO>> Initial()
        {
            try
            {
                // 先取得 checkkeyin 設定
                var keyinConfig = await _context.Configs
                    .FirstOrDefaultAsync(e => e.Dn.Contains("checkkeyin"));
                if (keyinConfig == null)
                {
                    return NotFound("找不到 checkkeyin 設定");
                }

                // 再取得 checkpreprocess 設定
                var preprocessConfig = await _context.Configs
                    .FirstOrDefaultAsync(e => e.Dn.Contains("checkpreprocess"));
                if (preprocessConfig == null)
                {
                    return NotFound("找不到 checkpreprocess 設定");
                }

                // 將兩個設定整合到 DTO 中
                var dto = new PreJobSettingDTO
                {
                    Largeamtaudit = preprocessConfig.Largeamtaudit,
                    Systemlogon = preprocessConfig.Systemlogon,
                    Systemstop = preprocessConfig.Systemstop,
                    Brhrealdisplaytime = preprocessConfig.Brhrealdisplaytime,
                    Branchdotime = preprocessConfig.Branchdotime,
                    Ni349clock = preprocessConfig.Ni349clock,
                    Dayenddisplaytime = preprocessConfig.Dayenddisplaytime,
                    Keyinorder = keyinConfig.Keyinorder,
                    Forcereject = preprocessConfig.Forcereject,
                    Forcereject1530 = preprocessConfig.Forcereject1530
                };

                return Ok(dto);
            }
            catch (Exception ex)
            {
                // 記錄錯誤 (例如使用 logger.LogError(ex, "Initial 發生錯誤"))
                return StatusCode(500, "內部伺服器錯誤");
            }
        }


        [HttpPut]
        public async Task<ActionResult<string>> Submit0(PreJobSettingDTO inData)
        {
            try
            {
                var config1 = _context.Configs.Where(e => e.Dn.Contains("checkpreprocess")).FirstOrDefault();
                if (config1 != null)
                {
                    config1.Largeamtaudit = inData.Largeamtaudit;
                    config1.Systemlogon = inData.Systemlogon;
                    config1.Systemstop = inData.Systemstop;
                    config1.Brhrealdisplaytime = inData.Brhrealdisplaytime;
                    config1.Branchdotime = inData.Branchdotime;
                    config1.Ni349clock = inData.Ni349clock;
                    config1.Dayenddisplaytime = inData.Dayenddisplaytime;
                    config1.Forcereject = inData.Forcereject;
                    config1.Forcereject1530 = inData.Forcereject1530;
                    _context.Add(config1);
                }

                var config2 = _context.Configs.Where(e => e.Dn.Contains("checkkeyin")).FirstOrDefault();
                if (config2 != null)
                {
                    config2.Keyinorder = inData.Keyinorder;
                    _context.Add(config2);
                }

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw;
            }

            return NoContent();
        }

        [HttpPut]
        public async Task<IActionResult> Submit(PreJobSettingDTO inData)
        {
            if (inData == null)
            {
                return BadRequest("輸入資料為空");
            }

            try
            {
                // 非同步取得兩個設定，使用 FirstOrDefaultAsync 避免同步阻塞
                var config1 = await _context.Configs.FirstOrDefaultAsync(e => e.Dn.Contains("checkpreprocess"));
                var config2 = await _context.Configs.FirstOrDefaultAsync(e => e.Dn.Contains("checkkeyin"));

                // 若設定不存在，可根據需求決定要不要建立新記錄
                if (config1 == null)
                {
                    config1 = new Config { Dn = "checkpreprocess" };
                    _context.Configs.Add(config1);
                }
                if (config2 == null)
                {
                    config2 = new Config { Dn = "checkkeyin" };
                    _context.Configs.Add(config2);
                }

                // 更新 config1 屬性
                config1.Largeamtaudit = inData.Largeamtaudit;
                config1.Systemlogon = inData.Systemlogon;
                config1.Systemstop = inData.Systemstop;
                config1.Brhrealdisplaytime = inData.Brhrealdisplaytime;
                config1.Branchdotime = inData.Branchdotime;
                config1.Ni349clock = inData.Ni349clock;
                config1.Dayenddisplaytime = inData.Dayenddisplaytime;
                config1.Forcereject = inData.Forcereject;
                config1.Forcereject1530 = inData.Forcereject1530;

                // 更新 config2 屬性
                config2.Keyinorder = inData.Keyinorder;

                //可以不加上
                //_context.Entry(config1).State = EntityState.Modified;
                //_context.Entry(config2).State = EntityState.Modified;

                await _context.SaveChangesAsync();
                return Ok()/*NoContent()*/;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // 可加上記錄錯誤 log
                return StatusCode(500, "更新資料時發生並行更新錯誤");
            }
            catch (Exception ex)
            {
                // 可加上記錄錯誤 log
                return StatusCode(500, "處理請求時發生錯誤");
            }
        }


        [HttpPut]
        public async Task<ActionResult<string>> SubmitInvalid(PreJobSettingDTO inData)
        {


            return NoContent();
        }

        private string Cache(string json)
        {

            return "";
        }

        public class PreJobSettingDTO
        {
           
            [Display(Name = "大額金額(稽核抽查)"), StringLength(20)]
            public string Largeamtaudit { get; set; }


            [Display(Name = "允許例外登入系統(1:不允許 0:允許)"), StringLength(20)]
            public string Systemlogon { get; set; }


            [Display(Name = "分行當日退票作業終止時間(hhmm)"), StringLength(20)]
            public string Systemstop { get; set; }


            [Display(Name = "分行票據作業確認放行時間(hhmm)"), StringLength(20)]
            public string Brhrealdisplaytime { get; set; }


            [Display(Name = "分行核退票據確認開始時間(hh)"), StringLength(20)]
            public string Branchdotime { get; set; }


            [Display(Name = "解除扣帳交易鎖定(1:解除鎖定,0:鎖定)"), StringLength(20)]
            public string Ni349clock { get; set; }


            [Display(Name = "分行日終結帳開始查詢時間(hhmm)"), StringLength(20)]
            public string Dayenddisplaytime { get; set; }


            [Display(Name = "票據補登打操作模式(1:全部登打 4:部分登打(預設值))"), StringLength(10)]
            public string Keyinorder { get; set; }


            [Display(Name = "一類三點五十強制退票操作模式(1:強制退票(預設值) 0:不強制退票)"), StringLength(20)]
            public string Forcereject { get; set; }


            [Display(Name = "二三類三點半強制退票操作模式(1:強制退票(預設值) 0:不強制退票)"), StringLength(20)]
            public string Forcereject1530 { get; set; }
        }



        //public class PreJobSettingDTO
        //{
        //    [JsonPropertyName("largeamtaudit")]
        //    [Description("大額金額(稽核抽查)")]
        //    [StringLength(20)]
        //    public string Largeamtaudit { get; set; }

        //    [JsonPropertyName("systemlogon")]
        //    [Description("允許例外登入系統(1:不允許 0:允許)")]
        //    [StringLength(20)]
        //    public string Systemlogon { get; set; }

        //    [JsonPropertyName("systemstop")]
        //    [Description("分行當日退票作業終止時間(hhmm)")]
        //    [StringLength(20)]
        //    public string Systemstop { get; set; }

        //    [JsonPropertyName("brhrealdisplaytime")]
        //    [Description("分行票據作業確認放行時間(hhmm)")]
        //    [StringLength(20)]
        //    public string Brhrealdisplaytime { get; set; }

        //    [JsonPropertyName("branchdotime")]
        //    [Description("分行核退票據確認開始時間(hh)")]
        //    [StringLength(20)]
        //    public string Branchdotime { get; set; }

        //    [JsonPropertyName("ni349clock")]
        //    [Description("解除扣帳交易鎖定(1:解除鎖定,0:鎖定)")]
        //    [StringLength(20)]
        //    public string Ni349clock { get; set; }

        //    [JsonPropertyName("dayenddisplaytime")]
        //    [Description("分行日終結帳開始查詢時間(hhmm)")]
        //    [StringLength(20)]
        //    public string Dayenddisplaytime { get; set; }

        //    [JsonPropertyName("keyinorder")]
        //    [Description("票據補登打操作模式(1:全部登打 4:部分登打(預設值))")]
        //    [StringLength(10)]
        //    public string Keyinorder { get; set; }

        //    [JsonPropertyName("forcereject")]
        //    [Description("一類三點五十強制退票操作模式(1:強制退票(預設值) 0:不強制退票)")]
        //    [StringLength(20)]
        //    public string Forcereject { get; set; }

        //    [JsonPropertyName("forcereject1530")]
        //    [Description("二三類三點半強制退票操作模式(1:強制退票(預設值) 0:不強制退票)")]
        //    [StringLength(20)]
        //    public string Forcereject1530 { get; set; }
        //}


        /*
       # PreJobSettingDTO 類別 - 前置作業設定數據傳輸物件 (DTO)

    ## 類別簡介
    `PreJobSettingDTO` 是一個 **數據傳輸物件 (DTO, Data Transfer Object)**，用於 **前置作業設定的資料傳遞**。
    此類別包含多個屬性，對應於 **銀行系統的票據處理與作業設定**，可用於 **API 請求與回應**，幫助管理 **前置作業參數**。

    ---

    ## 屬性說明
    ### 1. `Largeamtaudit` (大額金額(稽核抽查))
    - **說明**：設定 **大額金額的稽核抽查標準**。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **範例值**：`"50000"` (稽核標準為 50,000 元以上)。

    ### 2. `Systemlogon` (允許例外登入系統)
    - **說明**：是否允許 **例外登入系統**。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **可選值**：
    - `"1"`：不允許例外登入
    - `"0"`：允許例外登入

    ### 3. `Systemstop` (分行當日退票作業終止時間 (hhmm))
    - **說明**：設定 **當日退票作業的截止時間** (格式為 **小時分鐘, hhmm**)。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **範例值**：`"1730"` (代表 17:30 為退票作業截止時間)。

    ### 4. `Brhrealdisplaytime` (分行票據作業確認放行時間 (hhmm))
    - **說明**：設定 **票據作業確認放行時間** (格式為 **小時分鐘, hhmm**)。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **範例值**：`"0930"` (代表 09:30 開始確認放行)。

    ### 5. `Branchdotime` (分行核退票據確認開始時間 (hh))
    - **說明**：設定 **分行核退票據的確認起始時間** (格式為 **小時, hh**)。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **範例值**：`"10"` (代表 10:00 開始處理退票確認)。

    ### 6. `Ni349clock` (解除扣帳交易鎖定)
    - **說明**：控制 **扣帳交易是否解鎖**。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **可選值**：
    - `"1"`：解除鎖定
    - `"0"`：鎖定交易

    ### 7. `Dayenddisplaytime` (分行日終結帳開始查詢時間 (hhmm))
    - **說明**：設定 **日終結帳作業的查詢開始時間** (格式為 **小時分鐘, hhmm**)。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **範例值**：`"1900"` (代表 19:00 可開始查詢日終結帳數據)。

    ### 8. `Keyinorder` (票據補登打操作模式)
    - **說明**：設定 **票據補登打作業模式**。
    - **資料格式**：字串 (`string`)，最大長度 10 字元。
    - **可選值**：
    - `"1"`：全部登打
    - `"4"`：部分登打 (**預設值**)

    ### 9. `Forcereject` (一類三點五十強制退票操作模式)
    - **說明**：設定 **一類票據 15:50 是否強制退票**。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **可選值**：
    - `"1"`：強制退票 (**預設值**)
    - `"0"`：不強制退票

    ### 10. `Forcereject1530` (二三類三點半強制退票操作模式)
    - **說明**：設定 **二、三類票據 15:30 是否強制退票**。
    - **資料格式**：字串 (`string`)，最大長度 20 字元。
    - **可選值**：
    - `"1"`：強制退票 (**預設值**)
    - `"0"`：不強制退票

    ---

    ## 類別範例
    以下是一個 **`PreJobSettingDTO` 的 JSON 範例**，展示 API 輸入/輸出的可能內容：
    ```json
    {
    "Largeamtaudit": "50000",
    "Systemlogon": "1",
    "Systemstop": "1730",
    "Brhrealdisplaytime": "0930",
    "Branchdotime": "10",
    "Ni349clock": "0",
    "Dayenddisplaytime": "1900",
    "Keyinorder": "4",
    "Forcereject": "1",
    "Forcereject1530": "1"
    }
    ```

    ---

    ## 總結
    - **`PreJobSettingDTO`** 主要用於 **API 數據交換**，用來 **儲存和設定前置作業的參數**。
    - 每個屬性對應一個 **系統參數**，影響 **票據、退票、日終處理等作業**。


        */
    }
}
