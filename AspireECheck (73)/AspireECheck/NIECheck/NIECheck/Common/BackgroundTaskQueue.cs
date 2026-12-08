using System.Threading.Channels;

namespace NIECheck.Common
{
    /// <summary>
    /// 輕量背景工作佇列（Microsoft 官方建議的 "Queued background tasks" 模式，見
    /// https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services#queued-background-tasks）。
    /// 用來把「處理完這次 HTTP 請求本身該做的事、但不該讓 Response 等它」的工作丟到背景執行——最早的
    /// 用例是 IssueController.UsrSigndCheck 送出的 P3（MsgECheck／申請訊息通知 API）：規格上 P3 本來就該
    /// 在「平台回覆 Response 1 之後」才開始計時，而它自己最長可能重試到當日 16:00（見
    /// SignedDataHelper.SendPayloadAPI05Save1Async），絕對不能讓呼叫端 await 它再回應。
    /// </summary>
    /// <remarks>
    /// 排入佇列的委派（<c>Func&lt;IServiceProvider, CancellationToken, ValueTask&gt;</c>）只會拿到一個
    /// 全新的 IServiceProvider（由 <see cref="QueuedHostedService"/> 幫每個工作項目各自開一個新的
    /// DI scope，執行完就釋放），委派本身絕對不能直接捕捉（closure 捕捉）呼叫端 Controller 身上的
    /// _context／_mapper 等 Scoped 欄位——那些欄位綁定的是原本那次 HTTP 請求的 scope，Response 送出後
    /// 隨時可能已經被 dispose，背景工作執行到一半碰到就會丟 ObjectDisposedException。需要用到的任何
    /// Scoped 依賴，一律要在委派內部透過拿到的 IServiceProvider 重新解析（或是用
    /// Microsoft.Extensions.DependencyInjection.ActivatorUtilities.CreateInstance 建一個全新的實例）。
    /// </remarks>
    public interface IBackgroundTaskQueue
    {
        /// <summary> 把一個工作項目排進佇列，稍後由 <see cref="QueuedHostedService"/> 背景執行。 </summary>
        ValueTask QueueBackgroundWorkItemAsync(Func<IServiceProvider, CancellationToken, ValueTask> workItem);

        /// <summary> 取出下一個工作項目；佇列是空的時候會等到有東西排進來，或 <paramref name="ct"/> 取消。 </summary>
        ValueTask<Func<IServiceProvider, CancellationToken, ValueTask>> DequeueAsync(CancellationToken ct);
    }

    /// <summary>
    /// <see cref="IBackgroundTaskQueue"/> 的預設實作，底層用 System.Threading.Channels.Channel。
    /// 註冊為 Singleton（見 Program.cs），排入端（例如各 Controller）跟消化端
    /// （<see cref="QueuedHostedService"/>）共用同一份 Channel 實例。
    /// </summary>
    public sealed class BackgroundTaskQueue : IBackgroundTaskQueue
    {
        private readonly Channel<Func<IServiceProvider, CancellationToken, ValueTask>> _channel;

        /// <param name="capacity">
        /// 佇列容量上限。滿了之後排入端（QueueBackgroundWorkItemAsync）會等待，而不是無限制排隊吃光
        /// 記憶體——目前的用例（P3 通知）短時間內量不會很大，真的滿了代表背景服務本身卡住了，讓排入端
        /// 稍微等一下是合理的保護，而不是無聲把工作項目丟掉。
        /// </param>
        public BackgroundTaskQueue(int capacity = 200)
        {
            var options = new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait
            };
            _channel = Channel.CreateBounded<Func<IServiceProvider, CancellationToken, ValueTask>>(options);
        }

        public async ValueTask QueueBackgroundWorkItemAsync(Func<IServiceProvider, CancellationToken, ValueTask> workItem)
        {
            if (workItem == null)
                throw new ArgumentNullException(nameof(workItem));

            await _channel.Writer.WriteAsync(workItem);
        }

        public async ValueTask<Func<IServiceProvider, CancellationToken, ValueTask>> DequeueAsync(CancellationToken ct)
        {
            return await _channel.Reader.ReadAsync(ct);
        }
    }
}
