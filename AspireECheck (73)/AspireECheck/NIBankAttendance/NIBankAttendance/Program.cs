using Microsoft.Extensions.Configuration;
using Microsoft.Win32;
using NIBankAttendance.Services;

namespace NIBankAttendance
{
    internal static class Program
    {
        private const string AppName = "AttendanceApp";

        [STAThread]
        static async Task Main()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            SetStartup();
            ApplicationConfiguration.Initialize();

            var authService = new AuthService(configuration); // ✅ 傳入 IConfiguration

            // ── 有儲存的 Token → 免登入直接進主畫面 ──────────────
            if (authService.HasStoredTokens())
            {
                var tokenData= await authService.LoadTokensAsync();

               var res = await  authService.RefreshAsync();
                if (res != null && res.errorCode == "0")
                {
                    // 訪問令牌過期,刷新令牌未過期 new ones
                    //authService.Logout();
                    //MessageBox.Show("Token 已過期，請重新登入。");
                    Application.Run(new Form1(configuration, authService, tokenData.Username));
                    return;
                }
                else if (res != null && res.errorCode == "1")
                {
                    //訪問令牌秘密錯誤
                    using var loginForm1 = new LoginForm(configuration, authService);
                    if (loginForm1.ShowDialog() != DialogResult.OK) return;
                    Application.Run(new Form1(configuration, authService,
                    loginForm1.LoggedInUsername));
                }
                else if (res != null && res.errorCode == "2")
                {
                    //刷新令牌無效
                    using var loginForm1 = new LoginForm(configuration, authService);
                    if (loginForm1.ShowDialog() != DialogResult.OK) return;
                    Application.Run(new Form1(configuration, authService,
                    loginForm1.LoggedInUsername));
                }
                else if (res != null && res.errorCode == "3")
                {
                    //缺少訪問令牌
                    using var loginForm1 = new LoginForm(configuration, authService);
                    if (loginForm1.ShowDialog() != DialogResult.OK) return;
                    Application.Run(new Form1(configuration, authService,
                    loginForm1.LoggedInUsername));
                }
                else if (res != null && res.errorCode == "4")
                {
                    //訪問令牌未過期,刷新令牌未過期
                    Application.Run(new Form1(configuration, authService, tokenData.Username));
                }
                else {  
                    //其他錯誤
                    using var loginForm1 = new LoginForm(configuration, authService);
                    if (loginForm1.ShowDialog() != DialogResult.OK) return;
                    Application.Run(new Form1(configuration, authService,
                    loginForm1.LoggedInUsername));
                }
            }
            else
            {
                // ── 沒有 Token → 顯示登入頁 ──────────────────────────
                using var loginForm = new LoginForm(configuration, authService);
                if (loginForm.ShowDialog() != DialogResult.OK)
                    return;

                Application.Run(new Form1(configuration, authService,
                    loginForm.LoggedInUsername));
            }

            // ── 沒有 Token → 顯示登入頁 ──────────────────────────
            //using var loginForm = new LoginForm(configuration, authService);
            //if (loginForm.ShowDialog() != DialogResult.OK)
            //    return;

            //Application.Run(new Form1(configuration, authService,
            //    loginForm.LoggedInUsername));
        }

        private static void SetStartup()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", writable: true);
                if (key == null) return;
                key.SetValue(AppName, $"\"{Application.ExecutablePath}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"無法設定開機啟動：{ex.Message}");
            }
        }

        public static void RemoveStartup()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", writable: true);
                key?.DeleteValue(AppName, throwOnMissingValue: false);
            }
            catch { }
        }
    }
}