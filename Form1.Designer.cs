namespace WinEvents
{
    partial class Form1
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.btnInstallHook = new System.Windows.Forms.Button();
            this.lbKeyState = new System.Windows.Forms.TextBox();
            this.lbMouseState = new System.Windows.Forms.TextBox();
            this.btnUnInstall = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // btnInstallHook
            // 
            this.btnInstallHook.Location = new System.Drawing.Point(609, 123);
            this.btnInstallHook.Name = "btnInstallHook";
            this.btnInstallHook.Size = new System.Drawing.Size(125, 23);
            this.btnInstallHook.TabIndex = 0;
            this.btnInstallHook.Text = "btnInstallHook";
            this.btnInstallHook.UseVisualStyleBackColor = true;
            this.btnInstallHook.Click += new System.EventHandler(this.btnInstallHook_Click);
            // 
            // lbKeyState
            // 
            this.lbKeyState.BackColor = System.Drawing.Color.White;
            this.lbKeyState.Location = new System.Drawing.Point(143, 192);
            this.lbKeyState.Name = "lbKeyState";
            this.lbKeyState.Size = new System.Drawing.Size(397, 21);
            this.lbKeyState.TabIndex = 1;
            // 
            // lbMouseState
            // 
            this.lbMouseState.Location = new System.Drawing.Point(143, 123);
            this.lbMouseState.Name = "lbMouseState";
            this.lbMouseState.Size = new System.Drawing.Size(397, 21);
            this.lbMouseState.TabIndex = 2;
            // 
            // btnUnInstall
            // 
            this.btnUnInstall.Location = new System.Drawing.Point(609, 192);
            this.btnUnInstall.Name = "btnUnInstall";
            this.btnUnInstall.Size = new System.Drawing.Size(108, 23);
            this.btnUnInstall.TabIndex = 3;
            this.btnUnInstall.Text = "btnUnInstall";
            this.btnUnInstall.UseVisualStyleBackColor = true;
            this.btnUnInstall.Click += new System.EventHandler(this.btnUnInstall_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 450);
            this.Controls.Add(this.btnUnInstall);
            this.Controls.Add(this.lbMouseState);
            this.Controls.Add(this.lbKeyState);
            this.Controls.Add(this.btnInstallHook);
            this.Name = "Form1";
            this.Text = "Form1";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnInstallHook;
        private System.Windows.Forms.TextBox lbKeyState;
        private System.Windows.Forms.TextBox lbMouseState;
        private System.Windows.Forms.Button btnUnInstall;
    }
}

