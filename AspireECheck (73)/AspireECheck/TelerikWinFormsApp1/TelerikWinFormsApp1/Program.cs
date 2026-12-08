using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Windows.Forms;
using Telerik.WinControls.UI;
using TelerikWinFormsApp1.Config;

namespace TelerikWinFormsApp1
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            try
            {
                // 建立設定
                var config = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                    .Build();

                // 設定依賴注入容器
                var services = new ServiceCollection();
                services.Configure<SignalROptions>(config.GetSection("SignalR"));
                var serviceProvider = services.BuildServiceProvider();

                // 初始化 WinForms
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // 取得設定並傳給主表單
                var signalROptions = serviceProvider
                    .GetRequiredService<IOptions<SignalROptions>>()
                    .Value;

                Application.Run(new RadRibbonForm1(signalROptions));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"應用程式啟動失敗：\n{ex.Message}\n\n{ex.StackTrace}",
                    "啟動錯誤",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                Environment.Exit(1);
            }
        }
    }
}

namespace TelerikWinFormsApp1.Config
{
    /// <summary>
    /// SignalR 連線設定選項
    /// </summary>
    public class SignalROptions
    {
        /// <summary>
        /// Hub 連線 URL
        /// </summary>
        public string HubUrl { get; set; } = string.Empty;

        /// <summary>
        /// 最大重新連線嘗試次數
        /// </summary>
        public int MaxReconnectAttempts { get; set; } = 5;

        /// <summary>
        /// 重新連線延遲時間（秒），用於指數退避策略
        /// </summary>
        public int[] ReconnectDelaySeconds { get; set; } = [0, 2, 5, 10];
    }
}