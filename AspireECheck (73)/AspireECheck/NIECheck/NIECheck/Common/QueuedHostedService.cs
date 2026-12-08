namespace NIECheck.Common
{
    /// <summary>
    /// 消化 <see cref="IBackgroundTaskQueue"/> 裡的工作項目。跟 <see cref="EcBatchFileExportService"/>
    /// 一樣是個 BackgroundService，但職責不同：這裡不跑固定排程，只是不斷把佇列裡的東西拿出來執行，
    /// 每個工作項目各自用 IServiceScopeFactory.CreateAsyncScope() 開一個全新的 DI scope，執行完就釋放，
    /// 互相之間、以及跟原本送出 HTTP 回應的那個 scope，完全脫鉤。
    /// </summary>
    /// <remarks>
    /// 註冊見 Program.cs：<c>AddSingleton&lt;IBackgroundTaskQueue, BackgroundTaskQueue&gt;()</c> +
    /// <c>AddHostedService&lt;QueuedHostedService&gt;()</c>。目前唯一的使用者是
    /// IssueController.UsrSigndCheck 送出的 P3（MsgECheck）通知——見那邊呼叫
    /// <c>_backgroundTaskQueue.QueueBackgroundWorkItemAsync(...)</c> 的地方。
    /// </remarks>
    public sealed class QueuedHostedService : BackgroundService
    {
        private readonly IBackgroundTaskQueue _taskQueue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<QueuedHostedService> _logger;

        public QueuedHostedService(
            IBackgroundTaskQueue taskQueue,
            IServiceScopeFactory scopeFactory,
            ILogger<QueuedHostedService> logger)
        {
            _taskQueue = taskQueue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("QueuedHostedService：啟動，開始消化背景工作佇列。");

            while (!stoppingToken.IsCancellationRequested)
            {
                Func<IServiceProvider, CancellationToken, ValueTask>? workItem = null;
                try
                {
                    workItem = await _taskQueue.DequeueAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                try
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    await workItem(scope.ServiceProvider, stoppingToken);
                }
                catch (Exception ex)
                {
                    // 排入佇列的工作項目理論上應該自己都已經 try/catch 過一次了（見呼叫端），這裡再包一層
                    // 是最後防線——任何漏接的例外絕對不能把整個消化迴圈弄掛，否則後面排進來的工作全部
                    // 都不會被執行。
                    _logger.LogError(ex, "QueuedHostedService：執行背景工作項目時發生未預期的錯誤。");
                }
            }

            _logger.LogInformation("QueuedHostedService：停止。");
        }
    }
}
