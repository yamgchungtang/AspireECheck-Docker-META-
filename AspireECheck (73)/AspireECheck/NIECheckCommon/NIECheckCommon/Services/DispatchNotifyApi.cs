using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using static System.Net.WebRequestMethods;

namespace NIBankECheck.Services
{
    public class DispatchNotifyApi
    {
        private readonly HttpClient _http;

        public DispatchNotifyApi(HttpClient http)
        {
            _http = http;
        }

        public async Task<bool> NotifyUserAsync(
            string username,
            string message,
            string cmd = "ReceiveUserMessage",
            CancellationToken ct = default)
        {
            var url =
                $"/api/Dispatches/NotifyUser?username={Uri.EscapeDataString(username)}" +
                $"&cmd={Uri.EscapeDataString(cmd)}" +
                $"&message={Uri.EscapeDataString(message)}";

            using var resp = await _http.PostAsync(url, content: null, ct);
            return resp.IsSuccessStatusCode;
        }


        public async Task<bool> NotifyUser2Async(
            string username,
            string message,
            string message2,
            string cmd = "ReceiveUserMessage",
            CancellationToken ct = default)
        {
            var url =
                $"/api/Dispatches/NotifyUser2?username={Uri.EscapeDataString(username)}" +
                $"&cmd={Uri.EscapeDataString(cmd)}" +
                $"&message={Uri.EscapeDataString(message ?? string.Empty)}" +
                $"&message2={Uri.EscapeDataString(message2 ?? string.Empty)}";

            using var resp = await _http.PostAsync(url, content: null, ct);
            return resp.IsSuccessStatusCode;
        }

        public async Task<bool> NotifyUser0Async(
            string username,
            string cmd = "ReceiveUserMessage",
            CancellationToken ct = default)
        {
            var url =
                $"/api/Dispatches/NotifyUser0?username={Uri.EscapeDataString(username)}" +
                $"&cmd={Uri.EscapeDataString(cmd)}";

            using var resp = await _http.PostAsync(url, content: null, ct);
            return resp.IsSuccessStatusCode;
        }
        /// <summary>
        /// 泛用通知方法：
        /// messages 長度 0 -> NotifyUser0
        /// messages 長度 1 -> NotifyUser
        /// messages 長度 2 -> NotifyUser2
        /// 
        /// // 0 個訊息 -> 走 NotifyUser0
        //var ok0 = await _dispatchNotifyApi.NotifyUserGenericAsync(
        //    username: "alice");

        //// 1 個訊息 -> 走 NotifyUser
        //var ok1 = await _dispatchNotifyApi.NotifyUserGenericAsync(
        //    username: "alice",
        //    messages: new[] { "您有新的待辦事項" });

        // 2 個訊息 -> 走 NotifyUser2
        //        var ok2 = await _dispatchNotifyApi.NotifyUserGenericAsync(
        //            username: "alice",
        //            messages: new[] { "主訊息", "附加訊息" });

        //        // 自訂事件名 + 1 個訊息
        //        var ok3 = await _dispatchNotifyApi.NotifyUserGenericAsync(
        //            username: "alice",
        //            cmd: "ReceiveSigningStatus",
        //            messages: new[] { "completed" });

        //// 含 CancellationToken
        //using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        //var ok4 = await _dispatchNotifyApi.NotifyUserGenericAsync(
        //    username: "alice",
        //    ct: cts.Token,
        //    messages: new[] { "hello" });
        /// </summary>
        public async Task<bool> NotifyUserGenericAsync(
            string username,
            string cmd = "ReceiveUserMessage",
            CancellationToken ct = default,
            params string[] messages)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("username is required.", nameof(username));

            if (string.IsNullOrWhiteSpace(cmd))
                throw new ArgumentException("cmd is required.", nameof(cmd));

            var action = messages.Length switch
            {
                0 => "NotifyUser0",
                1 => "NotifyUser",
                2 => "NotifyUser2",
                _ => throw new ArgumentOutOfRangeException(nameof(messages), "Only 0~2 messages are supported.")
            };

            var sb = new StringBuilder($"/api/Dispatches/{action}");
            sb.Append($"?username={Uri.EscapeDataString(username)}");
            sb.Append($"&cmd={Uri.EscapeDataString(cmd)}");

            if (messages.Length >= 1)
                sb.Append($"&message={Uri.EscapeDataString(messages[0] ?? string.Empty)}");

            if (messages.Length >= 2)
                sb.Append($"&message2={Uri.EscapeDataString(messages[1] ?? string.Empty)}");

            using var resp = await _http.PostAsync(sb.ToString(), content: null, ct);

            return resp.IsSuccessStatusCode;
        }
        public async Task<bool> CoreNotifyUser0Async(
        string username,
        string cmd = "ReceiveUserMessage",
        CancellationToken ct = default,
        params object?[] msgs)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("username is required.", nameof(username));

            if (string.IsNullOrWhiteSpace(cmd))
                throw new ArgumentException("cmd is required.", nameof(cmd));

            var sb = new StringBuilder("/api/Dispatches/CoreNotifyUser");
            sb.Append($"?username={Uri.EscapeDataString(username)}");
            sb.Append($"&cmd={Uri.EscapeDataString(cmd)}");

            if (msgs is not null)
            {
                foreach (var msg in msgs)
                {
                    var text = msg switch
                    {
                        null => string.Empty,
                        string s => s,
                        _ => JsonSerializer.Serialize(msg)
                    };

                    sb.Append($"&msgs={Uri.EscapeDataString(text)}");
                }
            }

            using var resp = await _http.PostAsync(sb.ToString(), content: null, ct);
            return resp.IsSuccessStatusCode;
        }

        public async Task<(bool IsSuccess, string Content)> CoreNotifyUserAsync(
            string username,
            string cmd = "ReceiveUserMessage",
            CancellationToken ct = default,
            params object?[] msgs)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("username is required.", nameof(username));

            if (string.IsNullOrWhiteSpace(cmd))
                throw new ArgumentException("cmd is required.", nameof(cmd));

            var sb = new StringBuilder("/api/Dispatches/CoreNotifyUser");
            sb.Append($"?username={Uri.EscapeDataString(username)}");
            sb.Append($"&cmd={Uri.EscapeDataString(cmd)}");

            if (msgs is not null)
            {
                foreach (var msg in msgs)
                {
                    var text = msg switch
                    {
                        null => string.Empty,
                        string s => s,
                        _ => JsonSerializer.Serialize(msg)
                    };

                    sb.Append($"&msgs={Uri.EscapeDataString(text)}");
                }
            }

            using var resp = await _http.PostAsync(sb.ToString(), content: null, ct);
            var content = await resp.Content.ReadAsStringAsync(ct);
            // content 是 API 回傳內容（JSON字串）
            return (resp.IsSuccessStatusCode, content);
        }
    }
}

