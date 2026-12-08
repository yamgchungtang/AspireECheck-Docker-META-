namespace NIBankAttendance
{
    partial class LoginForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            txtUsername = new TextBox();
            txtPassword = new TextBox();
            btnLogin = new Button();
            btnCancel = new Button();
            lblUsername = new Label();
            lblPassword = new Label();
            SuspendLayout();
            // 
            // txtUsername
            // 
            txtUsername.Location = new Point(110, 39);
            txtUsername.Name = "txtUsername";
            txtUsername.PlaceholderText = "請輸入帳號";
            txtUsername.Size = new Size(370, 41);
            txtUsername.TabIndex = 1;
            // 
            // txtPassword
            // 
            txtPassword.Location = new Point(110, 86);
            txtPassword.Name = "txtPassword";
            txtPassword.PasswordChar = 'REDACTED_CONFIGURE_LOCALLY';
            txtPassword.PlaceholderText = "請輸入密碼";
            txtPassword.Size = new Size(370, 41);
            txtPassword.TabIndex = 3;
            txtPassword.UseSystemPasswordChar = true;
            // 
            // btnLogin
            // 
            btnLogin.BackColor = Color.SteelBlue;
            btnLogin.ForeColor = Color.White;
            btnLogin.Location = new Point(110, 140);
            btnLogin.Name = "btnLogin";
            btnLogin.Size = new Size(90, 47);
            btnLogin.TabIndex = 4;
            btnLogin.Text = "登入";
            btnLogin.UseVisualStyleBackColor = false;
            btnLogin.Click += btnLogin_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(220, 140);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(90, 47);
            btnCancel.TabIndex = 5;
            btnCancel.Text = "取消";
            btnCancel.Click += btnCancel_Click;
            // 
            // lblUsername
            // 
            lblUsername.Location = new Point(12, 42);
            lblUsername.Name = "lblUsername";
            lblUsername.Size = new Size(92, 25);
            lblUsername.TabIndex = 0;
            lblUsername.Text = "帳號";
            // 
            // lblPassword
            // 
            lblPassword.Location = new Point(12, 92);
            lblPassword.Name = "lblPassword";
            lblPassword.Size = new Size(88, 25);
            lblPassword.TabIndex = 2;
            lblPassword.Text = "密碼";
            // 
            // LoginForm
            // 
            AcceptButton = btnLogin;
            CancelButton = btnCancel;
            ClientSize = new Size(752, 328);
            Controls.Add(lblUsername);
            Controls.Add(txtUsername);
            Controls.Add(lblPassword);
            Controls.Add(txtPassword);
            Controls.Add(btnLogin);
            Controls.Add(btnCancel);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "LoginForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "登入";
            ResumeLayout(false);
            PerformLayout();
        }

        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private Button btnLogin = null!;
        private Button btnCancel = null!;
        private Label lblUsername = null!;
        private Label lblPassword = null!;
    }
}