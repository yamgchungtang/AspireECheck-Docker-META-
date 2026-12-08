using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using WinFormsApp1.Services;

namespace WinFormsApp1
{
    public partial class Form1 : Form
    {
        private HubConnection? _connection;
        private NotifyIcon _notifyIcon = null!;
        private readonly IConfiguration _config;
        private readonly AuthService _authService;
        private string _username = string.Empty;
        private string _transactionId = string.Empty;

        public Form1(IConfiguration configuration, AuthService authService, string username)
        {
            _config        = configuration;
            _authService   = authService;
            _username      = username;
            _transactionId = configuration["AppSettings:TransactionId"] ?? "TXN-001";

            InitializeComponent();
            InitSignalR();
            InitTrayIcon();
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

            _connection.On<string>("ClientRegistered", info =>
                AppendMessage("註冊成功", "Server", info));

            _connection.On<string, int>("MemberJoined", (user, count) =>
                AppendMessage("加入群組", user, $"成員數：{count}"));

            _connection.On<string>("ReceiveDirectMessage", msg =>
                AppendMessage("直接訊息", "Server", msg));

            _connection.On<string, string>("ReceiveGroupMessage", (from, msg) =>
                AppendMessage("群組訊息", from, msg));

            _connection.On<string>("ReceiveUserMessage", msg =>
                AppendMessage("使用者訊息", "Server", msg));

            _connection.On<string>("ReceiveSigningStatus", status =>
                AppendMessage("簽署狀態", "Server", status));

            _connection.Reconnecting += _ =>
            {
                // ✅ 使用 Designer 中存在的 label1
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

        // ✅ 改用 MessageBox 顯示訊息（Designer 沒有 ListView）
        // 若需要 ListView，請在 Designer 拖入控制項後再使用
        private void AppendMessage(string type, string source, string message)
        {
            this.Invoke(() =>
            {
                label1.Text = $"[{type}] {source}：{message}";
            });
        }

        private void InitTrayIcon()
        {
            var title = _config["AppSettings:Title"] ?? "Attendance App";
            _notifyIcon = new NotifyIcon
            {
                Icon             = SystemIcons.Application,
                Text             = title,
                Visible          = true,
                ContextMenuStrip = new ContextMenuStrip()
            };
            _notifyIcon.ContextMenuStrip.Items.Add("開啟介面", null, (s, e) => ShowForm());
            _notifyIcon.ContextMenuStrip.Items.Add("結束",     null, (s, e) => Application.Exit());
            _notifyIcon.DoubleClick += (s, e) => ShowForm();
        }

        private void ShowForm()
        {
            Show();
            WindowState = FormWindowState.Normal;
            BringToFront();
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
    }
}
