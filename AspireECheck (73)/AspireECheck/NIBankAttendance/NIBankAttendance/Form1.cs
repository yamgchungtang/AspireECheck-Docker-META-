using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using NIBankAttendance.Services;
using System.Diagnostics;
using System.Text.Json;

using Telerik.Licensing.Status;
namespace NIBankAttendance
{
    /*
     
     Form1 啟動
    │
    ▼
            _connection.StartAsync()          ← 建立 SignalR 連線
                │
                ▼
            InvokeAsync("RegisterClient", _username)   ← 呼叫 Hub 方法
                │
                ▼ (Hub 執行完後)
            Clients.Caller.ClientRegistered({ username, connectionId })
                │
                ▼
            On<JsonElement>("ClientRegistered", ...)   ← Form1 接收
                │
                ▼
            AppendMessage("註冊成功", "Server", "使用者：admin，連線ID：abc123")
     
     
     */
    public class ClientRegisteredDto
    {
        public string Username { get; set; } = "";
        public string ConnectionId { get; set; } = "";
    }

    public partial class Form1 : Form
    {
        private HubConnection? _connection;
        private NotifyIcon _notifyIcon = null!;
        private readonly IConfiguration _config;
        private readonly AuthService _authService;
        private string _username = string.Empty;
        private string _transactionId = string.Empty;

        private ListBox _logBox = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9f),
            HorizontalScrollbar = true
        };

        private Process? _listeningProcess;

       

        private bool _listeningProcessRunning;
        // ✅ 加入無參數建構子供 Designer 使用
        public Form1()
        {
            InitializeComponent();
        }

        // 實際使用的建構子
        public Form1(IConfiguration configuration, AuthService authService, string username)
        {
            _config = configuration;
            _authService = authService;
            _username = username;
            _transactionId = configuration["AppSettings:TransactionId"] ?? "TXN-001";

            InitializeComponent();
            this.Controls.Add(_logBox);
            InitSignalR();
            InitTrayIcon();

            // ✅ 啟動連線
            _ = StartConnectionAsync();

            // ✅ 啟動時開啟監聽頁面
            OpenListeningPage();
        }

        private void InitSignalR()
        {
            var hubUrl = _config["AppSettings:HubUrl"] ?? "https://your-server/fidoHub";

            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect()
                .Build();

            _connection.On<string>("UserConnected", msg =>
                AppendMessage("連線通知", "Server", msg));

            //_connection.On<string>("ClientRegistered", info =>
            //    AppendMessage("註冊成功", "Server", info));

            _connection.On<JsonElement>("ClientRegistered", data =>
            {
                var info = data.Deserialize<ClientRegisteredDto>(new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                AppendMessage("註冊成功", "Server",
                    $"使用者：{info?.Username}，連線ID：{info?.ConnectionId}");
            });


            _connection.On<string, int>("MemberJoined", (user, count) =>
                AppendMessage("加入群組", user, $"成員數：{count}"));

            _connection.On<string>("ReceiveDirectMessage", msg =>
                AppendMessage("直接訊息", "Server", msg));

            _connection.On<string, string>("ReceiveGroupMessage", (from, msg) =>
                AppendMessage("群組訊息", from, msg));

            _connection.On<string>("ReceiveUserMessage", msg =>
            {
                AppendMessage("使用者訊息", "Server", msg);
            });
            _connection.On<string>("ReceiveSigningStatus", status =>
                AppendMessage("簽署狀態", "Server", status));


            // ✅ 對應 IFidoHubClient.Notify(object?[] msgs)
            _connection.On<object?[]>("Notify", (msgs) =>
            {
                var line = $"[{DateTime.Now:HH:mm:ss}] " +
                           string.Join(" | ", msgs?.Select(m => m?.ToString() ?? "(null)") ?? []);
                //_messages.Add(line);
                //InvokeAsync(StateHasChanged);
            });

            _connection.On<object?[]>("Notify", (msgs) =>
            {
                foreach (var raw in msgs ?? [])
                {
                    if (raw is null) continue;

                    try
                    {
                        // 每個 msg 都是 JSON 字串，反序列化為動態物件
                        var obj = JsonConvert.DeserializeObject<dynamic>(raw.ToString()!);
                        string evt = obj?.event_?.ToString() ?? "";
                        string node = obj?.currentNode?.ToString() ?? obj?.node?.ToString() ?? "";
                        //AppendMessage($"[{evt}] Node: {node}");
                    }
                    catch
                    {
                        //AppendMessage.Add($"[Raw] {raw}");
                    }
                }

                //InvokeAsync(StateHasChanged);
            });





            _connection.On<JsonElement[]>("Notify", msgs =>
            {
                foreach (var msg in msgs)
                {
                    // 根據實際類型解析
                    switch (msg.ValueKind)
                    {
                        case JsonValueKind.String:
                            AppendMessage("Notify", "Server", msg.GetString() ?? "");
                            break;
                        case JsonValueKind.Number:
                            AppendMessage("Notify", "Server", msg.GetInt32().ToString());
                            break;
                        //case JsonValueKind.Object:
                        //    // 反序列化為特定類型
                        //    var obj = msg.Deserialize<YourDto>();
                        //    AppendMessage("Notify", "Server", obj?.ToString() ?? "");
                        //    break;
                        case JsonValueKind.Object:
                            // 先觀察原始 JSON 結構
                            var raw = msg.GetRawText();
                            //msg.GetRawText() 會回傳像 {"status":"OK","code":200} 的字串，方便你確認伺服器實際傳送的欄位名稱，再據此定義正確的 DTO。

                            AppendMessage("Notify", "Server", raw);
                            break;
                        default:
                            AppendMessage("Notify", "Server", msg.ToString());
                            break;
                    }
                }
            });

            _connection.Reconnecting += _ =>
            {
                this.Invoke(() => label1.Text = "重新連線中...");
                return Task.CompletedTask;
            };
            _connection.Reconnected += _ =>
            {
                this.Invoke(() => label1.Text = "已連線");
                return Task.CompletedTask;
            };
            _connection.Closed += _ =>
            {
                this.Invoke(() => label1.Text = "連線已中斷");
                return Task.CompletedTask;
            };
        }
        private async Task StartConnectionAsync()
        {
            try
            {
                await _connection!.StartAsync();
                label1.Text = "已連線";

                // ✅ 連線後立即呼叫 RegisterClient
                await _connection.InvokeAsync("RegisterClient", _username);
                TokenData? tokenData = await _authService.LoadTokensAsync();
                if(tokenData != null) await _connection.InvokeAsync("JoinSigningGroup", tokenData.Companycode??"", _username);
            }
            catch (Exception ex)
            {
                AppendMessage("錯誤", "系統", ex.Message);
            }
        }
        // ✅ 改用 ListBox 顯示訊息並保留 label1 顯示最新狀態
        private void AppendMessage(string type, string source, string message)
        {
            this.Invoke(() =>
            {
                label1.Text = $"[{type}] {source}：{message}";
                _logBox.Items.Add($"[{DateTime.Now:HH:mm:ss}] [{type}] {source}：{message}");
                // 自動滾動到底部
                _logBox.TopIndex = _logBox.Items.Count - 1;
            });
        }

        private void InitTrayIcon()
        {
            var title = _config["AppSettings:Title"] ?? "Attendance App";

            _notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = title,
                Visible = true,
                ContextMenuStrip = new ContextMenuStrip()
            };

            // ✅ 加入監聽頁面控制選單
            var openItem  = new ToolStripMenuItem("📄 開啟監聽頁面", null, (s, e) => OpenListeningPage());
            var closeItem = new ToolStripMenuItem("❌ 關閉監聽頁面", null, (s, e) => CloseListeningPage());
            var sep       = new ToolStripSeparator();
            var showItem  = new ToolStripMenuItem("🖥 開啟介面",     null, (s, e) => ShowForm());
            var exitItem  = new ToolStripMenuItem("🚪 結束",         null, (s, e) => Application.Exit());

            _notifyIcon.ContextMenuStrip.Items.AddRange(new ToolStripItem[]
            {
                openItem,
                closeItem,
                sep,
                showItem,
                exitItem
            });

            _notifyIcon.DoubleClick += (s, e) => ShowForm();
        }

        private void ShowForm()
        {
            Show();
            WindowState = FormWindowState.Normal;
            BringToFront();
        }

        //private void OpenListeningPage()
        //{
        //    // 若已開啟則不重複
        //    if (_listeningProcess is not null && !_listeningProcess.HasExited)
        //        return;

        //    var baseUrl = _config["AppSettings:ListeningPageUrl"];
        //    var url = $"{baseUrl}?user={Uri.EscapeDataString(_username)}";

        //    Task.Delay(1000).ContinueWith(_ =>
        //    {
        //        _listeningProcess = Process.Start(new ProcessStartInfo
        //        {
        //            FileName = url,
        //            UseShellExecute = true,
        //            WindowStyle = ProcessWindowStyle.Minimized
        //        });
        //    });
        //}

        //private void OpenListeningPage()
        //{
        //    if (_listeningProcess is not null && !_listeningProcess.HasExited)
        //        return;

        //    var baseUrl = _config["AppSettings:ListeningPageUrl"];
        //    var url = $"{baseUrl}?user={Uri.EscapeDataString(_username)}";

        //    var chromePath = FindChromePath();

        //    //var chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";

        //    Task.Delay(1000).ContinueWith(_ =>
        //    {
        //        if (File.Exists(chromePath))
        //        {
        //            // ✅ Chrome 支援 --start-minimized
        //            _listeningProcess = Process.Start(new ProcessStartInfo
        //            {
        //                FileName = chromePath,
        //                Arguments = $"--start-minimized {url}",
        //                UseShellExecute = false
        //            });
        //        }
        //        else
        //        {
        //            // ⚠️ 找不到 Chrome，改用預設瀏覽器
        //            _listeningProcess = Process.Start(new ProcessStartInfo
        //            {
        //                FileName = url,
        //                UseShellExecute = true
        //            });
        //        }
        //    });
        //}
        private void OpenListeningPage()
        {
            if (_listeningProcess is not null && !_listeningProcess.HasExited)
                return;

            var baseUrl = _config["AppSettings:ListeningPageUrl"];
            var url = $"{baseUrl}?user={Uri.EscapeDataString(_username)}";

            Task.Delay(1000).ContinueWith(_ =>
            {
                var edgePath = FindEdgePath();
                var chromePath = FindChromePath();
                var browserPath = edgePath ?? chromePath;

                if (browserPath is not null)
                {
                    // ✅ Edge 或 Chrome 都支援 --start-minimized
                    _listeningProcess = Process.Start(new ProcessStartInfo
                    {
                        FileName = browserPath,
                        Arguments = $"--start-minimized {url}",
                        UseShellExecute = false
                    });
                }
                else
                {
                    // ⚠️ 找不到已知瀏覽器，用預設瀏覽器開啟
                    _listeningProcess = Process.Start(new ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                }
            });
        }
        private static string? FindChromePath()
        {
            string[] paths =
            [
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
                Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
                @"Google\Chrome\Application\chrome.exe")
            ];

            return paths.FirstOrDefault(File.Exists);
        }

        private static string? FindEdgePath()
        {
            string[] paths =
            [
                // ✅ 系統安裝路徑
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",

                // ✅ 使用者安裝路徑
                Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                    @"Microsoft\Edge\Application\msedge.exe")
            ];

            return paths.FirstOrDefault(File.Exists);
        }

        private static string? FindEdgePathFromRegistry()
        {
            using var key = Microsoft.Win32.Registry.LocalMachine
                .OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe");

            return key?.GetValue("")?.ToString();
        }


        private void CloseListeningPage()
        {
            if (_listeningProcess is not null && !_listeningProcess.HasExited)
            {
                _listeningProcess.Kill();
                _listeningProcess = null;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
            {
                Hide();
                _notifyIcon.ShowBalloonTip(1000, "Attendance App", "程式已在背景執行", ToolTipIcon.Info);
            }
        }

        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            if (_connection?.State == HubConnectionState.Connected)
            {
                await _connection.InvokeAsync("LeaveSigningGroup", _transactionId);
                await _connection.StopAsync();
            }
            _notifyIcon.Dispose();
            base.OnFormClosing(e);
        }

        protected override async void OnFormClosed(FormClosedEventArgs e)
        {
            if (_connection is not null)
                await _connection.DisposeAsync();
            base.OnFormClosed(e);
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e) { }


        //private void OpenListeningPage()
        //{
        //    var url = _config["AppSettings:ListeningPageUrl"] ?? "https://your-url/listening";

        //    Process.Start(new ProcessStartInfo
        //    {
        //        FileName = url,
        //        UseShellExecute = true  // ✅ 用預設瀏覽器開啟
        //    });
        //}
    }
}
