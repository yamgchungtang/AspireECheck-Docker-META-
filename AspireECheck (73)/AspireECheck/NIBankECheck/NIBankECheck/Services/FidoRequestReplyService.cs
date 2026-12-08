using FParsec;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;

namespace NIBankECheck.MyHub;

public interface IFidoRequestReplyService
{
    Task<string> SendAndWaitReplyAsync(
        string requesterConnectionId,
        string targetConnectionId,
        string message,
        int timeoutMs = 15000,
        CancellationToken ct = default);

    // 新增：object 版本
    Task<string> SendAndWaitReplyAsync(
        string requesterConnectionId,
        string targetConnectionId,
        object msg,
        int timeoutMs = 15000,
        CancellationToken ct = default);

    bool TryCompleteReply(string correlationId, string fromConnectionId, string reply);
}

public sealed class FidoRequestReplyService : IFidoRequestReplyService
{
    private readonly IHubContext<FidoHub, IFidoHubClient> _hubContext;

    private sealed class PendingReply
    {
        public required string RequesterConnectionId { get; init; }
        public required string TargetConnectionId { get; init; }
        public required TaskCompletionSource<string> Tcs { get; init; }
    }

    private static readonly ConcurrentDictionary<string, PendingReply> _pending = new();

    public FidoRequestReplyService(IHubContext<FidoHub, IFidoHubClient> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task<string> SendAndWaitReplyAsync(
        string requesterConnectionId,
        string targetConnectionId,
        string message,
        int timeoutMs = 15000,
        CancellationToken ct = default)
    {
        var correlationId = Guid.NewGuid().ToString("N");
        var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        _pending[correlationId] = new PendingReply
        {
            RequesterConnectionId = requesterConnectionId,
            TargetConnectionId = targetConnectionId,
            Tcs = tcs
        };

        await _hubContext.Clients.Client(targetConnectionId)
            .ReceiveDirectMessageWithReply(correlationId, message);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeoutMs);
        using var reg = timeoutCts.Token.Register(() =>
        {
            if (_pending.TryRemove(correlationId, out var p))
                p.Tcs.TrySetException(new TimeoutException("Reply timeout."));
        });

        try
        {
            return await tcs.Task;
        }
        finally
        {
            _pending.TryRemove(correlationId, out _);
        }
    }


    //Blazor（C#）接收端範例
    /*
     
     using Microsoft.AspNetCore.SignalR.Client;
        using System.Text.Json;

        HubConnection? _hub;

        protected override async Task OnInitializedAsync()
        {
            _hub = new HubConnectionBuilder()
                .WithUrl(Navigation.ToAbsoluteUri("/fidohub"))
                .WithAutomaticReconnect()
                .Build();

            _hub.On<string, string>("ReceiveDirectMessageWithReply", async (correlationId, message) =>
            {
                SignedDataResponseMsg7_3 resp;
                try
                {
                    var payload = JsonSerializer.Deserialize<object>(message);

                    resp = new SignedDataResponseMsg7_3
                    {
                        rCode = "0000",
                        rCodeDesc = "Success",
                        holderName = "王小明"
                    };
                }
                catch (Exception ex)
                {
                    resp = new SignedDataResponseMsg7_3
                    {
                        rCode = "0131",
                        rCodeDesc = "Client error: " + ex.Message,
                        holderName = string.Empty
                    };
                }

                await _hub.InvokeAsync("ReplyDirectMessage", correlationId, JsonSerializer.Serialize(resp));
            });

            await _hub.StartAsync();
            await _hub.InvokeAsync("RegisterClient", "9990000");
        }
     
     */

    // 新增：object 版本（序列化後呼叫 string 版本）
    public Task<string> SendAndWaitReplyAsync(
        string requesterConnectionId,
        string targetConnectionId,
        object msg,
        int timeoutMs = 15000,
        CancellationToken ct = default)
    {
        var message = JsonSerializer.Serialize(msg);
        return SendAndWaitReplyAsync(
            requesterConnectionId,
            targetConnectionId,
            message,
            timeoutMs,
            ct);
    }

    public bool TryCompleteReply(string correlationId, string fromConnectionId, string reply)
    {
        if (!_pending.TryGetValue(correlationId, out var p)) return false;
        if (!string.Equals(p.TargetConnectionId, fromConnectionId, StringComparison.Ordinal)) return false;

        p.Tcs.TrySetResult(reply ?? string.Empty);
        return true;
    }
}