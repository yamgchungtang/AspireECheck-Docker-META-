using MahApps.Metro.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace FCB_SignalR_WPF.Dialogs
{
    /// <summary>
    /// SettingDialog.xaml 的互動邏輯
    /// </summary>
    public partial class SettingDialog : MetroWindow
    {
        public SettingDialog()
        {
            InitializeComponent();
        }
        private void btnConfirm_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
        }
        public List<string> CScoures
        {
            get 
            {
                List<string> cSources = new List<string>();
                if (chk_001.IsChecked == true) cSources.Add("001");
                if (chk_002.IsChecked == true) cSources.Add("002");
                if (chk_003.IsChecked == true) cSources.Add("003");
                if (chk_004.IsChecked == true) cSources.Add("004");
                if (chk_005.IsChecked == true) cSources.Add("005");
                if (chk_006.IsChecked == true) cSources.Add("006");
                return cSources;
            }
        }
    }
}
