
using FParsec;
using Microsoft.AspNetCore.SignalR;
using NIBankECheck.Services;
using System.Collections.Concurrent;

namespace NIBankECheck.MyHub
{
    public class FidoHub : Hub<IFidoHubClient>
    {
        private readonly IFidoRequestReplyService _replyService;


        private static readonly ConcurrentDictionary<string, List<(string Username, string ConnectionId)>> GroupMembers = new();
        private static readonly object _lock = new();

        private readonly IUserConnectionRegistry _userConnectionRegistry;

        public FidoHub(IUserConnectionRegistry userConnectionRegistry, IFidoRequestReplyService replyService)
        {
            _userConnectionRegistry = userConnectionRegistry;
            _replyService = replyService;
        }

        // ===== 新增：等待回覆的暫存 =====
        private sealed class PendingReply
        {
            public required string RequesterConnectionId { get; init; }
            public required string TargetConnectionId { get; init; }
            public required TaskCompletionSource<string> Tcs { get; init; }
        }

        private static readonly ConcurrentDictionary<string, PendingReply> _pendingReplies = new();

        public override async Task OnConnectedAsync()
        {
            await base.OnConnectedAsync();
            await Clients.All.UserConnected($"{Context.ConnectionId} 已連線");
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            _userConnectionRegistry.UnregisterByConnectionId(Context.ConnectionId);

            lock (_lock)
            {
                foreach (var group in GroupMembers.Keys.ToList())
                {
                    GroupMembers[group].RemoveAll(m => m.ConnectionId == Context.ConnectionId);
                    if (GroupMembers[group].Count == 0)
                        GroupMembers.TryRemove(group, out _);
                }
            }

            // 清掉與此連線相關的 pending reply（避免記憶體殘留）
            foreach (var kv in _pendingReplies.Where(x =>
                         x.Value.RequesterConnectionId == Context.ConnectionId ||
                         x.Value.TargetConnectionId == Context.ConnectionId).ToList())
            {
                if (_pendingReplies.TryRemove(kv.Key, out var pending))
                {
                    pending.Tcs.TrySetException(new HubException("Connection disconnected."));
                }
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task RegisterClient(string username)
        {
            var authName = Context.User?.Identity?.IsAuthenticated == true
                ? Context.User!.Identity!.Name
                : null;

            var effectiveUser = string.IsNullOrWhiteSpace(authName) ? username : authName!;
            if (string.IsNullOrWhiteSpace(effectiveUser))
                throw new HubException("Username is required.");

            _userConnectionRegistry.Register(effectiveUser, Context.ConnectionId);

            await Clients.Caller.ClientRegistered(new
            {
                username = effectiveUser,
                connectionId = Context.ConnectionId
            });
        }

        public Task UnregisterClient()
        {
            _userConnectionRegistry.UnregisterByConnectionId(Context.ConnectionId);
            return Task.CompletedTask;
        }

        public async Task JoinSigningGroup(string transactionId, string username)
        {
            lock (_lock)
            {
                GroupMembers.GetOrAdd(transactionId, _ => new())
                    .Add((username, Context.ConnectionId));
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, transactionId);
            await Clients.Group(transactionId).MemberJoined(username, GetMemberCount(transactionId));
        }

        public async Task LeaveSigningGroup(string transactionId)
        {
            lock (_lock)
            {
                if (GroupMembers.TryGetValue(transactionId, out var members))
                {
                    members.RemoveAll(m => m.ConnectionId == Context.ConnectionId);
                    if (members.Count == 0)
                        GroupMembers.TryRemove(transactionId, out _);
                }
            }

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, transactionId);
        }

        public async Task NotifyGroupMemberByUsername(string transactionId, string targetUsername, string message)
        {
            (string Username, string ConnectionId) member;

            lock (_lock)
            {
                member = GroupMembers.TryGetValue(transactionId, out var members)
                    ? members.FirstOrDefault(m => m.Username == targetUsername)
                    : default;
            }

            if (!string.IsNullOrWhiteSpace(member.ConnectionId))
            {
                await Clients.Client(member.ConnectionId).ReceiveDirectMessage(message);
            }
        }

        public async Task BroadcastToOthers(string transactionId, string fromUsername, string message)
        {
            await Clients.GroupExcept(transactionId, Context.ConnectionId)
                .ReceiveGroupMessage(fromUsername, message);
        }

        public async Task NotifyRegisteredUser(string username, string message)
        {
            var connections = _userConnectionRegistry.GetConnections(username);
            if (connections.Count == 0) return;

            await Clients.Clients(connections).ReceiveUserMessage(message);
        }

        public List<string> GetGroupMembers(string transactionId)
        {
            lock (_lock)
            {
                return GroupMembers.TryGetValue(transactionId, out var members)
                    ? members.Select(m => m.Username).ToList()
                    : new();
            }
        }

        private int GetMemberCount(string transactionId) =>
            GroupMembers.TryGetValue(transactionId, out var m) ? m.Count : 0;


        public Task<string> SendDirectAndWaitReply(string targetConnectionId, string message, int timeoutMs = 15000)
        => _replyService.SendAndWaitReplyAsync(Context.ConnectionId, targetConnectionId, message, timeoutMs);

        public Task ReplyDirectMessage(string correlationId, string reply)
        {
            _replyService.TryCompleteReply(correlationId, Context.ConnectionId, reply);
            return Task.CompletedTask;
        }

        // ===== 新增：送訊息並等待指定接收者回覆 =====
        public async Task<string> SendDirectAndWaitReply0(string targetConnectionId, string message, int timeoutMs = 15000)
        {
            if (string.IsNullOrWhiteSpace(targetConnectionId))
                throw new HubException("targetConnectionId is required.");

            var correlationId = Guid.NewGuid().ToString("N");
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            var pending = new PendingReply
            {
                RequesterConnectionId = Context.ConnectionId,
                TargetConnectionId = targetConnectionId,
                Tcs = tcs
            };

            _pendingReplies[correlationId] = pending;

            await Clients.Client(targetConnectionId)
                .ReceiveDirectMessageWithReply(correlationId, message);

            using var cts = new CancellationTokenSource(timeoutMs);
            using var ctr = cts.Token.Register(() =>
            {
                if (_pendingReplies.TryRemove(correlationId, out var p))
                {
                    p.Tcs.TrySetException(new TimeoutException($"Reply timeout after {timeoutMs} ms."));
                }
            });

            try
            {
                return await tcs.Task;
            }
            finally
            {
                _pendingReplies.TryRemove(correlationId, out _);
            }
        }

        // ===== 新增：接收者回覆 =====
        public Task ReplyDirectMessage0(string correlationId, string reply)
        {
            if (string.IsNullOrWhiteSpace(correlationId))
                throw new HubException("correlationId is required.");

            if (_pendingReplies.TryGetValue(correlationId, out var pending))
            {
                // 防止其他連線冒充回覆
                if (!string.Equals(Context.ConnectionId, pending.TargetConnectionId, StringComparison.Ordinal))
                    throw new HubException("Reply is not from expected receiver.");

                pending.Tcs.TrySetResult(reply ?? string.Empty);
            }

            return Task.CompletedTask;
        }
    }
}

//// Receiver (JS) - 接收需要回覆的訊息
//connection.on("ReceiveDirectMessageWithReply", async (correlationId, message) => {
//    const reply = `ACK: ${ message}`;
//    await connection.invoke("ReplyDirectMessage", correlationId, reply);
//});

//// Sender (JS) - 呼叫 Hub 並等待回覆
//const reply = await connection.invoke("SendDirectAndWaitReply", targetConnectionId, "hello", 15000);
//console.log("receiver reply:", reply);


//using Microsoft.AspNetCore.SignalR;
//using NIBankECheck.Services;
//using System.Collections.Concurrent;

//namespace NIBankECheck.MyHub
//{
//    /// <summary>
//    /// FidoHub — SignalR 即時通訊 Hub
//    /// 負責管理 FIDO2 簽署流程中的即時通知，支援群組加入、成員管理、
//    /// 直接訊息以及群組廣播。
//    ///
//    /// 使用方式：
//    ///   1. 客戶端呼叫 <see cref="JoinSigningGroup"/> 加入交易群組。
//    ///   2. 伺服器透過 <c>IHubContext&lt;FidoHub&gt;</c> 推送簽署結果。
//    ///   3. 客戶端監聽以下事件：
//    ///      - <c>UserConnected</c>       — 有新使用者連線
//    ///      - <c>MemberJoined</c>        — 群組有新成員
//    ///      - <c>ReceiveDirectMessage</c>  — 收到直接訊息
//    ///      - <c>ReceiveGroupMessage</c>   — 收到群組廣播訊息
//    ///      - <c>ReceiveSigningStatus</c>  — 簽署狀態更新（由控制器推送）
//    /// </summary>
//    public class FidoHub : Hub<IFidoHubClient>   // ✅ 改為強型別
//    {
//        /// <summary>
//        /// 群組成員字典（執行緒安全）。
//        /// Key = transactionId；Value = (Username, ConnectionId) 清單。
//        /// </summary>
//        private static readonly ConcurrentDictionary<string, List<(string Username, string ConnectionId)>>
//            GroupMembers = new();

//        /// <summary>
//        /// 共用鎖，保護 <see cref="GroupMembers"/> 清單的並發修改。
//        /// </summary>
//        private static readonly object _lock = new();

//        private readonly IUserConnectionRegistry _userConnectionRegistry;

//        public FidoHub(IUserConnectionRegistry userConnectionRegistry)
//        {
//            _userConnectionRegistry = userConnectionRegistry;
//        }

//        // ─────────────────────────────────────────────────────────
//        //  連線生命週期
//        // ─────────────────────────────────────────────────────────

//        /// <summary>
//        /// 客戶端建立連線時觸發。
//        /// 廣播 <c>UserConnected</c> 事件至所有客戶端。
//        /// </summary>
//        public override async Task OnConnectedAsync()
//        {
//            await base.OnConnectedAsync();
//            // ✅ 強型別呼叫，不用 SendAsync
//            await Clients.All.UserConnected($"{Context.ConnectionId} 已連線");
//        }

//        /// <summary>
//        /// 客戶端中斷連線時觸發。
//        /// 自動清除該連線在所有群組中的成員記錄。
//        /// </summary>
//        /// <param name="exception">若為非正常中斷，包含例外資訊；否則為 null。</param>
//        public override async Task OnDisconnectedAsync(Exception? exception)
//        {
//            // 先清理使用者連線註冊（非群組）
//            _userConnectionRegistry.UnregisterByConnectionId(Context.ConnectionId);

//            // 再清理群組成員
//            lock (_lock)
//            {
//                foreach (var group in GroupMembers.Keys.ToList())
//                {
//                    GroupMembers[group].RemoveAll(m => m.ConnectionId == Context.ConnectionId);
//                    if (GroupMembers[group].Count == 0)
//                        GroupMembers.TryRemove(group, out _);
//                }
//            }

//            await base.OnDisconnectedAsync(exception);
//        }

//        // ─────────────────────────────────────────────────────────
//        //  非群組客戶端註冊
//        // ─────────────────────────────────────────────────────────

//        /// <summary>
//        /// 非群組註冊：將目前連線綁定到使用者名稱。
//        /// </summary>
//        /// <param name="username">使用者名稱。</param>
//        public async Task RegisterClient(string username)
//        {
//            // 若有登入身分，優先使用 Identity.Name
//            var authName = Context.User?.Identity?.IsAuthenticated == true
//                ? Context.User!.Identity!.Name
//                : null;

//            var effectiveUser = string.IsNullOrWhiteSpace(authName) ? username : authName!;
//            if (string.IsNullOrWhiteSpace(effectiveUser))
//                throw new HubException("Username is required.");

//            _userConnectionRegistry.Register(effectiveUser, Context.ConnectionId);

//            // ✅ 強型別
//            await Clients.Caller.ClientRegistered(new
//            {
//                username = effectiveUser,
//                connectionId = Context.ConnectionId
//            });
//        }

//        /// <summary>
//        /// 解除目前連線的非群組註冊。
//        /// </summary>
//        public Task UnregisterClient()
//        {
//            _userConnectionRegistry.UnregisterByConnectionId(Context.ConnectionId);
//            return Task.CompletedTask;
//        }

//        // ─────────────────────────────────────────────────────────
//        //  群組管理
//        // ─────────────────────────────────────────────────────────

//        /// <summary>
//        /// 客戶端加入指定交易群組並記錄成員資訊。
//        /// 加入成功後廣播 <c>MemberJoined</c> 給群組內所有成員。
//        /// </summary>
//        /// <param name="transactionId">交易識別碼，作為 SignalR 群組名稱。</param>
//        /// <param name="username">加入的使用者名稱。</param>
//        /// <example>
//        /// JavaScript 呼叫範例：
//        /// <code>
//        /// await connection.invoke("JoinSigningGroup", "TXN-001", "alice");
//        /// </code>
//        /// </example>
//        public async Task JoinSigningGroup(string transactionId, string username)
//        {
//            lock (_lock)
//            {
//                GroupMembers.GetOrAdd(transactionId, _ => new())
//                    .Add((username, Context.ConnectionId));
//            }

//            await Groups.AddToGroupAsync(Context.ConnectionId, transactionId);

//            // ✅ 強型別
//            await Clients.Group(transactionId)
//                .MemberJoined(username, GetMemberCount(transactionId));
//        }

//        /// <summary>
//        /// 客戶端離開指定交易群組並移除成員記錄。
//        /// </summary>
//        /// <param name="transactionId">要離開的交易識別碼。</param>
//        public async Task LeaveSigningGroup(string transactionId)
//        {
//            lock (_lock)
//            {
//                if (GroupMembers.TryGetValue(transactionId, out var members))
//                {
//                    members.RemoveAll(m => m.ConnectionId == Context.ConnectionId);
//                    if (members.Count == 0)
//                        GroupMembers.TryRemove(transactionId, out _);
//                }
//            }

//            await Groups.RemoveFromGroupAsync(Context.ConnectionId, transactionId);
//        }

//        // ─────────────────────────────────────────────────────────
//        //  訊息傳送
//        // ─────────────────────────────────────────────────────────

//        /// <summary>
//        /// 傳送直接訊息給群組中的特定成員（依使用者名稱）。
//        /// 觸發 <c>ReceiveDirectMessage</c> 事件。
//        /// </summary>
//        /// <param name="transactionId">目標群組的交易識別碼。</param>
//        /// <param name="targetUsername">接收訊息的使用者名稱。</param>
//        /// <param name="message">要傳送的訊息內容。</param>
//        public async Task NotifyGroupMemberByUsername(
//            string transactionId, string targetUsername, string message)
//        {
//            (string Username, string ConnectionId) member;

//            lock (_lock)
//            {
//                member = GroupMembers.TryGetValue(transactionId, out var members)
//                    ? members.FirstOrDefault(m => m.Username == targetUsername)
//                    : default;
//            }

//            if (member.ConnectionId is not null)
//                // ✅ 強型別
//                await Clients.Client(member.ConnectionId).ReceiveDirectMessage(message);
//        }

//        /// <summary>
//        /// 廣播訊息給群組內除發送者外的所有成員。
//        /// 觸發 <c>ReceiveGroupMessage</c> 事件。
//        /// </summary>
//        /// <param name="transactionId">目標群組的交易識別碼。</param>
//        /// <param name="fromUsername">發送者的使用者名稱。</param>
//        /// <param name="message">要廣播的訊息內容。</param>
//        public async Task BroadcastToOthers(
//            string transactionId, string fromUsername, string message)
//        {
//            // ✅ 強型別
//            await Clients.GroupExcept(transactionId, Context.ConnectionId)
//                .ReceiveGroupMessage(fromUsername, message);
//        }

//        /// <summary>
//        /// 通知某個已註冊使用者的所有連線（不需群組）。
//        /// </summary>
//        public async Task NotifyRegisteredUser(string username, string message)
//        {
//            var connections = _userConnectionRegistry.GetConnections(username);
//            if (connections.Count == 0) return;

//            // ✅ 強型別
//            await Clients.Clients(connections).ReceiveUserMessage(message);
//        }

//        // ─────────────────────────────────────────────────────────
//        //  查詢方法
//        // ─────────────────────────────────────────────────────────

//        /// <summary>
//        /// 取得指定群組的所有成員使用者名稱清單。
//        /// </summary>
//        /// <param name="transactionId">交易識別碼。</param>
//        /// <returns>使用者名稱字串清單；若群組不存在則回傳空清單。</returns>
//        public List<string> GetGroupMembers(string transactionId)
//        {
//            lock (_lock)
//            {
//                return GroupMembers.TryGetValue(transactionId, out var members)
//                    ? members.Select(m => m.Username).ToList()
//                    : new();
//            }
//        }

//        // ─────────────────────────────────────────────────────────
//        //  私有輔助方法
//        // ─────────────────────────────────────────────────────────

//        private int GetMemberCount(string transactionId) =>
//            GroupMembers.TryGetValue(transactionId, out var m) ? m.Count : 0;

//        //////////////////////////////////////////////////////////////////
//        private static readonly ConcurrentDictionary<string, TaskCompletionSource<string>> _pendingReplies = new();

//        // 發送方呼叫：送訊息給某個 connection，並等待回覆
//        public async Task<string> SendDirectAndWaitReply(string connectionId, string message, int timeoutMs = 15000)
//        {
//            var correlationId = Guid.NewGuid().ToString("N");
//            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
//            _pendingReplies[correlationId] = tcs;

//            await Clients.Client(connectionId).SendAsync("ReceiveDirectMessage", correlationId, message);

//            using var cts = new CancellationTokenSource(timeoutMs);
//            await using var _ = cts.Token.Register(() => tcs.TrySetCanceled());

//            try
//            {
//                return await tcs.Task; // 等 receiver 回覆
//            }
//            finally
//            {
//                _pendingReplies.TryRemove(correlationId, out _);
//            }
//        }

//        // receiver 回呼 Hub
//        public Task ReplyDirectMessage(string correlationId, string reply)
//        {
//            if (_pendingReplies.TryGetValue(correlationId, out var tcs))
//            {
//                tcs.TrySetResult(reply);
//            }
//            return Task.CompletedTask;
//        }
//    }
//}
