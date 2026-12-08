using Microsoft.Extensions.Configuration;
using Microsoft.Win32;
using WinFormsApp1.Services;

namespace WinFormsApp1
{
    internal static class Program
    {
        private const string AppName = "AttendanceApp";

        [STAThread]
        static void Main()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            SetStartup();
            ApplicationConfiguration.Initialize();

            var authService = new AuthService(
                configuration["AppSettings:ApiBase"] ?? "");

            // ── 有儲存的 Token → 免登入直接進主畫面 ──────────────
            if (authService.HasStoredTokens())
            {
                Application.Run(new Form1(configuration, authService,
                    configuration["AppSettings:Username"] ?? "User"));
                return;
            }

            // ── 沒有 Token → 顯示登入頁 ──────────────────────────
            using var loginForm = new LoginForm(configuration, authService); // ✅ 補上 configuration
            if (loginForm.ShowDialog() != DialogResult.OK)
                return;

            Application.Run(new Form1(configuration, authService,
                loginForm.LoggedInUsername));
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