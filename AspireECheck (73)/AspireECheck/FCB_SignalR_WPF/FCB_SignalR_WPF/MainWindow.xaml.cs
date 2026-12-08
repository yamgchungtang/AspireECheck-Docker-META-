using MahApps.Metro.Controls;
using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using FCB_SignalR_WPF.Models;
using System.ComponentModel;
using System.Windows.Interop;
using System.Net.Http;
using System.Text.Json;
using File = System.IO.File;
using System.Reflection;
using Path = System.IO.Path;
using FCB_SignalR_WPF.Dialogs;
using System.Windows.Forms;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using System.Drawing;
using FCB_SignalR_WPF.OutputModels;
using System.Net;
using NLog;

namespace FCB_SignalR_WPF
{
    public partial class MainWindow : MetroWindow
    {
        //訊息資料
        HubConnection? connection;
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();
        List<BroadCast_Model> list = new();
        //設定參數
        class Data_Model
        {
            public List<string> CSources { get; set; } = new List<string>();
            public string Branch { get; set; } = "";
            public string ApiUrl { get; set; } = "";
        }
        Data_Model data = new();
        NotifyIcon? notifyIcon;
        public MainWindow()
        {
            InitializeComponent();
            Application curApp = Application.Current;
            Window mainWindow = curApp.MainWindow;
            mainWindow.Left = (SystemParameters.WorkArea.Width - mainWindow.Width) / 2;
            mainWindow.Top = (SystemParameters.WorkArea.Height - mainWindow.Height) / 2;
            LoadData();
            InitialHub();
            ChangeSourceStr();
            LoadMessage();
            InitialTray();
            StateChanged += (o, e) =>
            {
                if (WindowState == WindowState.Minimized)
                {
                    Hide();
                }
            };
        }
        private async void ConnectionStart(string BranchId)
        {
            if (connection == null)
            {
                MessageBox.Show("連線失敗請重新開啟");
                return;
            }
            connection.On<string, string, string, string, string>("send", (cSource, cToBranch, cTitle, cContent, cTimeStr) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (data.CSources.Contains(cSource) == false) return;
                        //
                        WindowInteropHelper helperA = new(this)
                        {
                            Owner = IntPtr.Zero
                        };
                        //訊息確認
                        MessageBoxResult result = MessageBox.Show(cContent, cTitle, MessageBoxButton.OK, MessageBoxImage.Question);
                        if (result == MessageBoxResult.OK)
                        {
                            //是否要加入已讀
                        }
                        //
                        DateTime cTime = DateTime.Parse(cTimeStr);
                        BroadCast_Model item = new()
                        {
                            cSource = cSource,
                            cToBranch = cToBranch,
                            cTitle = cTitle,
                            cContent = cContent,
                            cTime = cTime
                        };
                        list.Add(item);
                        ShowMessage();
                    });
                });
            try
            {
                await connection.StartAsync();
                await connection.InvokeAsync("addgroup", BranchId, Environment.MachineName);//進入Group
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                MessageBox.Show(ex.Message);
            }
        }
        private void InitialHub()
        {
            try
            {
                connection = new HubConnectionBuilder()
                    .WithUrl($"{data.ApiUrl}/broadcast", (opts) =>
                    {
                        opts.HttpMessageHandlerFactory = (message) =>
                        {
                            if (message is HttpClientHandler clientHandler)
                                clientHandler.ServerCertificateCustomValidationCallback +=
                                    (sender, certificate, chain, sslPolicyErrors) => { return true; };
                            return message;
                        };
                    }).Build();
                connection.Closed += async (error) =>
                {
                    await Task.Delay(new Random().Next(0, 5) * 1000);
                    await connection.StartAsync();
                };
                ConnectionStart(data.Branch);
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                MessageBox.Show(ex.Message);
            }
        }
        private string GetBranch(string MachineName)
        {
            string Branch;
            //if (MachineName.Length < 10)
            if (MachineName.Length < 11)
                    Branch = "123";
            else if (MachineName.Substring(/*3*/4, 2).ToUpper() == "PC" || MachineName.Substring(/*3*/4, 2).ToUpper() == "FX")
                Branch = MachineName.Substring(0, 3);
            else if (MachineName.Substring(0, 2).ToUpper() == "WS" || MachineName.Substring(0, 2).ToUpper() == "FS")
                Branch = MachineName.Substring(/*2*/3, 3);
            else
                Branch = "123";
            return Branch;
        }
        private void ChangeSourceStr()
        {
            string SourceStr = "目前接收來源別：|";
            foreach (var cSource in data.CSources)
            {
                switch (cSource)
                {
                    case "001":
                        SourceStr += $"001-外匯影像|";
                        break;
                    case "002":
                        SourceStr += $"002-第ｅ個網|";
                        break;
                    case "003":
                        SourceStr += $"003-第ｅ金網|";
                        break;
                    case "004":
                        SourceStr += $"004-第ｅ行動|";
                        break;
                    case "005":
                        SourceStr += $"005-eATM|";
                        break;
                    case "006":
                        SourceStr += $"006-信用狀|";
                        break;
                    default:
                        break;
                }
            }
            tbk_inputsource.Text = SourceStr;
        }
        public class InputData
        {
            public List<string> CSources { get; set; } = new List<string>();
            public string Branch { get; set; } = "";
        }
        private async void LoadMessage()
        {
            var result = new MsgResult_Model();
            try
            {
                InputData inputData = new()
                {
                    CSources = data.CSources,
                    Branch = data.Branch
                };
                var handler = new HttpClientHandler();
                handler.ClientCertificateOptions = ClientCertificateOption.Manual;
                handler.ServerCertificateCustomValidationCallback =
                    (httpRequestMessage, cert, cetChain, policyErrors) => { return true; };
                using var httpClient = new HttpClient(handler);
                HttpContent content = new StringContent(JsonSerializer.Serialize(inputData), Encoding.UTF8, "application/json");
                using var response = await httpClient.PostAsync($"{data.ApiUrl}/BroadCast/LoadMessage/", content);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();
                    result = JsonSerializer.Deserialize<MsgResult_Model>(apiResponse) ?? new();
                    if (result.errorCode == "0")
                    {
                        list = result.list;
                        ShowMessage();
                    }
                    else
                        MessageBox.Show($"{result.errorCode},{result.message}");
                }
                else
                {
                    MessageBox.Show(response.StatusCode + "," + response.RequestMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                MessageBox.Show(ex.Message, "錯誤訊息");
            }
        }
        private void ShowMessage()
        {
            list = list.OrderByDescending(x => x.cTime).ToList();
            dataGrid.Items.Clear();
            foreach (var msg in list)
            {
                dataGrid.Items.Add(msg);
            }
        }
        string? path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        private void SaveData()
        {
            if (data.ApiUrl.Substring(data.ApiUrl.Length - 1, 1) == "/") data.ApiUrl.Substring(0, data.ApiUrl.Length - 2);
            string json = JsonSerializer.Serialize(data);
            File.WriteAllText($"{path}\\save.json", json);
        }
        private void LoadData()
        {
            try
            {
                string json = File.ReadAllText($"{path}\\save.json") + "";
                data = JsonSerializer.Deserialize<Data_Model>(json) ?? new();
                data.Branch = GetBranch(Environment.MachineName);
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());
                data = new()
                {
                    Branch = GetBranch(Environment.MachineName),
                    ApiUrl = "https://localhost:7161"
                };
                data.CSources.Add("001");
                data.CSources.Add("002");
                SaveData();
            }
        }
        private void Reload_btn_Click(object sender, RoutedEventArgs e)
        {
            LoadMessage();
        }
        private void Setting_btn_Click(object sender, RoutedEventArgs e)
        {
            SettingDialog settingDialog = new();
            Application curApp = Application.Current;
            Window mainWindow = curApp.MainWindow;
            settingDialog.Left = mainWindow.Left + (mainWindow.ActualWidth - settingDialog.Width) / 2;
            settingDialog.Top = mainWindow.Top + (mainWindow.ActualHeight - settingDialog.Height) / 2;
            foreach (var cSource in data.CSources)
            {
                switch (cSource)
                {
                    case "001":
                        settingDialog.chk_001.IsChecked = true;
                        break;
                    case "002":
                        settingDialog.chk_002.IsChecked = true;
                        break;
                    case "003":
                        settingDialog.chk_003.IsChecked = true;
                        break;
                    case "004":
                        settingDialog.chk_004.IsChecked = true;
                        break;
                    case "005":
                        settingDialog.chk_005.IsChecked = true;
                        break;
                    case "006":
                        settingDialog.chk_006.IsChecked = true;
                        break;
                }
            }
            settingDialog.txt_url.Text = $"WebServer：{data.ApiUrl}";
            settingDialog.txt_branch.Text = $"分行代號：{data.Branch}";
            if (settingDialog.ShowDialog() == true)
            {
                data.CSources = settingDialog.CScoures;
                SaveData();
                ChangeSourceStr();
                LoadMessage();
            }
        }
        private void dataGrid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var index = dataGrid.SelectedIndex;
            for (int i = 0; i < list.Count; i++)
            {
                if (index == i)
                {
                    MessageBox.Show(list[i].cContent, list[i].cTitle, MessageBoxButton.OK, MessageBoxImage.Question);
                    break;
                }
            }
        }
        private void InitialTray()
        {
            // Configure and show a notification icon in the system tray
            notifyIcon = new NotifyIcon();
            notifyIcon.BalloonTipText = "外匯案件訊息通知";
            notifyIcon.Text = "外匯案件訊息通知";
            Icon icon1 = new Icon(SystemIcons.Information, 40, 40);
            //this.notifyIcon.Icon = new Icon("NotifyIcon.ico");
            notifyIcon.Icon = icon1;
            notifyIcon.ShowBalloonTip(1000);
            notifyIcon.DoubleClick += new EventHandler(notifyIcon_Click);
            //TODO:初始化 notifyIcon菜單
            ContextMenuStrip notifyIconMenu = new();
            ToolStripMenuItem notifyIconMenuItem = new();
            notifyIconMenuItem.Text = "結束(E&xit)";
            notifyIconMenuItem.Click += new EventHandler(notifyIconMenuItem_Click);
            notifyIconMenu.Items.Add(notifyIconMenuItem);
            notifyIcon.ContextMenuStrip = notifyIconMenu;
            //
            notifyIcon.Visible = true;
        }
        private void notifyIconMenuItem_Click(object? sender, EventArgs e)
        {
            //this.Close();
            Application.Current.Shutdown();
        }
        private void notifyIcon_Click(object? sender, EventArgs e)
        {
            Show();
            WindowState = WindowState.Normal;
        }
        protected override void OnClosing(CancelEventArgs e)
        {
            ShowInTaskbar = false;
            WindowState = WindowState.Minimized;
            e.Cancel = true;
        }
        //EndLine====================================================
    }
}
