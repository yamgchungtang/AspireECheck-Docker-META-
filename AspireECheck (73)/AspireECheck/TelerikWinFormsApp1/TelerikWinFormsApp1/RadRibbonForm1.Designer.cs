namespace TelerikWinFormsApp1
{
    partial class RadRibbonForm1
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            Telerik.WinControls.UI.TableViewDefinition tableViewDefinition1 = new Telerik.WinControls.UI.TableViewDefinition();
            radStatusStrip1 = new Telerik.WinControls.UI.RadStatusStrip();
            panel1 = new System.Windows.Forms.Panel();
            button2 = new System.Windows.Forms.Button();
            radLabel1 = new Telerik.WinControls.UI.RadLabel();
            radGridView1 = new Telerik.WinControls.UI.RadGridView();
            radRibbonBar1 = new Telerik.WinControls.UI.RadRibbonBar();
            ((System.ComponentModel.ISupportInitialize)radStatusStrip1).BeginInit();
            panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)radLabel1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)radGridView1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)radGridView1.MasterTemplate).BeginInit();
            ((System.ComponentModel.ISupportInitialize)radRibbonBar1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)this).BeginInit();
            SuspendLayout();
            // 
            // radStatusStrip1
            // 
            radStatusStrip1.Location = new System.Drawing.Point(0, 1051);
            radStatusStrip1.Margin = new System.Windows.Forms.Padding(int.MaxValue);
            radStatusStrip1.Name = "radStatusStrip1";
            radStatusStrip1.Size = new System.Drawing.Size(1646, 52);
            radStatusStrip1.SizingGrip = false;
            radStatusStrip1.TabIndex = 1;
            // 
            // panel1
            // 
            panel1.BackColor = System.Drawing.Color.Yellow;
            panel1.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            panel1.Controls.Add(button2);
            panel1.Controls.Add(radLabel1);
            panel1.Controls.Add(radGridView1);
            panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            panel1.Location = new System.Drawing.Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new System.Drawing.Size(1646, 1051);
            panel1.TabIndex = 2;
            // 
            // button2
            // 
            button2.BackColor = System.Drawing.Color.OldLace;
            button2.ForeColor = System.Drawing.Color.Red;
            button2.Location = new System.Drawing.Point(1300, 56);
            button2.Name = "button2";
            button2.Size = new System.Drawing.Size(150, 46);
            button2.TabIndex = 4;
            button2.Text = "退出";
            button2.UseVisualStyleBackColor = false;
            button2.Click += button2_Click;
            // 
            // radLabel1
            // 
            radLabel1.Font = new System.Drawing.Font("標楷體", 48F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
            radLabel1.Location = new System.Drawing.Point(384, 40);
            radLabel1.Margin = new System.Windows.Forms.Padding(48, 48, 48, 48);
            radLabel1.Name = "radLabel1";
            radLabel1.Size = new System.Drawing.Size(838, 173);
            radLabel1.TabIndex = 1;
            radLabel1.Text = "帳號戶名查詢";
            // 
            // radGridView1
            // 
            radGridView1.BackColor = System.Drawing.Color.FromArgb(191, 219, 255);
            radGridView1.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            radGridView1.ForeColor = System.Drawing.Color.FromArgb(21, 66, 139);
            radGridView1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
            radGridView1.Location = new System.Drawing.Point(0, 200);
            radGridView1.Margin = new System.Windows.Forms.Padding(int.MaxValue);
            // 
            // 
            // 
            radGridView1.MasterTemplate.EnableFiltering = true;
            radGridView1.MasterTemplate.ViewDefinition = tableViewDefinition1;
            radGridView1.Name = "radGridView1";
            radGridView1.RightToLeft = System.Windows.Forms.RightToLeft.No;
            radGridView1.Size = new System.Drawing.Size(65535, 65535);
            radGridView1.TabIndex = 0;
            // 
            // radRibbonBar1
            // 
            radRibbonBar1.Dock = System.Windows.Forms.DockStyle.None;
            radRibbonBar1.Location = new System.Drawing.Point(0, 0);
            radRibbonBar1.Margin = new System.Windows.Forms.Padding(96, 96, 96, 96);
            radRibbonBar1.Name = "radRibbonBar1";
            radRibbonBar1.Size = new System.Drawing.Size(12800, 210);
            radRibbonBar1.TabIndex = 3;
            radRibbonBar1.Text = "帳號戶名查詢";
            // 
            // RadRibbonForm1
            // 
            AutoScaleBaseSize = new System.Drawing.Size(15, 33);
            AutoScaleDimensions = new System.Drawing.SizeF(15F, 33F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1646, 1103);
            Controls.Add(panel1);
            Controls.Add(radStatusStrip1);
            Controls.Add(radRibbonBar1);
            MainMenuStrip = null;
            Name = "RadRibbonForm1";
            Text = "帳號戶名查詢";
            ((System.ComponentModel.ISupportInitialize)radStatusStrip1).EndInit();
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)radLabel1).EndInit();
            ((System.ComponentModel.ISupportInitialize)radGridView1.MasterTemplate).EndInit();
            ((System.ComponentModel.ISupportInitialize)radGridView1).EndInit();
            ((System.ComponentModel.ISupportInitialize)radRibbonBar1).EndInit();
            ((System.ComponentModel.ISupportInitialize)this).EndInit();
            ResumeLayout(false);
            PerformLayout();

        }

        #endregion
        private Telerik.WinControls.UI.RadStatusStrip radStatusStrip1;
        private System.Windows.Forms.Panel panel1;
        private Telerik.WinControls.UI.RadGridView radGridView1;
        private Telerik.WinControls.UI.RadRibbonBar radRibbonBar1;
        private Telerik.WinControls.UI.RadLabel radLabel1;
        private System.Windows.Forms.Button button2;
    }
}
