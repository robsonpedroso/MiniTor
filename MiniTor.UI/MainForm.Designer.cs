namespace MiniTor.UI
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            lblStatus = new Label();
            txtUrl = new TextBox();
            btnGo = new Button();
            webView21 = new Microsoft.Web.WebView2.WinForms.WebView2();
            ((System.ComponentModel.ISupportInitialize)webView21).BeginInit();
            SuspendLayout();
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(2, 17);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(28, 15);
            lblStatus.TabIndex = 0;
            lblStatus.Text = "URL";
            // 
            // txtUrl
            // 
            txtUrl.Location = new Point(2, 35);
            txtUrl.Name = "txtUrl";
            txtUrl.Size = new Size(938, 23);
            txtUrl.TabIndex = 1;
            // 
            // btnGo
            // 
            btnGo.Location = new Point(952, 34);
            btnGo.Name = "btnGo";
            btnGo.Size = new Size(75, 23);
            btnGo.TabIndex = 2;
            btnGo.Text = "Go";
            btnGo.UseVisualStyleBackColor = true;
            btnGo.Click += btnGo_Click_1;
            // 
            // webView21
            // 
            webView21.AllowExternalDrop = true;
            webView21.CreationProperties = null;
            webView21.DefaultBackgroundColor = Color.White;
            webView21.Location = new Point(2, 193);
            webView21.Name = "webView21";
            webView21.Size = new Size(1025, 499);
            webView21.TabIndex = 3;
            webView21.ZoomFactor = 1D;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1039, 704);
            Controls.Add(webView21);
            Controls.Add(btnGo);
            Controls.Add(txtUrl);
            Controls.Add(lblStatus);
            Name = "MainForm";
            Text = "Form1";
            ((System.ComponentModel.ISupportInitialize)webView21).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblStatus;
        private TextBox txtUrl;
        private Button btnGo;
        private Microsoft.Web.WebView2.WinForms.WebView2 webView21;
    }
}
