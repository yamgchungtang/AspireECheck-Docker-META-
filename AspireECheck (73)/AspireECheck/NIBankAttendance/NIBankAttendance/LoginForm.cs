using Microsoft.Extensions.Configuration;
using NIBankAttendance.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace NIBankAttendance
{
    public partial class LoginForm : Form
    {
        private readonly IConfiguration _config;
        private readonly AuthService _authService;
        public string LoggedInUsername { get; private set; } = string.Empty;

        public LoginForm(IConfiguration configuration, AuthService authService)
        {
            _config = configuration;
            _authService = authService;
            InitializeComponent();
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            var username = txtUsername.Text.Trim();
            var password = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("請輸入帳號和密碼！", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnLogin.Enabled = false;
            btnLogin.Text = "登入中...";

            var success = await _authService.LoginAsync(username, password);

            if (success)
            {
                LoggedInUsername = username;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show("帳號或密碼錯誤！", "登入失敗",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Clear();
                txtPassword.Focus();
                btnLogin.Enabled = true;
                btnLogin.Text = "登入";
            }
        }

        private void btnCancel_Click(object sender, EventArgs e) => Application.Exit();
    }
}