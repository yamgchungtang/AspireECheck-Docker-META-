//var builder = DistributedApplication.CreateBuilder(args);

//var cache = builder.AddRedis("cache");

//var apiService = builder.AddProject<Projects.AspireECheck_ApiService>("apiservice");

//builder.AddProject<Projects.AspireECheck_Web>("webfrontend")
//    .WithExternalHttpEndpoints()
//    .WithReference(cache)
//    .WaitFor(cache)
//    .WithReference(apiService)
//    .WaitFor(apiService);

//builder.Build().Run();

//using Aspire.Hosting;

//var builder = DistributedApplication.CreateBuilder(args);

//// ========== 基礎設施 ==========
//var cache = builder.AddRedis("cache")
//    .WithLifetime(ContainerLifetime.Persistent);

//var sqlServer = builder.AddSqlServer("sql")
//    .WithLifetime(ContainerLifetime.Persistent)
//    .AddDatabase("admindb");  // 為 NIAdminV1 建立資料庫

//// ========== API 服務 ==========
//var apiService = builder.AddProject<Projects.AspireECheck_ApiService>("apiservice")
//    .WithReference(cache);

//// ========== NIAdminV1 (管理系統) ==========
//var niAdminV1 = builder.AddProject<Projects.NIAdminV1>("niadminv1")
//    .WithReference(cache)
//    .WithReference(sqlServer)  // 連接資料庫
//    .WaitFor(cache)
//    .WaitFor(sqlServer);

//// ========== 前端 ==========
//builder.AddProject<Projects.AspireECheck_Web>("webfrontend")
//    .WithExternalHttpEndpoints()
//    .WithReference(cache)
//    .WithReference(apiService)
//    .WithReference(niAdminV1)
//    .WaitFor(apiService)
//    .WaitFor(niAdminV1);

//builder.Build().Run();


using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

// Docker Compose 發布環境：加上這行之後，所有資源都會自動被發布成 Docker Compose 服務，
// 不需要每個資源另外設定。用 `aspire publish`（或對應版本的發布指令）產生 docker-compose.yaml。
builder.AddDockerComposeEnvironment("docker-compose");

// ========== 基礎設施 ==========
var cache = builder.AddRedis("cache")
    .WithLifetime(ContainerLifetime.Persistent);

// ========== 後端 API 服務 ==========
var apiService = builder.AddProject<Projects.AspireECheck_ApiService>("apiservice")
    .WithReference(cache);

var nieCheckApi = builder.AddProject<Projects.NIECheck>("niecheck-api")
    .WithReference(cache)
    .WaitFor(cache);

// appsettings.json 裡 NIECheckIP／ExternalPlugInIP 原本寫死 https://localhost:7321，
// 在個別容器裡這個 localhost 會變成自己，所以改用 Aspire 解析出來的 niecheck-api 容器位址覆寫。
var niBankApi = builder.AddProject<Projects.NIBankECheck>("nibank-api")
    .WithReference(cache)
    .WithReference(nieCheckApi)  // 銀行 API 依賴中台 API
    .WaitFor(nieCheckApi)
    .WithEnvironment("NIECheckIP", nieCheckApi.GetEndpoint("http"))
    .WithEnvironment("ExternalPlugInIP", nieCheckApi.GetEndpoint("http"));

// appsettings.json 的 BankECheck:BaseUrl 原本寫死 https://localhost:7320，同樣改用容器位址覆寫。
var niAdminV1 = builder.AddProject<Projects.NIAdminV1>("niadminv1-api")
    .WithExternalHttpEndpoints()
    .WithReference(cache)
    .WithReference(apiService)
    .WithReference(nieCheckApi)
    .WithReference(niBankApi)
    .WaitFor(cache)
    .WaitFor(apiService)
    .WaitFor(nieCheckApi)
    .WithEnvironment("BankECheck__BaseUrl", niBankApi.GetEndpoint("http"));

// ========== 前端應用 ==========
// appsettings.json 的 ServerIp:Debug（IsDebug=1 時實際使用的那一個）原本寫死 https://localhost:7320。
var blazorNICheck = builder.AddProject<Projects.BlazorNICheck>("blazornicheck")
    .WithExternalHttpEndpoints()
    .WithReference(nieCheckApi)
    .WithReference(niBankApi)
    .WaitFor(nieCheckApi)
    .WaitFor(niBankApi)
    .WithEnvironment("ServerIp__Debug", niBankApi.GetEndpoint("http"));

// BlazorAdminV3 已從這個 AppHost 移除：該專案本身有一批既有、跟這次 Docker 工作無關的編譯錯誤
// （Result_Model 缺 message、swagger1Client 缺多個方法/GenericDecision 類型、URLParam 缺 tag/value），
// 先讓其餘服務可以正常建置與發布，之後那些錯誤修好了再加回來。

// ========== API 測試工具（ApiTestClientBlazor） ==========
// appsettings.json 的 NIAdminV1／NIBankECheck 原本寫死 https://localhost:7130 / 7320，同樣覆寫。
var apiTestClientBlazor = builder.AddProject<Projects.ApiTestClientBlazor>("apitestclientblazor")
    .WithExternalHttpEndpoints()
    .WithReference(niBankApi)
    .WithReference(niAdminV1)
    .WaitFor(niBankApi)
    .WaitFor(niAdminV1)
    .WithEnvironment("NIAdminV1", niAdminV1.GetEndpoint("http"))
    .WithEnvironment("NIBankECheck", niBankApi.GetEndpoint("http"));

builder.AddProject<Projects.AspireECheck_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithReference(cache)
    .WithReference(apiService)
    .WithReference(blazorNICheck)
    .WaitFor(apiService);

builder.Build().Run();
