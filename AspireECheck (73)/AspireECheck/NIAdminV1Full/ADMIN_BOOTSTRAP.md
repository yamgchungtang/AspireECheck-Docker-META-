# 管理員初始化

管理員初始化預設停用，不會在一般啟動時建立帳號。

首次部署且尚無 admin 帳號時，透過部署環境設定：

- `AdminBootstrap__Enabled=true`
- `NIADMIN_BOOTSTRAP_PASSWORD`：由部署祕密管理機制提供符合 Identity 密碼規則的初始密碼，勿寫入原始碼或 appsettings.json。

啟動成功後，立即停用或移除 `AdminBootstrap__Enabled`，並從部署環境移除 `NIADMIN_BOOTSTRAP_PASSWORD`。此開關需由部署端關閉；若持續啟用且日後刪除 admin，下次啟動仍會重新建立。

若 admin 已存在，初始化會略過，不更改密碼或角色。既有帳號若仍使用舊的預設密碼，需透過既有帳號管理流程另行更換。

新帳號會取得 user、uu、super、JWTRefresh 角色。帳號、角色及角色指派在同一資料庫交易中執行；任何步驟失敗會回復交易並中止啟動，避免留下部分初始化狀態。多個執行個體部署時，僅在單一執行個體啟用初始化。