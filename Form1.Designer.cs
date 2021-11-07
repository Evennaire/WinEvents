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
            this.traverse_button = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // btnInstallHook
            // 
            this.btnInstallHook.Location = new System.Drawing.Point(663, 46);
            this.btnInstallHook.Name = "btnInstallHook";
            this.btnInstallHook.Size = new System.Drawing.Size(125, 23);
            this.btnInstallHook.TabIndex = 0;
            this.btnInstallHook.Text = "开始记录";
            this.btnInstallHook.UseVisualStyleBackColor = true;
            this.btnInstallHook.Click += new System.EventHandler(this.btnInstallHook_Click);
            // 
            // element
            // 
            this.element.BackColor = System.Drawing.Color.White;
            this.element.Location = new System.Drawing.Point(47, 196);
            this.element.Multiline = true;
            this.element.Name = "element";
            this.element.ReadOnly = true;
            this.element.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.element.Size = new System.Drawing.Size(602, 202);
            this.element.TabIndex = 1;
            // 
            // state
            // 
            this.state.Location = new System.Drawing.Point(47, 46);
            this.state.Multiline = true;
            this.state.Name = "state";
            this.state.ReadOnly = true;
            this.state.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.state.Size = new System.Drawing.Size(602, 127);
            this.state.TabIndex = 2;
            // 
            // btnUnInstall
            // 
            this.btnUnInstall.Location = new System.Drawing.Point(663, 75);
            this.btnUnInstall.Name = "btnUnInstall";
            this.btnUnInstall.Size = new System.Drawing.Size(125, 23);
            this.btnUnInstall.TabIndex = 3;
            this.btnUnInstall.Text = "停止记录";
            this.btnUnInstall.UseVisualStyleBackColor = true;
            this.btnUnInstall.Click += new System.EventHandler(this.btnUnInstall_Click);
            // 
            // traverse_button
            // 
            this.traverse_button.Location = new System.Drawing.Point(663, 196);
            this.traverse_button.Name = "traverse_button";
            this.traverse_button.Size = new System.Drawing.Size(125, 23);
            this.traverse_button.TabIndex = 4;
            this.traverse_button.Text = "遍历界面（禁用）";
            this.traverse_button.UseVisualStyleBackColor = true;
            this.traverse_button.Click += new System.EventHandler(this.traverse_button_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 450);
            this.Controls.Add(this.traverse_button);
            this.Controls.Add(this.btnUnInstall);
            this.Controls.Add(this.state);
            this.Controls.Add(this.element);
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
        private System.Windows.Forms.TextBox element;
        private System.Windows.Forms.TextBox state;
        private System.Windows.Forms.Button btnUnInstall;
        private System.Windows.Forms.Button traverse_button;
    }
}

