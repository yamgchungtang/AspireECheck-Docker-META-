# LoginService／LoginController 回歸檢查

```powershell
dotnet run --project tests/LoginService.Tests/LoginService.Tests.csproj
```

測試失敗會以非零狀態結束。使用 SQLite 記憶體資料庫與 TestServer，不啟動正式 Program、不讀取正式連線、不執行 bootstrap 或正式排程。Identity 帳密結果使用測試替身；更新憑證的資料庫操作則使用隔離資料。

涵蓋 Service 登入限制、活動紀錄、JWT Claims、Session 失敗清理，以及 HTTP 層的 401／403、管理角色、本人範圍、CSRF、Cookie 期限、特殊登入／登出、Refresh Token 驗證與重播拒絕。

## 呼叫端相容性

- `POST /api/Login/Login`、`LoginEx`：保留 JSON 結果欄位，但不再自動寫入登入 Cookie。Bearer 呼叫端讀取 `token`。
- Cookie 呼叫端先 `GET /api/Login/CsrfToken`，保存回應 Cookie，讀取 `requestToken`，再以 `X-CSRF-TOKEN` 搭配同一組 Cookie 呼叫 `POST /api/Login/LoginCookie`。Token 必須由本 API 取得，其他應用的 antiforgery Token 不可直接代用。登入後身分改變，應重新取得 CSRF Token 用於後續 Cookie 異動。
- Cookie 的過期時間與 JWT 相同；不再固定為 480 分鐘。
- Cookie 驗證的 POST 操作（包含登出）需要 CSRF。一般 Bearer 操作不需要 CSRF。
- `ClearAllUserSession`、`ClearAUserSession` 改為 POST；舊 GET 會得到 405。
- `ClearAllUserSession`、`RevokeAll` 要求 `uu`。單一帳號清除／撤銷及活動查詢只允許本人或 `uu`。
- `LastLogin` 不再匿名。`ScheduledLogout`、`LastOKActionInSeconds` 是 NonAction，不再公開 HTTP 入口；排程仍可呼叫 ScheduledLogout。
- SpecialLogin 在可信外部驗證接入前回傳錯誤 10，不建立／刪除／重設帳號。SpecialLogout 現在只登出，不刪除帳號。
- 不存在帳號及密碼錯誤統一為錯誤 3。啟用雙因素時回傳錯誤 1，必須另外完成雙因素流程。
- LoginEx 共用一般登入的鎖定、雙因素、閒置及重複登入限制；只有 JWTRefresh 角色取得 Refresh Token。
- Refresh Token 必須搭配正確 issuer／audience／簽章的 Access Token，且對應 Session 存在。無 nonce 的舊更新憑證必須重新登入。同一 Refresh Token 只能更新一次。
- 啟用閒置限制時，沒有近期成功活動的帳號（包含 admin）會被拒絕；首次帳號啟用需獨立業務流程，不以帳號名稱豁免。

## 邊界

這些測試未驗證 Identity 真實密碼雜湊、正式 SQL Server 的並行鎖定、跨站前端部署或正式代理設定。登出／撤銷會阻止更新憑證繼續使用；目前 Access Token 仍依既有 JwtBearer 有效期限驗證，不代表即時撤銷。AccountController 與 NIDictionariesController 的既有授權缺口不在本次修改範圍。
