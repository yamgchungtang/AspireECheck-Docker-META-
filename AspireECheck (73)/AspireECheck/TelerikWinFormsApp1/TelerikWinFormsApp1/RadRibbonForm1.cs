using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NIECheckCommon.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;  // ✅ 添加這行（為了 Display 屬性）
using System.Drawing;  // ✅ 添加這行（為了 Color）
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Telerik.WinControls.UI;
using TelerikWinFormsApp1.Config;
using TelerikWinFormsApp1.Models;

namespace TelerikWinFormsApp1
{
    public partial class RadRibbonForm1 : Telerik.WinControls.UI.RadRibbonForm
    {
        private HubConnection? _hub;
        private readonly BindingList<MessageItem> _items = new();
        private readonly SignalROptions _signalROptions;
        private bool _isDisposed = false;
        private IConfiguration _configuration;

        public RadRibbonForm1(SignalROptions signalROptions)
        {
            InitializeComponent();
            _signalROptions = signalROptions ?? throw new ArgumentNullException(nameof(signalROptions));
            AllowAero = false;

            // 建立配置
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            Load += RadRibbonForm1_Load;
            FormClosing += RadRibbonForm1_FormClosing;
        }

        private async void RadRibbonForm1_Load(object? sender, EventArgs e)
        {
            ConfigureGrid();
            LoadSampleData();  // ✅ 添加示例數據
            await InitializeSignalRAsync();
        }

        private void ConfigureGrid()
        {
            radGridView1.AutoGenerateColumns = false;
            radGridView1.Columns.Clear();


          
            // ✅ 启用拖动分组（Telerik 2026.2.520 正确方式）
            radGridView1.EnableGrouping = true;
            radGridView1.MasterTemplate.EnableGrouping = true;



            //radGridView1.EnableGrouping = true;
            //radGridView1.MasterTemplate.EnableGrouping = true;

            // 禁用添加新行
            radGridView1.MasterTemplate.AllowAddNewRow = false;

            // 禁用删除行（可选）
            radGridView1.MasterTemplate.AllowDeleteRow = false;

            // 设置为只读（可选）
            radGridView1.ReadOnly = false;  // 如果只想禁用新行，保留 false




            radGridView1.Columns.Add(new GridViewTextBoxColumn
            {
                Name = "payeeBkCod",
                FieldName = nameof(UnsignedDataPayload7_3.payeeBkCod),
                HeaderText = "提示行代號",
                Width = 100
            });

            radGridView1.Columns.Add(new GridViewTextBoxColumn
            {
                Name = "payeeAcctInfo",
                FieldName = nameof(UnsignedDataPayload7_3.payeeAcctInfo),
                HeaderText = " 執票人帳號",
                Width = 120
            });

            radGridView1.Columns.Add(new GridViewTextBoxColumn
            {
                Name = "payeeNo",
                FieldName = nameof(UnsignedDataPayload7_3.payeeNo),
                HeaderText = "執票人身份識別代碼",
                Width = 50
            });

            radGridView1.Columns.Add(new GridViewTextBoxColumn
            {
                Name = "payeeIdNo",
                FieldName = nameof(UnsignedDataPayload7_3.payeeIdNo),
                HeaderText = "執票人身份資訊",
                Width = 200
            });

            radGridView1.Columns.Add(new GridViewDateTimeColumn
            {
                Name = "receivedAt",
                FieldName = "receivedAt",
                HeaderText = "接收時間",
                FormatString = "{0:yyyy-MM-dd HH:mm:ss}",
                Width = 160
            });

            radGridView1.Columns.Add(new GridViewTextBoxColumn
            {
                Name = "holderName",
                FieldName = "holderName",
                HeaderText = "帳號戶名",
                Width = 200
            });
            radGridView1.Columns.Add(new GridViewTextBoxColumn
            {
                Name = "rCode",
                FieldName = "rCode",
                HeaderText = "回應代碼",
                Width = 100
            });

            radGridView1.Columns.Add(new GridViewTextBoxColumn
            {
                Name = "rCodeDesc",
                FieldName = "rCodeDesc",
                HeaderText = "回應代碼說明",
                Width = 200

            });

            radGridView1.DataSource = _items;

            // ✅ 唯一需要的事件
            radGridView1.CellFormatting += RadGridView1_CellFormatting;
        }

        private void RadGridView1_CellFormatting(object? sender, CellFormattingEventArgs e)
        {
            if (e.CellElement is GridDataCellElement)
            {
                // 定義列名到顏色的映射
                var colorMap = new Dictionary<string, Color>
                {
                    ["payeeBkCod"] = Color.FromArgb(230, 245, 255),    // 淺藍
                    ["payeeAcctInfo"] = Color.FromArgb(230, 245, 255),// Color.FromArgb(240, 255, 240), // 淺綠
                    ["payeeNo"] = Color.FromArgb(230, 245, 255),//Color.FromArgb(255, 250, 205),       // 淺黃
                    ["payeeIdNo"] = Color.FromArgb(230, 245, 255),//Color.FromArgb(245, 235, 255),     // 淺紫
                    ["receivedAt"] = Color.FromArgb(230, 245, 255),//Color.FromArgb(255, 240, 245),    // 淺粉紅
                    ["holderName"] = Color.FromArgb(245, 235, 255),// Color.FromArgb(240, 248, 255),    // 愛麗絲藍
                    ["rCode"] = Color.FromArgb(245, 235, 255),//Color.FromArgb(245, 245, 245),         // 淺灰
                    ["rCodeDesc"] = Color.FromArgb(245, 235, 255),//Color.FromArgb(245, 245, 245)      // 淺灰
                };

                var columnName = e.CellElement.ColumnInfo?.Name;
                if (columnName != null && colorMap.TryGetValue(columnName, out var color))
                {
                    e.CellElement.BackColor = color;
                    e.CellElement.ForeColor = Color.Black;
                }
            }
        }

        private async Task InitializeSignalRAsync()
        {
            try
            {
                // 驗證設定
                if (string.IsNullOrWhiteSpace(_signalROptions.HubUrl))
                {
                    throw new InvalidOperationException("SignalR Hub URL 未設定");
                }

                // 建立重新連線延遲陣列
                var reconnectDelays = _signalROptions.ReconnectDelaySeconds
                    .Select(s => TimeSpan.FromSeconds(s))
                    .ToArray();

                _hub = new HubConnectionBuilder()
                    .WithUrl(_signalROptions.HubUrl)
                    .WithAutomaticReconnect(reconnectDelays)
                    .Build();

                // 連線狀態事件
                _hub.Closed += HubConnectionClosed;
                _hub.Reconnecting += HubConnectionReconnecting;
                _hub.Reconnected += HubConnectionReconnected;

                // 接收訊息句柄
                _hub.On<string, string>("ReceiveDirectMessageWithReply", async (correlationId, message) =>
                {
                    SignedDataResponseMsg7_3 resp;
                    try
                    {
                        // 嘗試反序列化訊息
                        if (!TryDeserializePayload(message, out var payload))
                        {
                            resp = new SignedDataResponseMsg7_3
                            {
                                rCode = "0131",
                                rCodeDesc = "訊息格式無效",
                                holderName = string.Empty
                            };
                        }
                        else
                        {
                            var existingItems = _items.Where(x => x.payeeBkCod == payload.payeeBkCod &&
                            x.payeeAcctInfo == payload.payeeAcctInfo &&
                            x.payeeNo == payload.payeeNo &&
                            x.payeeIdNo == payload.payeeIdNo).ToList();
                            // 如果已存在相同的項目，則更新其回應代碼和說明
                            if (existingItems.Count > 0)
                            {
                                BeginInvoke(new Action(() =>
                                {
                                    _items.Add(new MessageItem
                                    {
                                        payeeBkCod = payload!.payeeBkCod,
                                        payeeAcctInfo = payload.payeeAcctInfo,
                                        payeeNo = payload.payeeNo,
                                        payeeIdNo = payload.payeeIdNo,
                                        receivedAt = DateTimeOffset.Now,
                                        rCode = existingItems[0].rCode,
                                        rCodeDesc = existingItems[0].rCodeDesc,
                                        holderName = existingItems[0].holderName
                                    });

                                    radStatusStrip1.Text = $"✓ ({payload.payeeNo}){payload.payeeIdNo}: {payload.payeeBkCod}-{payload.payeeAcctInfo.TrimStart('0')}";
                                }));
                            }

                            else
                            {
                                // call cif service to get holderName
                                // 在 UI 線程上更新表單
                                BeginInvoke(new Action(() =>
                                {
                                    _items.Add(new MessageItem
                                    {
                                        payeeBkCod = payload!.payeeBkCod,
                                        payeeAcctInfo = payload.payeeAcctInfo,
                                        payeeNo = payload.payeeNo,
                                        payeeIdNo = payload.payeeIdNo,
                                        receivedAt = DateTimeOffset.Now
                                    });

                                    radStatusStrip1.Text = $"✓ ({payload.payeeNo}){payload.payeeIdNo}: {payload.payeeBkCod}-{payload.payeeAcctInfo.TrimStart('0')}";
                                }));
                            }

                            resp = new SignedDataResponseMsg7_3
                            {
                                rCode = "0000",
                                rCodeDesc = "Success",
                                holderName = "王小明"
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        resp = new SignedDataResponseMsg7_3
                        {
                            rCode = "0131",
                            rCodeDesc = $"Client error: {ex.Message}",
                            holderName = string.Empty
                        };
                    }

                    // 回覆訊息
                    if (_hub?.State == HubConnectionState.Connected)
                    {
                        try
                        {
                            await _hub.InvokeAsync("ReplyDirectMessage", correlationId, JsonSerializer.Serialize(resp));
                        }
                        catch (Exception replyEx)
                        {
                            UpdateConnectionStatus($"❌ 回覆訊息失敗: {replyEx.Message}");
                        }
                    }
                });

                await _hub.StartAsync();
                UpdateConnectionStatus("✓ 已連線");
            }
            catch (Exception ex)
            {
                UpdateConnectionStatus($"❌ 連線失敗: {ex.Message}");
                MessageBox.Show(
                    $"無法連接到伺服器：\n{ex.Message}",
                    "連線錯誤",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 嘗試反序列化 payload
        /// </summary>
        private bool TryDeserializePayload(string message, out UnsignedDataPayload7_3? payload)
        {
            payload = null;
            try
            {
                payload = JsonSerializer.Deserialize<UnsignedDataPayload7_3>(message);
                return payload != null;
            }
            catch
            {
                return false;
            }
        }

        private Task HubConnectionClosed(Exception? ex)
        {
            BeginInvoke(new Action(() =>
            {
                UpdateConnectionStatus($"❌ 連線已斷開: {ex?.Message ?? "不明原因"}");
            }));
            return Task.CompletedTask;
        }

        private Task HubConnectionReconnecting(Exception? ex)
        {
            BeginInvoke(new Action(() =>
            {
                UpdateConnectionStatus("⏳ 正在重新連線...");
            }));
            return Task.CompletedTask;
        }

        private Task HubConnectionReconnected(string? connectionId)
        {
            BeginInvoke(new Action(() =>
            {
                UpdateConnectionStatus("✓ 已重新連線");
            }));
            return Task.CompletedTask;
        }

        private void UpdateConnectionStatus(string status)
        {
            if (!_isDisposed && radStatusStrip1 != null)
            {
                radStatusStrip1.Text = status;
            }
        }

        /// <summary>
        /// 手動重新連線
        /// </summary>
        public async Task ReconnectAsync()
        {
            if (_hub?.State == HubConnectionState.Connected)
                return;

            try
            {
                UpdateConnectionStatus("⏳ 正在重新連線...");

                if (_hub?.State == HubConnectionState.Disconnected)
                {
                    if (_hub != null)
                    {
                        await _hub.StartAsync();
                        UpdateConnectionStatus("✓ 已連線");
                    }
                }
                else
                {
                    await InitializeSignalRAsync();
                }
            }
            catch (Exception ex)
            {
                UpdateConnectionStatus($"❌ 重新連線失敗: {ex.Message}");
            }
        }

        private async void RadRibbonForm1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _isDisposed = true;

            if (_hub is not null)
            {
                try
                {
                    _hub.Closed -= HubConnectionClosed;
                    _hub.Reconnecting -= HubConnectionReconnecting;
                    _hub.Reconnected -= HubConnectionReconnected;

                    if (_hub.State != HubConnectionState.Disconnected)
                    {
                        await _hub.StopAsync();
                    }

                    await _hub.DisposeAsync();
                }
                catch { /* 忽略關閉時的錯誤 */ }
            }
        }

        // ✅ 新增此方法來加載示例初始值
        private void LoadSampleData()
        {
            // 添加 6 筆示例數據
            _items.Add(new MessageItem
            {
                payeeBkCod = "0040071",
                payeeAcctInfo = "0123456789",
                payeeNo = "04",
                payeeIdNo = "6788",
                receivedAt = DateTimeOffset.Now.AddHours(-2),
                holderName = "王小明",
                rCode = "0000",
                rCodeDesc = "成功"
            });

            _items.Add(new MessageItem
            {
                payeeBkCod = "0040072",
                payeeAcctInfo = "0987654321",
                payeeNo = "04",
                payeeIdNo = "7890",
                receivedAt = DateTimeOffset.Now.AddHours(-1).AddMinutes(-30),
                holderName = "李小花",
                rCode = "0000",
                rCodeDesc = "成功"
            });

            _items.Add(new MessageItem
            {
                payeeBkCod = "0040073",
                payeeAcctInfo = "0111111111",
                payeeNo = "03",
                payeeIdNo = "陳大文",
                receivedAt = DateTimeOffset.Now.AddHours(-1),
                holderName = "陳大衛",
                rCode = "0000",
                rCodeDesc = "成功"
            });

            _items.Add(new MessageItem
            {
                payeeBkCod = "0040074",
                payeeAcctInfo = "0222222222",
                payeeNo = "02",
                payeeIdNo = "0918623192",
                receivedAt = DateTimeOffset.Now.AddMinutes(-45),
                holderName = "黃美麗",
                rCode = "0131",
                rCodeDesc = "訊息格式無效"
            });

            _items.Add(new MessageItem
            {
                payeeBkCod = "0040075",
                payeeAcctInfo = "0333333333",
                payeeNo = "01",
                payeeIdNo = "22006160",
                receivedAt = DateTimeOffset.Now.AddMinutes(-30),
                holderName = "劉建文",
                rCode = "0000",
                rCodeDesc = "成功"
            });

            _items.Add(new MessageItem
            {
                payeeBkCod = "0040076",
                payeeAcctInfo = "0444444444",
                payeeNo = "03",
                payeeIdNo = "楊曉東",
                receivedAt = DateTimeOffset.Now.AddMinutes(-15),
                holderName = "楊曉東",
                rCode = "0000",
                rCodeDesc = "成功"
            });
        }

        private void radRibbonBar1_Click(object sender, EventArgs e)
        {

        }

        private void exitButton_Click(object sender, EventArgs e)
        {
            //Application.Exit();  // 退出整个应用程序
            //this.Close();

            DialogResult result = MessageBox.Show(
                  "確定要關閉程式嗎？",
                  "確認退出",
                  MessageBoxButtons.YesNo,
                  MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                 "確定要關閉程式嗎？",
                 "確認退出",
                 MessageBoxButtons.YesNo,
                 MessageBoxIcon.Question
           );

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }
    }
}

namespace TelerikWinFormsApp1.Models
{
    public class MessageItem : UnsignedDataPayload7_3
    {
        public DateTimeOffset receivedAt { get; set; }
        [Display(Name = "帳號戶名")]
        public string holderName { get; set; } = string.Empty;

        /// <summary>
        /// 回應代碼
        /// </summary>
        [Display(Name = "回應代碼")]
        public string rCode { get; set; } = string.Empty;
        /// <summary>
        /// 回應代碼說明
        /// </summary>
        [Display(Name = "回應代碼說明")] 
        public string rCodeDesc { get; set; } = string.Empty;

      
    }
}

