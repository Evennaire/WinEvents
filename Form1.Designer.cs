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
            this.element = new System.Windows.Forms.TextBox();
            this.state = new System.Windows.Forms.TextBox();
            this.btnUnInstall = new System.Windows.Forms.Button();
            this.button1 = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // btnInstallHook
            // 
            this.btnInstallHook.AutoSize = true;
            this.btnInstallHook.Font = new System.Drawing.Font("宋体", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnInstallHook.Location = new System.Drawing.Point(113, 77);
            this.btnInstallHook.Margin = new System.Windows.Forms.Padding(11, 10, 11, 10);
            this.btnInstallHook.Name = "btnInstallHook";
            this.btnInstallHook.Size = new System.Drawing.Size(278, 63);
            this.btnInstallHook.TabIndex = 0;
            this.btnInstallHook.Text = "开始记录";
            this.btnInstallHook.UseVisualStyleBackColor = true;
            this.btnInstallHook.Click += new System.EventHandler(this.btnInstallHook_Click);
            // 
            // element
            // 
            this.element.BackColor = System.Drawing.Color.White;
            this.element.Location = new System.Drawing.Point(113, 494);
            this.element.Margin = new System.Windows.Forms.Padding(11, 10, 11, 10);
            this.element.Multiline = true;
            this.element.Name = "element";
            this.element.ReadOnly = true;
            this.element.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.element.Size = new System.Drawing.Size(632, 266);
            this.element.TabIndex = 1;
            // 
            // state
            // 
            this.state.Location = new System.Drawing.Point(113, 182);
            this.state.Margin = new System.Windows.Forms.Padding(11, 10, 11, 10);
            this.state.Multiline = true;
            this.state.Name = "state";
            this.state.ReadOnly = true;
            this.state.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.state.Size = new System.Drawing.Size(632, 265);
            this.state.TabIndex = 2;
            this.state.TextChanged += new System.EventHandler(this.state_TextChanged);
            // 
            // btnUnInstall
            // 
            this.btnUnInstall.AutoSize = true;
            this.btnUnInstall.Font = new System.Drawing.Font("宋体", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnUnInstall.Location = new System.Drawing.Point(462, 77);
            this.btnUnInstall.Margin = new System.Windows.Forms.Padding(11, 10, 11, 10);
            this.btnUnInstall.Name = "btnUnInstall";
            this.btnUnInstall.Size = new System.Drawing.Size(283, 63);
            this.btnUnInstall.TabIndex = 3;
            this.btnUnInstall.Text = "停止记录";
            this.btnUnInstall.UseVisualStyleBackColor = true;
            this.btnUnInstall.Click += new System.EventHandler(this.btnUnInstall_Click);
            // 
            // button1
            // 
            this.button1.AutoSize = true;
            this.button1.Font = new System.Drawing.Font("宋体", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.button1.Location = new System.Drawing.Point(292, 803);
            this.button1.Margin = new System.Windows.Forms.Padding(6, 5, 6, 5);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(278, 63);
            this.button1.TabIndex = 4;
            this.button1.Text = "显示操作";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(11F, 19F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.ClientSize = new System.Drawing.Size(864, 954);
            this.Controls.Add(this.button1);
            this.Controls.Add(this.btnUnInstall);
            this.Controls.Add(this.state);
            this.Controls.Add(this.element);
            this.Controls.Add(this.btnInstallHook);
            this.Font = new System.Drawing.Font("宋体", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.Margin = new System.Windows.Forms.Padding(11, 10, 11, 10);
            this.Name = "Form1";
            this.Text = "Form1";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnInstallHook;
        private System.Windows.Forms.TextBox element;
        private System.Windows.Forms.TextBox state;
        private System.Windows.Forms.Button btnUnInstall;
        private System.Windows.Forms.Button button1;
    }
}

