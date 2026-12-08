# NIAdminV1 API 權限盤點

日期：2026-09-09。範圍：目前 NIAdminV1 原始碼；其他同層專案、正式環境閘道及資料庫內規則未納入。

## 結果與驗證範圍

共 84 個 Controller、427 個具 HTTP 標記的 public Action：29 個要求 uu、12 個只要求登入、24 個明確 AllowAnonymous、362 個未設授權標記。24 個匿名入口中有 18 個位於 AccountController，會略過類別的 uu 要求。PageController 共 64 個 Controller、210 個 Action，全部沒有框架授權標記。

這是原始碼靜態盤點，不代表已在正式環境成功呼叫。未啟動應用、未連線資料庫／Redis、未執行業務 API、未修改專案程式。報告與解析工具存於專案外。僅執行獨立的設定鍵最小驗證，未使用真實設定或帳號。

以 Roslyn 語法樹辨識類別、public 方法、HTTP 與授權屬性，排除註解、private／static 方法、NonAction、bin／obj 等產物；核對 csproj Compile Remove，計入的 Controller 不在移除清單。依實際類別名稱、類別路由及方法路由重建 URL。行號指向方法的屬性／宣告起點。

全部入口已完成授權 metadata 盤點；高風險路徑另人工核對方法本體及相關 helper／Service。其餘方法的完整傳遞呼叫、物件範圍及業務規則尚未逐條人工驗證。無授權屬性不代表任何輸入都一定能異動成功；外部閘道、運行時 EndpointDataSource 及動態組件仍待環境驗證。

## 優先處理的發現

| 優先 | 發現 | 程式證據與影響 | 建議控制 |
|---|---|---|---|
| P0 | 匿名密碼重設 | Account/EditUserPass 自行產生重設憑證並修改指定帳號密碼，未驗證舊密碼、外部一次性重設憑證或操作者權限。 | 本人驗舊密碼／有效一次性重設憑證；管理員重設採專屬權限。 |
| P0 | 匿名角色與帳號異動 | AddUserRole2 可指派既有角色；UpdateUser2 清除及重建角色／Claims；DeleteUser 刪除指定帳號。讀取 User 只是稽核。 | 身分管理權限、可管理帳號範圍、可指派角色白名單。 |
| P0 | SectionPermit 設定鍵比對失效 | AsEnumerable() 回傳 AddRoles:uu，方法卻比較裸角色 uu；找不到規則便 return true。獨立 .NET 設定測試得到 0 筆匹配。 | 正確取得子項目鍵；缺規則拒絕；取消匿名異動入口。 |
| P0 | 未授權設定讀寫 | NIDictionaries 的 HSET、LoadAppSettings、GetAppSettings、WriteAppSettings 可操作設定／快取；WriteAppSettings 會覆寫 appsettings.json。 | 設定管理專屬權限、可寫鍵白名單、秘密不得回傳。 |
| P0 | 未授權決策異動 | Decision 的新增／更新／刪除沒有授權要求，Service 寫資料庫及 Redis。 | 權限設定管理及覆核。 |
| P0 | 整批核可無後端授權 | EntireSealApprove/SubmitESA 直接改票據及 LDAP 狀態，操作者取自 inData.ErdA11。 | 核可能力、分行／群組範圍、操作者從已驗證身分取得。 |
| P0 | 特殊登入信任界線不足 | SpecialLogin 有共享密鑰解密後比對 userID，並非完全無檢查；但未見群組／分行的訊息完整性、有效期及重播檢查，且刪除既有帳號再重建。 | 可信系統身分、完整簽署訊息、防重播、角色由後端映射。 |
| P1 | Session 管理未授權 | ClearAllUserSession、ClearAUserSession 為 GET；ScheduledLogout 亦公開為 GET。 | 本人／系統管理區分，排程留在內部服務。 |
| P1 | 一般登入者可撤銷他人 Token | Revoke 指定 username，RevokeAll 操作全部帳號，僅要求登入。 | 本人或管理員；全體操作專屬權限。 |
| P1 | 分行查詢未綁定身分範圍 | SubmitBIE 使用輸入 ErdA3 篩選分行，未與登入者可見分行取交集。QueryUsers 同樣接受輸入分行篩選。 | 後端導出可見分行，跨行查詢採明確能力。 |
| P1 | 匿名帳號及稽核資料查詢 | GetAllUsers 回傳帳號、分行、角色、Claims；BCPReport 無授權要求。 | 帳號／稽核讀取權限、欄位最小化、分行範圍。 |

P0／P1 為本次改善優先排序，不是正式 CVSS 評分。設定是否含秘密與 API 是否可由外網到達尚未驗證。

## 共通控制核對

- Program 有 UseAuthentication／UseAuthorization，但未找到 FallbackPolicy、全域 AuthorizeFilter 或 MapControllers().RequireAuthorization。驗證中介軟體不會自動要求所有 API 登入。
- NIController 沒有基底授權。Trace 是稽核，Scheduled 是排程；「主管」註解不構成角色限制。
- Account 的 18 個 public AllowAnonymous 方法覆蓋類別 uu 要求。private 的 _AddUserRole2、SectionPermit 不屬於 API，未計入 427 個入口。
- 直接 C# 呼叫另一個 Controller 方法不會再次執行 MVC 授權；GetAllUsers／QueryUsers 呼叫 GetUserData 不能視為受到 uu 保護。
- QueryUsers 的 IsInAnyRole 是篩選被查詢帳號；BCPReport 的 P_IsAuthenticated 是稽核資料查詢條件，均不是驗證呼叫者。
- Navi.Disabled 只影響選單；forDisable 例外回傳 false 表示不禁用。DecisionService 存在決策方法不代表全部 API 自動套用。
- JwtMiddleware 讀 Header Token 後填入 Items，不自行驗簽或檢查 Session；驗簽由 JwtBearer 負責。Items 不宜視為授權證據。
- 登出清除 Cookie／Session、撤銷清除 Refresh Token，未見每個請求檢查 nonce 對應 Session。不能認定 Access Token 立即失效。
- LoginCookie 沒有 Bearer Header 時確實執行 ValidateRequestAsync；不能描述成完全沒有 CSRF 檢查。未找到統一套用於所有 Cookie 異動 API 的防護。
- 未找到 EF HasQueryFilter 全域分行限制。查詢條件與可信身分資料範圍必須分開驗證。
- 變更資料的 GET（設定、Session、流程操作）應改為適合的異動動詞；改動 HTTP 動詞本身不能取代授權。

## 建議能力矩陣（提案，尚非業務核定規格）

| 能力 | 建議使用者 | 資料邊界 |
|---|---|---|
| 登入／刷新 | 匿名可到入口，方法內驗證帳密或有效 Refresh Token | 憑證對應帳號 |
| 本人登出／個人資料 | 已登入本人 | 由 principal 取得本人 |
| 帳號／角色管理 | 授權身分管理員 | 可管理分行、帳號、角色白名單 |
| 設定／決策管理 | 系統或權限管理員 | 可變更設定鍵與決策範圍 |
| 分行票據查詢 | 分行經辦／主管 | 可見分行與輸入查詢取交集 |
| 中心跨行查詢 | 授權中心角色 | 銀行／群組／分行集合 |
| 覆核及整批核可 | 指定覆核人員 | 金額門檻、資料範圍、不得自核等規則待確認 |
| Session 全體管理 | 系統管理員 | 本人操作與全體操作分開 |
| 稽核報表 | 稽核或授權主管 | 分行與敏感欄位限制 |

需業務確認：角色代碼對職務、中心跨行範圍、經辦自核規則、金額門檻、SpecialLogin 可信來源、POC／快取／排程是否需要公開 HTTP，以及部署閘道是否已有其他驗證。

## 後續驗證（本次未執行）

1. 隔離環境建立匿名、一般登入、分行經辦、分行主管、中心與 uu 身分的允許／拒絕測試。
2. 驗證改動 username、id、分行與角色字串時能否越權；直接呼叫 API 繞過選單也應被阻擋。
3. 分別測試 Cookie／Bearer、登出及停權後的 Access／Refresh Token、重播與經辦自核。
4. 對照實際 EndpointDataSource／OpenAPI 與閘道設定，確認最終可達入口。
5. 使用可回復的測試資料，不對正式帳號執行密碼、角色或核可異動。

## Controller 統計

| Controller | Action 數 | 角色 uu | 僅登入 | 明確匿名 | 無授權標記 |
|---|---:|---:|---:|---:|---:|

| AbnormalListController | 4 | 0 | 0 | 0 | 4 |
| AbnormalListController2 | 2 | 0 | 0 | 0 | 2 |
| AbnormalTransactionEnquiryController | 1 | 0 | 0 | 0 | 1 |
| AccountController | 47 | 29 | 0 | 18 | 0 |
| AdvanceBillAuditorScheduleController | 3 | 0 | 0 | 0 | 3 |
| AdvanceBillAuditorScheduleDeleteController | 3 | 0 | 0 | 0 | 3 |
| BankGroupController | 5 | 0 | 0 | 0 | 5 |
| BCPReportController | 2 | 0 | 0 | 0 | 2 |
| BillCostApportionMaintainController | 7 | 0 | 0 | 0 | 7 |
| BillInfoEnquiryController | 3 | 0 | 0 | 0 | 3 |
| BillInfoEnquiryExController | 3 | 0 | 0 | 0 | 3 |
| BillLossReportMaintController | 8 | 0 | 0 | 0 | 8 |
| BillPositionController | 7 | 0 | 0 | 0 | 7 |
| BranchPreAuditorMaintController | 6 | 0 | 0 | 0 | 6 |
| BranchPreAuditorRecordController | 5 | 0 | 0 | 0 | 5 |
| BranchRefundStatisticalController | 4 | 0 | 0 | 0 | 4 |
| BrhstatusController | 5 | 0 | 0 | 0 | 5 |
| BrunchNameMaintController | 6 | 0 | 0 | 0 | 6 |
| CenterNotifiesBranchMaintController | 6 | 0 | 0 | 0 | 6 |
| CheckMrdfDataController | 1 | 0 | 0 | 0 | 1 |
| ContractTypesController | 5 | 0 | 0 | 0 | 5 |
| CostShareReviewController | 3 | 0 | 0 | 0 | 3 |
| CourtLoginMaintController | 6 | 0 | 0 | 0 | 6 |
| CustomerBanksController | 4 | 0 | 0 | 0 | 4 |
| CustomerDevicesController | 5 | 0 | 0 | 0 | 5 |
| CustomersController | 5 | 0 | 0 | 0 | 5 |
| DecisionController | 8 | 0 | 0 | 0 | 8 |
| DeviceNameClassesController | 5 | 0 | 0 | 0 | 5 |
| DispatchesController | 7 | 0 | 0 | 0 | 7 |
| DisplayMessageController | 5 | 0 | 0 | 0 | 5 |
| EntireSealApproveController | 3 | 0 | 0 | 0 | 3 |
| erdsController | 17 | 0 | 0 | 0 | 17 |
| FakeBankAccountEnquiryController | 1 | 0 | 0 | 0 | 1 |
| GenericFormCodesController | 5 | 0 | 0 | 0 | 5 |
| HistoryBackupEnquiryController | 1 | 0 | 0 | 0 | 1 |
| LargeQREnquiryController | 1 | 0 | 0 | 0 | 1 |
| LoginController | 23 | 0 | 12 | 6 | 5 |
| MonthSheetEnqueryController1 | 1 | 0 | 0 | 0 | 1 |
| MonthSheetEnqueryController2 | 1 | 0 | 0 | 0 | 1 |
| MonthSheetEnqueryController3 | 1 | 0 | 0 | 0 | 1 |
| MonthSheetEnqueryController4 | 1 | 0 | 0 | 0 | 1 |
| MoveReserveDataController | 1 | 0 | 0 | 0 | 1 |
| NaviController | 2 | 0 | 0 | 0 | 2 |
| NiboxBillSpotCheckRecordController | 3 | 0 | 0 | 0 | 3 |
| NIDictionariesController | 21 | 0 | 0 | 0 | 21 |
| NISoftRequestsController | 10 | 0 | 0 | 0 | 10 |
| OperationProcessEnqueryController1 | 13 | 0 | 0 | 0 | 13 |
| PgLargeobjectsController | 5 | 0 | 0 | 0 | 5 |
| POCController | 24 | 0 | 0 | 0 | 24 |
| PreApprovalBillRecordController | 3 | 0 | 0 | 0 | 3 |
| PreJobSettingController | 4 | 0 | 0 | 0 | 4 |
| PreJobSettingController2 | 3 | 0 | 0 | 0 | 3 |
| PreTreatmentEnquiryController | 1 | 0 | 0 | 0 | 1 |
| ReasonSheetReprintController | 1 | 0 | 0 | 0 | 1 |
| RefundBillReasonMaintController | 6 | 0 | 0 | 0 | 6 |
| RefundExceptionController | 3 | 0 | 0 | 0 | 3 |
| RefundReasonStatisticalController | 4 | 0 | 0 | 0 | 4 |
| RefundStatisticEnquiryController | 4 | 0 | 0 | 0 | 4 |
| RegMaintContractsController | 8 | 0 | 0 | 0 | 8 |
| RegMaintPaymentsController | 5 | 0 | 0 | 0 | 5 |
| RegMaintRptsController | 6 | 0 | 0 | 0 | 6 |
| RejectBillEnquiryController1 | 1 | 0 | 0 | 0 | 1 |
| RejectBillEnquiryController2 | 1 | 0 | 0 | 0 | 1 |
| RejectBillInfoEnquiryController1 | 7 | 0 | 0 | 0 | 7 |
| RejectBillInfoEnquiryController2 | 1 | 0 | 0 | 0 | 1 |
| RejectBillInfoEnquiryController3 | 1 | 0 | 0 | 0 | 1 |
| RejectBillInfoEnquiryControllerBK | 4 | 0 | 0 | 0 | 4 |
| RestoreReserveDataController | 1 | 0 | 0 | 0 | 1 |
| RetrieveBillEnquiryController | 1 | 0 | 0 | 0 | 1 |
| RunningLightOperationController | 6 | 0 | 0 | 0 | 6 |
| SameDayRetrieveEnquiryController | 1 | 0 | 0 | 0 | 1 |
| SealBatchApproveController2 | 1 | 0 | 0 | 0 | 1 |
| SealReject2EnquiryController | 1 | 0 | 0 | 0 | 1 |
| SealReject3EnquiryController | 1 | 0 | 0 | 0 | 1 |
| SealRejectEnquiryController | 1 | 0 | 0 | 0 | 1 |
| SpotCheckBillFunctionController | 3 | 0 | 0 | 0 | 3 |
| SupervisorUploadDebitController | 4 | 0 | 0 | 0 | 4 |
| TranAccountingDateController | 1 | 0 | 0 | 0 | 1 |
| UndeductedCodeMainteController | 6 | 0 | 0 | 0 | 6 |
| UnRefundBillReasonMaintController | 6 | 0 | 0 | 0 | 6 |
| UserBranchInfoManageController | 4 | 0 | 0 | 0 | 4 |
| ViewBillInfoController | 3 | 0 | 0 | 0 | 3 |
| WorkLoadingController1 | 7 | 0 | 0 | 0 | 7 |
| WorkLoadingController2 | 2 | 0 | 0 | 0 | 2 |

## 全部 Action 對照表

路由由靜態程式重建。個別備註區分人工核對、定向檢閱及待確認，未將所有入口視為已完成業務授權驗證。


### AbnormalListController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/AbnormalList/BCPQueryAbnormalList11` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AbnormalListController.cs:43>) |
| PUT | `/api/AbnormalList/PutAbnormalList/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AbnormalListController.cs:119>) |
| POST | `/api/AbnormalList/PostAbnormalList` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AbnormalListController.cs:204>) |
| DELETE | `/api/AbnormalList/DeleteAbnormalList/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AbnormalListController.cs:238>) |

### AbnormalListController2

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/AbnormalListController2/BCPQueryPledgeSheet21` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AbnormalListController2.cs:44>) |
| PUT | `/api/AbnormalListController2/BCPQueryPledgeSheet22` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AbnormalListController2.cs:193>) |

### AbnormalTransactionEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/AbnormalTransactionEnquiry/BCPQueryAbnormalTransaction` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AbnormalTransactionContentEnquiryController.cs:37>) |

### AccountController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| POST | `/api/Account/GetUsersOnRole` | 明確匿名 | 匿名帳號／角色／Claims 入口；需限制身分管理權限及目標範圍。完整方法呼叫鏈待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:85>) |
| POST | `/api/Account/QueryUsers` | 明確匿名 | P1／已核對：匿名；角色檢查是篩選查詢目標，分行由輸入決定，非操作者授權。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:139>) |
| POST | `/api/Account/QueryUsersForUpdate` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:262>) |
| POST | `/api/Account/UpdateUser` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:362>) |
| POST | `/api/Account/UpdateUser2` | 明確匿名 | P0／已核對：匿名；先移除目標全部角色／Claims，再更新及呼叫新增角色／Claims；目前身分僅用於稽核。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:443>) |
| POST | `/api/Account/UpdateUserPending` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:586>) |
| POST | `/api/Account/DiscardUpdateUserPending` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:648>) |
| POST | `/api/Account/ApproveUpdateUserPending` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:683>) |
| POST | `/api/Account/GetUpdatePendingUser` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:736>) |
| GET | `/api/Account/GetAllUsers` | 明確匿名 | P1／已核對：匿名列全部帳號、分行、角色、Claims；內部 GetUserData 呼叫不另執行 MVC 授權。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:765>) |
| POST | `/api/Account/AddUser` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:830>) |
| POST | `/api/Account/AddUser2` | 明確匿名 | P0／已核對：匿名建立帳號與 Claims；角色走 _AddUserRole2／SectionPermit，但 helper 鍵比對失效且其他異動在先。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1027>) |
| POST | `/api/Account/ActionPending` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1251>) |
| POST | `/api/Account/ApproveActionPending` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1327>) |
| POST | `/api/Account/GetActionPending` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1376>) |
| POST | `/api/Account/DiscardActionPending` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1406>) |
| POST | `/api/Account/GetUserData` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1435>) |
| POST | `/api/Account/DeleteUser` | 明確匿名 | P0／已核對：匿名；直接刪除指定帳號，未見操作者／資料範圍檢查。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1578>) |
| POST | `/api/Account/EditUserPass` | 明確匿名 | P0／已核對：匿名；自行產生 Reset Token 並重設指定帳號密碼，未檢查舊密碼、外部重設憑證或操作者資格。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1821>) |
| GET | `/api/Account/GetRoles` | 明確匿名 | 匿名帳號／角色／Claims 入口；需限制身分管理權限及目標範圍。完整方法呼叫鏈待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1926>) |
| POST | `/api/Account/GetUserRoles` | 明確匿名 | 匿名帳號／角色／Claims 入口；需限制身分管理權限及目標範圍。完整方法呼叫鏈待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1967>) |
| GET | `/api/Account/GetDetailedUserRoles` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:1997>) |
| POST | `/api/Account/AddRole` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2043>) |
| POST | `/api/Account/AddUserRole` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2153>) |
| POST | `/api/Account/AddUserRole2` | 明確匿名 | P0／已核對：匿名；僅確認目標帳號及角色存在，直接 AddToRoleAsync，沒有 SectionPermit。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2262>) |
| POST | `/api/Account/DeleteRole` | 明確匿名 | P0／已核對：匿名；有系統角色禁止刪除及 SectionPermit，後者缺規則放行且鍵比對不符。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2378>) |
| POST | `/api/Account/RemoveUserRole` | 明確匿名 | P0／已核對：匿名；SectionPermit 使用完整鍵比對裸角色，無匹配時放行。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2502>) |
| GET | `/api/Account/GetClaimTypes` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2625>) |
| POST | `/api/Account/GetRoleClaims` | 明確匿名 | 匿名帳號／角色／Claims 入口；需限制身分管理權限及目標範圍。完整方法呼叫鏈待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2674>) |
| POST | `/api/Account/GetUserClaims` | 明確匿名 | 匿名帳號／角色／Claims 入口；需限制身分管理權限及目標範圍。完整方法呼叫鏈待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2737>) |
| POST | `/api/Account/AddRoleClaim` | 明確匿名 | P0／已核對：匿名新增指定角色 Claims，僅目標存在及輸入檢查。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2798>) |
| POST | `/api/Account/AddUserClaim` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:2931>) |
| POST | `/api/Account/AddUserClaim2` | 明確匿名 | P0／已核對：匿名新增指定帳號 Claims，未見操作者／分行限制。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3049>) |
| POST | `/api/Account/RemoveRoleClaim` | 明確匿名 | 匿名帳號／角色／Claims 入口；需限制身分管理權限及目標範圍。完整方法呼叫鏈待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3190>) |
| POST | `/api/Account/RemoveUserClaim` | 明確匿名 | 匿名帳號／角色／Claims 入口；需限制身分管理權限及目標範圍。完整方法呼叫鏈待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3324>) |
| POST | `/api/Account/EnableLockoutAccounts` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3511>) |
| POST | `/api/Account/DisableLockoutAccounts` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3597>) |
| GET | `/api/Account/HasClaim` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3714>) |
| GET | `/api/Account/AllClaimTypes` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3740>) |
| POST | `/api/Account/IsInAnyRole` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3820>) |
| POST | `/api/Account/IsInAllRole` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3874>) |
| POST | `/api/Account/HasClaimAny` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3913>) |
| POST | `/api/Account/HasClaimAll` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:3967>) |
| GET | `/api/Account/UserHasClaim` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:4020>) |
| GET | `/api/Account/GetUserClaim` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:4091>) |
| POST | `/api/Account/UserHasClaimAny` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:4151>) |
| POST | `/api/Account/UserHasClaimAll` | 角色 uu | 有角色 uu 限制；目標帳號／分行範圍及經辦覆核分離待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/AccountController.cs:4182>) |

### AdvanceBillAuditorScheduleController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/AdvanceBillAuditorSchedule/InitialABAS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AdvanceBillAuditorScheduleController.cs:31>) |
| POST | `/api/AdvanceBillAuditorSchedule/SubmitABAS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AdvanceBillAuditorScheduleController.cs:42>) |
| POST | `/api/AdvanceBillAuditorSchedule/SubmitInvalidABAS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AdvanceBillAuditorScheduleController.cs:77>) |

### AdvanceBillAuditorScheduleDeleteController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/AdvanceBillAuditorScheduleDelete/InitialABAS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AdvanceBillAuditorScheduleDeleteController.cs:31>) |
| POST | `/api/AdvanceBillAuditorScheduleDelete/SubmitABAS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AdvanceBillAuditorScheduleDeleteController.cs:42>) |
| POST | `/api/AdvanceBillAuditorScheduleDelete/SubmitInvalidABAS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/AdvanceBillAuditorScheduleDeleteController.cs:99>) |

### BankGroupController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BankGroup/GetBankGroups` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BankGroupController.cs:37>) |
| GET | `/api/BankGroup/GetBankGroup/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BankGroupController.cs:99>) |
| PUT | `/api/BankGroup/PutBankGroup/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BankGroupController.cs:165>) |
| POST | `/api/BankGroup/PostBankGroup` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BankGroupController.cs:343>) |
| DELETE | `/api/BankGroup/DeleteBankGroup/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BankGroupController.cs:394>) |

### BCPReportController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| POST | `/api/BCPReport/BCPQueryLogin` | 無授權標記 | P1／定向檢閱：未授權登入／登出紀錄查詢；需稽核權限與資料範圍。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/BCPReportController.cs:62>) |
| POST | `/api/BCPReport/QueryControllerTrace` | 無授權標記 | P1／已核對：未授權；P_IsAuthenticated 是紀錄篩選，非登入檢查。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/BCPReportController.cs:208>) |

### BillCostApportionMaintainController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/BillCostApportionMaintain/BillCostApportionMaintainCheck1` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillCostApportionMaintainController.cs:47>) |
| PUT | `/api/BillCostApportionMaintain/BillCostApportionMaintainCheck2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillCostApportionMaintainController.cs:176>) |
| PUT | `/api/BillCostApportionMaintain/BillCostApportionMaintainQuery11` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillCostApportionMaintainController.cs:258>) |
| PUT | `/api/BillCostApportionMaintain/BillCostApportionMaintainQuery12` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillCostApportionMaintainController.cs:560>) |
| PUT | `/api/BillCostApportionMaintain/BillCostApportionMaintainQuery21` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillCostApportionMaintainController.cs:781>) |
| PUT | `/api/BillCostApportionMaintain/BillCostApportionMaintainQuery22` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillCostApportionMaintainController.cs:852>) |
| PUT | `/api/BillCostApportionMaintain/BillCostApportionMaintain1` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillCostApportionMaintainController.cs:938>) |

### BillInfoEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BillInfoEnquiry/InitialBIE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillInfoEnquiryController.cs:29>) |
| POST | `/api/BillInfoEnquiry/SubmitBIE` | 無授權標記 | P1／已核對：未授權，分行由 inData.ErdA3 篩選，未與已驗證身分可見分行交集。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillInfoEnquiryController.cs:58>) |
| PUT | `/api/BillInfoEnquiry/SubmitInvalidBIE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillInfoEnquiryController.cs:145>) |

### BillInfoEnquiryExController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BillInfoEnquiryEx/InitialBIE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillInfoEnquiryExController.cs:29>) |
| POST | `/api/BillInfoEnquiryEx/SubmitBIE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillInfoEnquiryExController.cs:58>) |
| PUT | `/api/BillInfoEnquiryEx/SubmitInvalidBIE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillInfoEnquiryExController.cs:236>) |

### BillLossReportMaintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BillLossReportMaint/InitialBLRM01` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:31>) |
| PUT | `/api/BillLossReportMaint/UpdateBLRM01` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:64>) |
| GET | `/api/BillLossReportMaint/InitialBLRM02` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:114>) |
| PUT | `/api/BillLossReportMaint/UpdateBLRM02` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:140>) |
| GET | `/api/BillLossReportMaint/InitialBLRM03` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:176>) |
| PUT | `/api/BillLossReportMaint/UpdateBLRM03` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:201>) |
| POST | `/api/BillLossReportMaint/SubmitBLRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:235>) |
| POST | `/api/BillLossReportMaint/SubmitInvalidBLRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillLossReportMaintController.cs:249>) |

### BillPositionController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BillPosition/InitialBP` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillPositionController.cs:33>) |
| POST | `/api/BillPosition/SubmitBP` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillPositionController.cs:46>) |
| POST | `/api/BillPosition/SubmitInvalidBP` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillPositionController.cs:86>) |
| GET | `/api/BillPosition/GetFlow` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillPositionController.cs:92>) |
| GET | `/api/BillPosition/GetLdapStatistics` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillPositionController.cs:260>) |
| POST | `/api/BillPosition/GetLdapStatisticsByAccount` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillPositionController.cs:271>) |
| POST | `/api/BillPosition/GetLdapStatisticsByAccount2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BillPositionController.cs:368>) |

### BranchPreAuditorMaintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BranchPreAuditorMaint/InitialUserInfoBPAM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorMaintController.cs:30>) |
| GET | `/api/BranchPreAuditorMaint/InitialBPAM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorMaintController.cs:48>) |
| POST | `/api/BranchPreAuditorMaint/SubmitBPAM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorMaintController.cs:77>) |
| POST | `/api/BranchPreAuditorMaint/InsertBPAM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorMaintController.cs:98>) |
| POST | `/api/BranchPreAuditorMaint/DeleteBPAM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorMaintController.cs:136>) |
| POST | `/api/BranchPreAuditorMaint/SubmitInvalidBPAM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorMaintController.cs:157>) |

### BranchPreAuditorRecordController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BranchPreAuditorRecord/InitialUserInfoBPAR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorRecordController.cs:34>) |
| GET | `/api/BranchPreAuditorRecord/InitialBPAR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorRecordController.cs:52>) |
| POST | `/api/BranchPreAuditorRecord/UpdateBPAR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorRecordController.cs:99>) |
| POST | `/api/BranchPreAuditorRecord/SubmitBPAR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorRecordController.cs:268>) |
| POST | `/api/BranchPreAuditorRecord/SubmitInvalidBPAM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchPreAuditorRecordController.cs:288>) |

### BranchRefundStatisticalController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BranchRefundStatistical/InitialBRS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchRefundStatisticalController.cs:27>) |
| POST | `/api/BranchRefundStatistical/SubmitBRS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchRefundStatisticalController.cs:56>) |
| POST | `/api/BranchRefundStatistical/InitialBRS4Erddn` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchRefundStatisticalController.cs:164>) |
| POST | `/api/BranchRefundStatistical/SubmitInvalidBRS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BranchRefundStatisticalController.cs:226>) |

### BrhstatusController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `api/Brhstatus` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/BrhstatusController.cs:28>) |
| GET | `api/Brhstatus/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/BrhstatusController.cs:53>) |
| PUT | `api/Brhstatus/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/BrhstatusController.cs:68>) |
| POST | `api/Brhstatus` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/BrhstatusController.cs:100>) |
| DELETE | `api/Brhstatus/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/BrhstatusController.cs:115>) |

### BrunchNameMaintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/BrunchNameMaint/InitialBNM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BrunchNameMaintController.cs:27>) |
| POST | `/api/BrunchNameMaint/SubmitBNM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BrunchNameMaintController.cs:50>) |
| POST | `/api/BrunchNameMaint/InsertBNM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BrunchNameMaintController.cs:64>) |
| PUT | `/api/BrunchNameMaint/UpdateBNM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BrunchNameMaintController.cs:110>) |
| DELETE | `/api/BrunchNameMaint/DeleteBNM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BrunchNameMaintController.cs:155>) |
| POST | `/api/BrunchNameMaint/SubmitInvalidBNM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/BrunchNameMaintController.cs:197>) |

### CenterNotifiesBranchMaintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/CenterNotifiesBranchMaint/InitialCNBM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CenterNotifiesBranchMaintController.cs:27>) |
| POST | `/api/CenterNotifiesBranchMaint/SubmitCNBM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CenterNotifiesBranchMaintController.cs:54>) |
| POST | `/api/CenterNotifiesBranchMaint/InsertCNBM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CenterNotifiesBranchMaintController.cs:68>) |
| PUT | `/api/CenterNotifiesBranchMaint/UpdateCNBM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CenterNotifiesBranchMaintController.cs:114>) |
| DELETE | `/api/CenterNotifiesBranchMaint/DeleteCNBM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CenterNotifiesBranchMaintController.cs:160>) |
| POST | `/api/CenterNotifiesBranchMaint/SubmitInvalidCNBM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CenterNotifiesBranchMaintController.cs:202>) |

### CheckMrdfDataController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/CheckMrdfData/CheckMrdfData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CheckMrdfDataController.cs:42>) |

### ContractTypesController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/ContractTypes/GetContractTypes` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/ContractTypesController.cs:33>) |
| GET | `/api/ContractTypes/GetContractType/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/ContractTypesController.cs:73>) |
| PUT | `/api/ContractTypes/PutContractType/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/ContractTypesController.cs:127>) |
| POST | `/api/ContractTypes/PostContractType` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/ContractTypesController.cs:225>) |
| DELETE | `/api/ContractTypes/DeleteContractType/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/ContractTypesController.cs:269>) |

### CostShareReviewController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/CostShareReview/InitialCSR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CostShareReviewController.cs:31>) |
| POST | `/api/CostShareReview/SubmitCSR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CostShareReviewController.cs:44>) |
| POST | `/api/CostShareReview/SubmitInvalidCSR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CostShareReviewController.cs:162>) |

### CourtLoginMaintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/CourtLoginMaint/InitialCLM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CourtLoginMaintController.cs:27>) |
| POST | `/api/CourtLoginMaint/SubmitCLM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CourtLoginMaintController.cs:54>) |
| POST | `/api/CourtLoginMaint/InsertCLM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CourtLoginMaintController.cs:68>) |
| PUT | `/api/CourtLoginMaint/UpdateCLM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CourtLoginMaintController.cs:118>) |
| DELETE | `/api/CourtLoginMaint/DeleteCLM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CourtLoginMaintController.cs:167>) |
| POST | `/api/CourtLoginMaint/SubmitInvalidCLM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/CourtLoginMaintController.cs:208>) |

### CustomerBanksController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/CustomerBanks/GetCustomerBanks` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerBanksController.cs:33>) |
| GET | `/api/CustomerBanks/GetCustomerBank/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerBanksController.cs:71>) |
| POST | `/api/CustomerBanks/PostCustomerBank` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerBanksController.cs:124>) |
| DELETE | `/api/CustomerBanks/DeleteCustomerBank/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerBanksController.cs:166>) |

### CustomerDevicesController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/CustomerDevices/GetCustomerDevices` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerDevicesController.cs:33>) |
| GET | `/api/CustomerDevices/GetCustomerDevice/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerDevicesController.cs:54>) |
| PUT | `/api/CustomerDevices/PutCustomerDevice/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerDevicesController.cs:89>) |
| POST | `/api/CustomerDevices/PostCustomerDevice` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerDevicesController.cs:134>) |
| DELETE | `/api/CustomerDevices/DeleteCustomerDevice/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomerDevicesController.cs:159>) |

### CustomersController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/Customers/GetCustomers` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomersController.cs:33>) |
| GET | `/api/Customers/GetCustomer/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomersController.cs:75>) |
| PUT | `/api/Customers/PutCustomer/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomersController.cs:131>) |
| POST | `/api/Customers/PostCustomer` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomersController.cs:538>) |
| DELETE | `/api/Customers/DeleteCustomer/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/CustomersController.cs:583>) |

### DecisionController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/Decision/GetDecisions` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:41>) |
| GET | `/api/Decision/GetDecision/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:85>) |
| PUT | `/api/Decision/PutGenericDecision/{id}` | 無授權標記 | P0／已核對：未授權；Service 寫資料庫及 Redis 決策；Items 身分僅稽核。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:142>) |
| POST | `/api/Decision/PostGenericDecision` | 無授權標記 | P0／定向檢閱：未授權新增決策並寫資料庫／Redis；應限權限管理。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:225>) |
| DELETE | `/api/Decision/DeleteGenericDecision/{id}` | 無授權標記 | P0／定向檢閱：未授權刪除決策；應限權限管理。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:316>) |
| GET | `/api/Decision/AllowRoles` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:380>) |
| GET | `/api/Decision/IsRoleAllowed` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:392>) |
| GET | `/api/Decision/IsRoleNotAllowed` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DecisionController.cs:403>) |

### DeviceNameClassesController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/DeviceNameClasses/GetDeviceNameClasses` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DeviceNameClassesController.cs:33>) |
| GET | `/api/DeviceNameClasses/GetDeviceNameClass/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DeviceNameClassesController.cs:74>) |
| PUT | `/api/DeviceNameClasses/PutDeviceNameClass/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DeviceNameClassesController.cs:129>) |
| POST | `/api/DeviceNameClasses/PostDeviceNameClass` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DeviceNameClassesController.cs:319>) |
| DELETE | `/api/DeviceNameClasses/DeleteDeviceNameClass/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DeviceNameClassesController.cs:364>) |

### DispatchesController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/Dispatches/GetDispatches` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DispatchesController.cs:30>) |
| GET | `/api/Dispatches/GetDispatch/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DispatchesController.cs:56>) |
| GET | `/api/Dispatches/InitialQuery` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DispatchesController.cs:70>) |
| POST | `/api/Dispatches/QueryDispatch` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DispatchesController.cs:76>) |
| PUT | `/api/Dispatches/PutDispatch/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DispatchesController.cs:112>) |
| POST | `/api/Dispatches/PostDispatch` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DispatchesController.cs:149>) |
| DELETE | `/api/Dispatches/DeleteDispatch/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/DispatchesController.cs:179>) |

### DisplayMessageController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/DisplayMessage/GetDisplayMessages` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/DisplayMessageController.cs:37>) |
| GET | `/api/DisplayMessage/GetDisplayMessage/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/DisplayMessageController.cs:84>) |
| PUT | `/api/DisplayMessage/PutDisplayMessage/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/DisplayMessageController.cs:135>) |
| POST | `/api/DisplayMessage/PostDisplayMessage` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/DisplayMessageController.cs:224>) |
| DELETE | `/api/DisplayMessage/DeleteDisplayMessage/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/DisplayMessageController.cs:260>) |

### EntireSealApproveController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/EntireSealApprove/InitialESA` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/EntireSealApproveControllerNon.cs:28>) |
| POST | `/api/EntireSealApprove/SubmitESA` | 無授權標記 | P0／已核對：未授權直接更新票據／LDAP 核可狀態；操作者取自 inData.ErdA11。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/EntireSealApproveControllerNon.cs:45>) |
| POST | `/api/EntireSealApprove/SubmitInvalidESA` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/EntireSealApproveControllerNon.cs:151>) |

### erdsController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/erds/Geterds` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:44>) |
| GET | `/api/erds/GeterdiInnfos` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:67>) |
| GET | `/api/erds/GeterdInfosWorking` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:129>) |
| GET | `/api/erds/Geterd/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:192>) |
| GET | `/api/erds/GeterdByDN` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:206>) |
| GET | `/api/erds/GeterdSummary` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:231>) |
| PUT | `/api/erds/Puterd/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:252>) |
| POST | `/api/erds/Posterd` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:286>) |
| DELETE | `/api/erds/Deleteerd/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:301>) |
| GET | `/api/erds/Dispatcher` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:322>) |
| GET | `/api/erds/CheckOut` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:401>) |
| GET | `/api/erds/CheckOutData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:416>) |
| GET | `/api/erds/CheckOutDataN` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:432>) |
| GET | `/api/erds/CheckOutN` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:455>) |
| POST | `/api/erds/CheckIn` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:480>) |
| POST | `/api/erds/CheckInN` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:495>) |
| GET | `/api/erds/ReadErd` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/erdsController.cs:527>) |

### FakeBankAccountEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/FakeBankAccountEnquiry/BCPQuerFakeBankAccount` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/FakeBankAccountEnquiryController.cs:43>) |

### GenericFormCodesController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/GenericFormCodes/GetGenericFormCodes` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/GenericFormCodesController.cs:50>) |
| GET | `/api/GenericFormCodes/GetGenericFormCode/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/GenericFormCodesController.cs:92>) |
| PUT | `/api/GenericFormCodes/PutGenericFormCode/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/GenericFormCodesController.cs:148>) |
| POST | `/api/GenericFormCodes/PostGenericFormCode` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/GenericFormCodesController.cs:371>) |
| DELETE | `/api/GenericFormCodes/DeleteGenericFormCode/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/GenericFormCodesController.cs:416>) |

### HistoryBackupEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/HistoryBackupEnquiry/BCPQueryHistoryBackup` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/HistoryBackupEnquiryController.cs:40>) |

### LargeQREnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/LargeQREnquiry/BCPQueryLsrgeQR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/LargeQREnquiryController.cs:39>) |

### LoginController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| POST | `/api/Login/SpecialLogin` | 明確匿名 | P0／已核對：有共享密鑰解密 userID 檢查；未見群組／分行完整性、有效期及防重播檢查；刪除重建帳號。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:89>) |
| POST | `/api/Login/SpecialLogout` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:160>) |
| POST | `/api/Login/Login` | 明確匿名 | 合理匿名入口／已核對：有帳密驗證、鎖定、重複登入及閒置檢查；仍有舊 IdentityInitial 分支。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:191>) |
| POST | `/api/Login/LoginCookie` | 明確匿名 | 合理匿名入口／已核對：帳密驗證；無 Bearer Header 時執行 Anti-forgery 驗證。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:462>) |
| POST | `/api/Login/Logout` | 登入 | 已核對：以目前 principal 找本人 Session 並清 Cookie；Access Token 是否立即撤銷另見共通問題。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:733>) |
| GET | `/api/Login/ScheduledLogout` | 無授權標記 | P1／已核對：內部排程同時公開未授權 GET，清除逾時 Session；P_IsAuthenticated 是紀錄欄位。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:783>) |
| GET | `/api/Login/ClearAllUserSession` | 無授權標記 | P1／已核對：未授權 GET 直接清除全部 Session；應限管理能力。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:849>) |
| GET | `/api/Login/ClearAUserSession` | 無授權標記 | P1／已核對：未授權 GET 清除指定帳號 Session；應限本人或管理員。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:877>) |
| POST | `/api/Login/LoginCheck` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:906>) |
| POST | `/api/Login/LoginEx` | 明確匿名 | 合理匿名入口／定向檢閱：帳密驗證、Token 簽發；多版本登入規則一致性待測。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:967>) |
| POST | `/api/Login/RefreshToken` | 明確匿名 | 合理匿名入口／已核對：驗證 principal、儲存的 Refresh Token 及期限；Session 撤銷一致性待測。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1226>) |
| POST | `/api/Login/Revoke` | 登入 | P1／已核對：僅登入，可指定 username 撤銷他人 Refresh Token，無本人／管理員檢查。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1322>) |
| POST | `/api/Login/RevokeAll` | 登入 | P1／已核對：僅登入，可撤銷全部帳號 Refresh Token，無額外管理角色。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1347>) |
| GET | `/api/Login/LastOKLogin` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1452>) |
| GET | `/api/Login/LastLogin` | 明確匿名 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1475>) |
| GET | `/api/Login/LastLoginSameIP` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1505>) |
| GET | `/api/Login/LastLogout` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1538>) |
| GET | `/api/Login/LastOKAction` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1568>) |
| GET | `/api/Login/LastOKActionInDays` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1600>) |
| GET | `/api/Login/LastOKActionInSeconds` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1633>) |
| GET | `/api/Login/LastOKActionSameIPInDays` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1664>) |
| GET | `/api/Login/LastOKActionSameIPandPortInDays` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1701>) |
| GET | `/api/Login/IdleActionSameIPInDays` | 登入 | 有登入限制；目標 username／物件的本人或管理員限制待確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/LoginController.cs:1740>) |

### MonthSheetEnqueryController1

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/MonthSheetEnqueryController1/BCPQueryMonthSheet1` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/MonthSheetEnqueryController1.cs:39>) |

### MonthSheetEnqueryController2

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/MonthSheetEnqueryController2/BCPQueryMonthSheet2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/MonthSheetEnqueryController2.cs:40>) |

### MonthSheetEnqueryController3

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/MonthSheetEnqueryController3/BCPQueryMonthSheet3` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/MonthSheetEnqueryController3.cs:40>) |

### MonthSheetEnqueryController4

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/MonthSheetEnqueryController4/BCPQueryMonthSheet4` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/MonthSheetEnqueryController4.cs:40>) |

### MoveReserveDataController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/MoveReserveData/MoveReserveData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/MoveReserveDataController.cs:41>) |

### NaviController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/Navi/Initial` | 無授權標記 | 已核對：建立選單，不構成業務 API 授權。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/NaviController.cs:84>) |
| GET | `/api/Navi/GetNavMenu` | 無授權標記 | 已核對：forDisable 檢查角色／決策，例外時不禁用；只供選單。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/NaviController.cs:163>) |

### NiboxBillSpotCheckRecordController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/NiboxBillSpotCheckRecord/InitialNBSCR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/NiboxBillSpotCheckRecordController.cs:29>) |
| POST | `/api/NiboxBillSpotCheckRecord/SubmitNBSCR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/NiboxBillSpotCheckRecordController.cs:43>) |
| POST | `/api/NiboxBillSpotCheckRecord/SubmitInvalidNBSCR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/NiboxBillSpotCheckRecordController.cs:123>) |

### NIDictionariesController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/NIDictionaries/HDEL` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:150>) |
| GET | `/api/NIDictionaries/HDELKey` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:205>) |
| GET | `/api/NIDictionaries/HDELKeyStartWith` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:217>) |
| GET | `/api/NIDictionaries/HGETAllVolumns` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:228>) |
| GET | `/api/NIDictionaries/HSET` | 無授權標記 | P0／已核對：未授權 GET，接受 key／field／value 寫字典與 Redis，未見可寫鍵白名單。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:241>) |
| GET | `/api/NIDictionaries/HSETNX` | 無授權標記 | P0／定向檢閱：未授權 GET 新增字典／快取；應限管理角色及命名空間。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:257>) |
| GET | `/api/NIDictionaries/HGET` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:273>) |
| GET | `/api/NIDictionaries/HGETKeys` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:285>) |
| GET | `/api/NIDictionaries/SADD` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:311>) |
| GET | `/api/NIDictionaries/SCARD` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:354>) |
| GET | `/api/NIDictionaries/SMEMBERS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:365>) |
| GET | `/api/NIDictionaries/SISMEMBER` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:378>) |
| GET | `/api/NIDictionaries/SREM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:389>) |
| GET | `/api/NIDictionaries/SPOP` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:440>) |
| GET | `/api/NIDictionaries/SCombine` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:492>) |
| GET | `/api/NIDictionaries/SetMove` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:528>) |
| GET | `/api/NIDictionaries/HLoad` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:548>) |
| GET | `/api/NIDictionaries/LoadAppSettings` | 無授權標記 | P0／已核對：未授權 GET 將 appsettings 設定載入字典／快取。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:583>) |
| GET | `/api/NIDictionaries/GetAppSettings` | 無授權標記 | P0／已核對：未授權回傳資料庫設定 JSON，內容視資料庫而定。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:630>) |
| GET | `/api/NIDictionaries/GetAppSettingsDif` | 無授權標記 | P0／定向檢閱：未授權回傳設定差異；敏感值應限制。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:640>) |
| GET | `/api/NIDictionaries/WriteAppSettings` | 無授權標記 | P0／已核對：未授權 GET 備份並覆寫 appsettings.json，內容來自資料庫設定。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NIDictionariesController.cs:650>) |

### NISoftRequestsController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/NISoftRequests/GetNISoftRequests` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:52>) |
| GET | `/api/NISoftRequests/GetNISoftRequest/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:94>) |
| GET | `/api/NISoftRequests/GetPendingNISoftRequests` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:149>) |
| GET | `/api/NISoftRequests/GetNISoftRequestByApplicantCode` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:202>) |
| PUT | `/api/NISoftRequests/PutNISoftRequest/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:259>) |
| POST | `/api/NISoftRequests/PostNISoftRequest` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:315>) |
| DELETE | `/api/NISoftRequests/DeleteNISoftRequest/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:371>) |
| GET | `/api/NISoftRequests/CheckoutNISoftRequestPDFSubmit` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:430>) |
| GET | `/api/NISoftRequests/CheckoutNISoftRequestPDFFile` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:464>) |
| GET | `/api/NISoftRequests/DataForSignNISoftRequest` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/NISoftRequestController.cs:492>) |

### OperationProcessEnqueryController1

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess11` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:37>) |
| PUT | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess12` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:139>) |
| PUT | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess13` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:533>) |
| PUT | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess14` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:729>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess15` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:855>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess16` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:898>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess17` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:1111>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess18` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:1128>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess25` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:1159>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess26` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:1197>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationProcess27` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:1398>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationMrdf10` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:1409>) |
| GET | `/api/OperationProcessEnqueryController1/BCPQueryOperationMrdf11` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/OperationProcessEnqueryController1.cs:1447>) |

### PgLargeobjectsController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `api/PgLargeobjects` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/PgLargeobjectsController.cs:25>) |
| GET | `api/PgLargeobjects/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/PgLargeobjectsController.cs:32>) |
| PUT | `api/PgLargeobjects/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/PgLargeobjectsController.cs:47>) |
| POST | `api/PgLargeobjects` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/PgLargeobjectsController.cs:78>) |
| DELETE | `api/PgLargeobjects/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/PgLargeobjectsController.cs:88>) |

### POCController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/POC/GetActionData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:68>) |
| GET | `/api/POC/GetUserData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:82>) |
| POST | `/api/POC/PostActionData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:104>) |
| GET | `/api/POC/ActionComplete` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:160>) |
| GET | `/api/POC/ActionSuspend` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:175>) |
| GET | `/api/POC/ActionResume` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:187>) |
| GET | `/api/POC/GetComboboxData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:338>) |
| GET | `/api/POC/UpdateCachePerItem` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:353>) |
| POST | `/api/POC/UpdateCacheForItems` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:389>) |
| GET | `/api/POC/JumpToPerItem` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:428>) |
| GET | `/api/POC/ToDoPerItem` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:465>) |
| GET | `/api/POC/ValidatePerItem` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:500>) |
| GET | `/api/POC/GetCallPOCHint` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:519>) |
| POST | `/api/POC/ModelPostData2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:541>) |
| POST | `/api/POC/ModelPostData3` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:559>) |
| GET | `/api/POC/ModelGetDataPerCase3` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:578>) |
| GET | `/api/POC/ModelGetData3` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:592>) |
| GET | `/api/POC/ModelJumpToPerItem` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:616>) |
| GET | `/api/POC/ToDoModelPerItem` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:660>) |
| GET | `/api/POC/GetMenuXML` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:778>) |
| GET | `/api/POC/GetMenu` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:842>) |
| GET | `/api/POC/GetMenu11` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:2681>) |
| GET | `/api/POC/GetMenu10` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:5097>) |
| GET | `/api/POC/GetMenuItemDetail` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/POCController.cs:7043>) |

### PreApprovalBillRecordController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/PreApprovalBillRecord/InitialPABR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreApprovalBillRecordController.cs:29>) |
| POST | `/api/PreApprovalBillRecord/SubmitPABR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreApprovalBillRecordController.cs:44>) |
| POST | `/api/PreApprovalBillRecord/SubmitInvalidPABR` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreApprovalBillRecordController.cs:119>) |

### PreJobSettingController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/PreJobSetting/Initial` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreJobSettingController.cs:30>) |
| PUT | `/api/PreJobSetting/Submit0` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreJobSettingController.cs:76>) |
| PUT | `/api/PreJobSetting/Submit` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreJobSettingController.cs:113>) |
| PUT | `/api/PreJobSetting/SubmitInvalid` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreJobSettingController.cs:173>) |

### PreJobSettingController2

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/PreJobSettingController2/Initial2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreJobSettingController2.cs:42>) |
| PUT | `/api/PreJobSettingController2/Submit2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreJobSettingController2.cs:106>) |
| PUT | `/api/PreJobSettingController2/SubmitInvalid2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreJobSettingController2.cs:264>) |

### PreTreatmentEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/PreTreatmentEnquiry/BCPQueryPreTreatment` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/PreTreatmentEnquiryController.cs:36>) |

### ReasonSheetReprintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/ReasonSheetReprint/BCPQueryReasonSheetReprint` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/ReasonSheetReprintController.cs:39>) |

### RefundBillReasonMaintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RefundBillReasonMaint/InitialRBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundBillReasonMaintController.cs:27>) |
| POST | `/api/RefundBillReasonMaint/SubmitRBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundBillReasonMaintController.cs:56>) |
| POST | `/api/RefundBillReasonMaint/InsertRBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundBillReasonMaintController.cs:70>) |
| PUT | `/api/RefundBillReasonMaint/UpdateRBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundBillReasonMaintController.cs:126>) |
| DELETE | `/api/RefundBillReasonMaint/DeleteRBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundBillReasonMaintController.cs:175>) |
| POST | `/api/RefundBillReasonMaint/SubmitInvalidRBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundBillReasonMaintController.cs:217>) |

### RefundExceptionController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RefundException/InitialRE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundExceptionController.cs:27>) |
| POST | `/api/RefundException/SubmitRE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundExceptionController.cs:77>) |
| POST | `/api/RefundException/SubmitInvalidRE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundExceptionController.cs:115>) |

### RefundReasonStatisticalController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RefundReasonStatistical/InitialRRS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundReasonStatisticalController.cs:27>) |
| POST | `/api/RefundReasonStatistical/SubmitRRS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundReasonStatisticalController.cs:116>) |
| POST | `/api/RefundReasonStatistical/InitialBRS4Erddn` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundReasonStatisticalController.cs:210>) |
| POST | `/api/RefundReasonStatistical/SubmitInvalidRRS` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundReasonStatisticalController.cs:261>) |

### RefundStatisticEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RefundStatisticEnquiry/InitialRSE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundStatisticEnquiryController.cs:28>) |
| POST | `/api/RefundStatisticEnquiry/SubmitRSE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundStatisticEnquiryController.cs:57>) |
| POST | `/api/RefundStatisticEnquiry/SubmitRSEEx` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundStatisticEnquiryController.cs:193>) |
| POST | `/api/RefundStatisticEnquiry/SubmitInvalidRSE` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RefundStatisticEnquiryController.cs:286>) |

### RegMaintContractsController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RegMaintContracts/GetRegMaintContracts` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:38>) |
| GET | `/api/RegMaintContracts/GetRegMaintContract/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:80>) |
| GET | `/api/RegMaintContracts/GetRegMaintContractsForRpt` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:135>) |
| PUT | `/api/RegMaintContracts/PutRegMaintContract/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:439>) |
| POST | `/api/RegMaintContracts/PostRegMaintContract` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:813>) |
| DELETE | `/api/RegMaintContracts/DeleteRegMaintContract/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:888>) |
| PUT | `/api/RegMaintContracts/UpdateRegMaintContractCustomer/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:975>) |
| PUT | `/api/RegMaintContracts/UpdateRegMaintContractType/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintContractsController.cs:1002>) |

### RegMaintPaymentsController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RegMaintPayments/GetRegMaintPayments` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintPaymentsController.cs:33>) |
| GET | `/api/RegMaintPayments/GetRegMaintPayment/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintPaymentsController.cs:54>) |
| PUT | `/api/RegMaintPayments/PutRegMaintPayment/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintPaymentsController.cs:89>) |
| POST | `/api/RegMaintPayments/PostRegMaintPayment` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintPaymentsController.cs:134>) |
| DELETE | `/api/RegMaintPayments/DeleteRegMaintPayment/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintPaymentsController.cs:159>) |

### RegMaintRptsController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RegMaintRpts/GetRegMaintRpts` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintRptsController.cs:33>) |
| GET | `/api/RegMaintRpts/GetRegMaintRpt/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintRptsController.cs:55>) |
| GET | `/api/RegMaintRpts/GetRegMaintRptDTO` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintRptsController.cs:89>) |
| PUT | `/api/RegMaintRpts/PutRegMaintRpt/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintRptsController.cs:188>) |
| POST | `/api/RegMaintRpts/PostRegMaintRpt` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintRptsController.cs:233>) |
| DELETE | `/api/RegMaintRpts/DeleteRegMaintRpt/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/Controllers/RegMaintRptsController.cs:258>) |

### RejectBillEnquiryController1

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/RejectBillEnquiryController1/BCPQueryRejectBill1` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillEnquiryController1.cs:42>) |

### RejectBillEnquiryController2

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/RejectBillEnquiryController2/BCPQueryRejectBill2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillEnquiryController2.cs:39>) |

### RejectBillInfoEnquiryController1

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/RejectBillInfoEnquiryController1/BCPQueryRejectBillInfo11` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController1.cs:45>) |
| PUT | `/api/RejectBillInfoEnquiryController1/BCPQueryRejectBillInfo12` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController1.cs:122>) |
| PUT | `/api/RejectBillInfoEnquiryController1/BCPQueryRejectBillInfo13` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController1.cs:198>) |
| PUT | `/api/RejectBillInfoEnquiryController1/BCPQueryRejectBillInfo14` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController1.cs:287>) |
| PUT | `/api/RejectBillInfoEnquiryController1/BCPQueryRejectBillInfo15` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController1.cs:371>) |
| PUT | `/api/RejectBillInfoEnquiryController1/BCPQueryRejectBillInfo16` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController1.cs:454>) |
| GET | `/api/RejectBillInfoEnquiryController1/LastBusinessDay` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController1.cs:588>) |

### RejectBillInfoEnquiryController2

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/RejectBillInfoEnquiryController2/BCPQueryRejectBillInfo2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController2.cs:42>) |

### RejectBillInfoEnquiryController3

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/RejectBillInfoEnquiryController3/BCPQueryRejectBillInfo3` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryController3.cs:44>) |

### RejectBillInfoEnquiryControllerBK

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/RejectBillInfoEnquiryControllerBK/BCPQueryRejectBillInfoBK1` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryControllerBK.cs:42>) |
| PUT | `/api/RejectBillInfoEnquiryControllerBK/BCPQueryRejectBillInfoBK2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryControllerBK.cs:121>) |
| PUT | `/api/RejectBillInfoEnquiryControllerBK/BCPQueryRejectBillInfoBK3` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryControllerBK.cs:200>) |
| GET | `/api/RejectBillInfoEnquiryControllerBK/LastBusinessDayBK` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RejectBillInfoEnquiryControllerBK.cs:277>) |

### RestoreReserveDataController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RestoreReserveData/RestoreReserveData` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RestoreReserveDataController.cs:40>) |

### RetrieveBillEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/RetrieveBillEnquiry/BCPQuerRetrieveBill` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RetrieveBillEnquiryController.cs:42>) |

### RunningLightOperationController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/RunningLightOperation/InitialRLO` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RunningLightOperationController.cs:27>) |
| POST | `/api/RunningLightOperation/SubmitRLO` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RunningLightOperationController.cs:54>) |
| POST | `/api/RunningLightOperation/InsertRLO` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RunningLightOperationController.cs:68>) |
| PUT | `/api/RunningLightOperation/UpdateRLO` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RunningLightOperationController.cs:114>) |
| DELETE | `/api/RunningLightOperation/DeleteRLO` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RunningLightOperationController.cs:160>) |
| POST | `/api/RunningLightOperation/SubmitInvalidRLO` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/RunningLightOperationController.cs:202>) |

### SameDayRetrieveEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/SameDayRetrieveEnquiry/BCPQuerySameDayRetrieve` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SameDayRetrieveEnquiryController.cs:38>) |

### SealBatchApproveController2

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/SealBatchApproveController2/SealBatchApprove2` | 無授權標記 | P0／定向檢閱：未授權整批核可 PUT，接受 userId；應驗證核可能力、分行及操作者。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SealBatchApproveController2.cs:41>) |

### SealReject2EnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/SealReject2Enquiry/BCPQuerySealReject2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SealRejectEnquiryController2.cs:40>) |

### SealReject3EnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/SealReject3Enquiry/BCPQuerySealReject3` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SealRejectEnquiryController3.cs:40>) |

### SealRejectEnquiryController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/SealRejectEnquiry/BCPQuerySealReject` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SealRejectEnquiryController.cs:40>) |

### SpotCheckBillFunctionController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/SpotCheckBillFunction/InitialSCBF` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SpotCheckBillFunctionController.cs:27>) |
| POST | `/api/SpotCheckBillFunction/SubmitSCBF` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SpotCheckBillFunctionController.cs:34>) |
| POST | `/api/SpotCheckBillFunction/SubmitInvalidSCBF` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SpotCheckBillFunctionController.cs:96>) |

### SupervisorUploadDebitController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/SupervisorUploadDebit/InitialTimeSUD` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SupervisorUploadDebitController.cs:26>) |
| GET | `/api/SupervisorUploadDebit/InitialSUD` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SupervisorUploadDebitController.cs:45>) |
| POST | `/api/SupervisorUploadDebit/SubmitSUD` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SupervisorUploadDebitController.cs:95>) |
| POST | `/api/SupervisorUploadDebit/SubmitInvalidSUD` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/SupervisorUploadDebitController.cs:111>) |

### TranAccountingDateController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/TranAccountingDate/EditAccountingDate` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/TranAccountingDateController.cs:40>) |

### UndeductedCodeMainteController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/UndeductedCodeMainte/InitialUCM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UndeductedCodeMainteController.cs:28>) |
| POST | `/api/UndeductedCodeMainte/SubmitUCM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UndeductedCodeMainteController.cs:61>) |
| POST | `/api/UndeductedCodeMainte/InsertUCM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UndeductedCodeMainteController.cs:75>) |
| PUT | `/api/UndeductedCodeMainte/UpdateUCM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UndeductedCodeMainteController.cs:135>) |
| DELETE | `/api/UndeductedCodeMainte/DeleteUCM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UndeductedCodeMainteController.cs:188>) |
| POST | `/api/UndeductedCodeMainte/SubmitInvalidUCM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UndeductedCodeMainteController.cs:230>) |

### UnRefundBillReasonMaintController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/UnRefundBillReasonMaint/InitialURBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UnRefundBillReasonMaintController.cs:27>) |
| POST | `/api/UnRefundBillReasonMaint/SubmitURBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UnRefundBillReasonMaintController.cs:56>) |
| POST | `/api/UnRefundBillReasonMaint/InsertURBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UnRefundBillReasonMaintController.cs:70>) |
| PUT | `/api/UnRefundBillReasonMaint/UpdateURBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UnRefundBillReasonMaintController.cs:126>) |
| DELETE | `/api/UnRefundBillReasonMaint/DeleteURBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UnRefundBillReasonMaintController.cs:175>) |
| POST | `/api/UnRefundBillReasonMaint/SubmitInvalidURBRM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UnRefundBillReasonMaintController.cs:217>) |

### UserBranchInfoManageController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/UserBranchInfoManage/InitialUBIM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UserBranchInfoManageController.cs:30>) |
| POST | `/api/UserBranchInfoManage/SubmitDeleteUBIM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UserBranchInfoManageController.cs:59>) |
| POST | `/api/UserBranchInfoManage/SubmitAddUBIM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UserBranchInfoManageController.cs:77>) |
| POST | `/api/UserBranchInfoManage/SubmitInvalidUBIM` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/UserBranchInfoManageController.cs:123>) |

### ViewBillInfoController

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| GET | `/api/ViewBillInfo/InitialVBI` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/ViewBillInfoController.cs:28>) |
| POST | `/api/ViewBillInfo/SubmitVBI` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/ViewBillInfoController.cs:34>) |
| POST | `/api/ViewBillInfo/SubmitInvalidVBI` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/ViewBillInfoController.cs:170>) |

### WorkLoadingController1

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/WorkLoadingController1/BCPQueryWorkLoading1` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController1.cs:45>) |
| GET | `/api/WorkLoadingController1/GetApplys` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController1.cs:295>) |
| GET | `/api/WorkLoadingController1/GetApply/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController1.cs:346>) |
| GET | `/api/WorkLoadingController1/GetApplyByHisDate` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController1.cs:399>) |
| PUT | `/api/WorkLoadingController1/PutApply/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController1.cs:453>) |
| POST | `/api/WorkLoadingController1/PostApply` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController1.cs:618>) |
| DELETE | `/api/WorkLoadingController1/DeleteApply/{id}` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController1.cs:664>) |

### WorkLoadingController2

| HTTP | 路由 | 現有授權 | 檢查結果／待確認 | 位置 |
|---|---|---|---|---|
| PUT | `/api/WorkLoadingController2/BCPQueryWorkLoading2` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController2.cs:46>) |
| GET | `/api/WorkLoadingController2/LastWorkDay` | 無授權標記 | 全量語法盤點：無框架授權要求。完整 Service 呼叫鏈、物件範圍及業務角色待逐條確認。 | [原始碼](<C:/DockerWorks/AspireECheck (73)/AspireECheck/NIAdminV1/NIAdminV1/PageController/WorkLoadingController2.cs:280>) |



補充：RefundStatisticEnquiry.SubmitRSE 重複標記兩個 HttpPost；本表按一個 Action 計數、HTTP 欄位去重。執行期是否產生重複路由選擇器，仍需以 EndpointDataSource 驗證。

