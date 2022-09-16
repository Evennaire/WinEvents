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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.button_loop = new System.Windows.Forms.Button();
            this.btnUnInstall = new System.Windows.Forms.Button();
            this.btnInstallHook = new System.Windows.Forms.Button();
            this.tableLayoutPanel8 = new System.Windows.Forms.TableLayoutPanel();
            this.tableLayoutPanel9 = new System.Windows.Forms.TableLayoutPanel();
            this.button_bgrec = new System.Windows.Forms.Button();
            this.tableLayoutPanel3 = new System.Windows.Forms.TableLayoutPanel();
            this.button_auto_pause = new System.Windows.Forms.Button();
            this.button_auto_skip = new System.Windows.Forms.Button();
            this.textBox_auto = new System.Windows.Forms.TextBox();
            this.button_auto_resume = new System.Windows.Forms.Button();
            this.tableLayoutPanel8.SuspendLayout();
            this.tableLayoutPanel9.SuspendLayout();
            this.tableLayoutPanel3.SuspendLayout();
            this.SuspendLayout();
            // 
            // button_loop
            // 
            this.button_loop.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_loop.AutoEllipsis = true;
            this.button_loop.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_loop.BackgroundImage")));
            this.button_loop.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_loop.Font = new System.Drawing.Font("微软雅黑", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.button_loop.Location = new System.Drawing.Point(130, 10);
            this.button_loop.Name = "button_loop";
            this.button_loop.Size = new System.Drawing.Size(30, 30);
            this.button_loop.TabIndex = 5;
            this.button_loop.UseVisualStyleBackColor = true;
            this.button_loop.Click += new System.EventHandler(this.button_loop_Click);
            // 
            // btnUnInstall
            // 
            this.btnUnInstall.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnUnInstall.AutoEllipsis = true;
            this.btnUnInstall.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnUnInstall.BackgroundImage")));
            this.btnUnInstall.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnUnInstall.Font = new System.Drawing.Font("微软雅黑", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.btnUnInstall.Location = new System.Drawing.Point(72, 10);
            this.btnUnInstall.Name = "btnUnInstall";
            this.btnUnInstall.Size = new System.Drawing.Size(30, 30);
            this.btnUnInstall.TabIndex = 3;
            this.btnUnInstall.UseVisualStyleBackColor = true;
            this.btnUnInstall.Click += new System.EventHandler(this.btnUnInstall_Click);
            // 
            // btnInstallHook
            // 
            this.btnInstallHook.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.btnInstallHook.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnInstallHook.BackgroundImage")));
            this.btnInstallHook.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnInstallHook.Font = new System.Drawing.Font("微软雅黑", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel, ((byte)(134)));
            this.btnInstallHook.Location = new System.Drawing.Point(14, 10);
            this.btnInstallHook.Name = "btnInstallHook";
            this.btnInstallHook.Size = new System.Drawing.Size(30, 30);
            this.btnInstallHook.TabIndex = 0;
            this.btnInstallHook.UseVisualStyleBackColor = true;
            this.btnInstallHook.Click += new System.EventHandler(this.btnInstallHook_Click);
            // 
            // tableLayoutPanel8
            // 
            this.tableLayoutPanel8.ColumnCount = 1;
            this.tableLayoutPanel8.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel8.Controls.Add(this.tableLayoutPanel9, 0, 0);
            this.tableLayoutPanel8.Controls.Add(this.tableLayoutPanel3, 0, 1);
            this.tableLayoutPanel8.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel8.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel8.Name = "tableLayoutPanel8";
            this.tableLayoutPanel8.RowCount = 2;
            this.tableLayoutPanel8.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 52.12766F));
            this.tableLayoutPanel8.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 47.87234F));
            this.tableLayoutPanel8.Size = new System.Drawing.Size(239, 111);
            this.tableLayoutPanel8.TabIndex = 7;
            // 
            // tableLayoutPanel9
            // 
            this.tableLayoutPanel9.ColumnCount = 4;
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanel9.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tableLayoutPanel9.Controls.Add(this.btnUnInstall, 1, 0);
            this.tableLayoutPanel9.Controls.Add(this.button_bgrec, 3, 0);
            this.tableLayoutPanel9.Controls.Add(this.button_loop, 2, 0);
            this.tableLayoutPanel9.Controls.Add(this.btnInstallHook, 0, 0);
            this.tableLayoutPanel9.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel9.Location = new System.Drawing.Point(3, 3);
            this.tableLayoutPanel9.Name = "tableLayoutPanel9";
            this.tableLayoutPanel9.RowCount = 1;
            this.tableLayoutPanel9.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel9.Size = new System.Drawing.Size(233, 51);
            this.tableLayoutPanel9.TabIndex = 0;
            // 
            // button_bgrec
            // 
            this.button_bgrec.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_bgrec.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_bgrec.BackgroundImage")));
            this.button_bgrec.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_bgrec.DialogResult = System.Windows.Forms.DialogResult.Yes;
            this.button_bgrec.Location = new System.Drawing.Point(188, 10);
            this.button_bgrec.Name = "button_bgrec";
            this.button_bgrec.Size = new System.Drawing.Size(30, 30);
            this.button_bgrec.TabIndex = 6;
            this.button_bgrec.UseVisualStyleBackColor = true;
            this.button_bgrec.Click += new System.EventHandler(this.button_bgrec_Click);
            // 
            // tableLayoutPanel3
            // 
            this.tableLayoutPanel3.ColumnCount = 4;
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.tableLayoutPanel3.Controls.Add(this.textBox_auto, 0, 0);
            this.tableLayoutPanel3.Controls.Add(this.button_auto_pause, 1, 0);
            this.tableLayoutPanel3.Controls.Add(this.button_auto_skip, 3, 0);
            this.tableLayoutPanel3.Controls.Add(this.button_auto_resume, 2, 0);
            this.tableLayoutPanel3.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel3.Location = new System.Drawing.Point(3, 60);
            this.tableLayoutPanel3.Name = "tableLayoutPanel3";
            this.tableLayoutPanel3.RowCount = 1;
            this.tableLayoutPanel3.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel3.Size = new System.Drawing.Size(233, 48);
            this.tableLayoutPanel3.TabIndex = 1;
            // 
            // button_auto_pause
            // 
            this.button_auto_pause.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_auto_pause.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_auto_pause.BackgroundImage")));
            this.button_auto_pause.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_auto_pause.Location = new System.Drawing.Point(101, 9);
            this.button_auto_pause.Name = "button_auto_pause";
            this.button_auto_pause.Size = new System.Drawing.Size(30, 30);
            this.button_auto_pause.TabIndex = 0;
            this.button_auto_pause.UseVisualStyleBackColor = true;
            this.button_auto_pause.Click += new System.EventHandler(this.button_auto_pause_Click);
            // 
            // button_auto_skip
            // 
            this.button_auto_skip.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_auto_skip.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_auto_skip.BackgroundImage")));
            this.button_auto_skip.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_auto_skip.Location = new System.Drawing.Point(194, 9);
            this.button_auto_skip.Name = "button_auto_skip";
            this.button_auto_skip.Size = new System.Drawing.Size(30, 30);
            this.button_auto_skip.TabIndex = 1;
            this.button_auto_skip.UseVisualStyleBackColor = true;
            this.button_auto_skip.Click += new System.EventHandler(this.button_auto_skip_Click);
            // 
            // textBox_auto
            // 
            this.textBox_auto.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.textBox_auto.Cursor = System.Windows.Forms.Cursors.Arrow;
            this.textBox_auto.Font = new System.Drawing.Font("微软雅黑 Light", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBox_auto.Location = new System.Drawing.Point(3, 12);
            this.textBox_auto.Name = "textBox_auto";
            this.textBox_auto.ReadOnly = true;
            this.textBox_auto.Size = new System.Drawing.Size(87, 23);
            this.textBox_auto.TabIndex = 2;
            this.textBox_auto.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            // 
            // button_auto_resume
            // 
            this.button_auto_resume.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.button_auto_resume.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button_auto_resume.BackgroundImage")));
            this.button_auto_resume.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button_auto_resume.Location = new System.Drawing.Point(147, 9);
            this.button_auto_resume.Name = "button_auto_resume";
            this.button_auto_resume.Size = new System.Drawing.Size(30, 30);
            this.button_auto_resume.TabIndex = 3;
            this.button_auto_resume.UseVisualStyleBackColor = true;
            this.button_auto_resume.Click += new System.EventHandler(this.button_auto_resume_Click);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.SystemColors.Control;
            this.ClientSize = new System.Drawing.Size(239, 111);
            this.Controls.Add(this.tableLayoutPanel8);
            this.Font = new System.Drawing.Font("微软雅黑", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.ForeColor = System.Drawing.SystemColors.ControlText;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(13);
            this.Name = "Form1";
            this.Text = "PCHelper";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            this.Load += new System.EventHandler(this.Form1_Load);
            this.Paint += new System.Windows.Forms.PaintEventHandler(this.Form1_Paint);
            this.tableLayoutPanel8.ResumeLayout(false);
            this.tableLayoutPanel9.ResumeLayout(false);
            this.tableLayoutPanel3.ResumeLayout(false);
            this.tableLayoutPanel3.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.Button button_loop;
        private System.Windows.Forms.Button btnUnInstall;
        private System.Windows.Forms.Button btnInstallHook;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel8;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel9;
        private System.Windows.Forms.Button button_bgrec;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel3;
        private System.Windows.Forms.Button button_auto_pause;
        private System.Windows.Forms.Button button_auto_skip;
        private System.Windows.Forms.TextBox textBox_auto;
        private System.Windows.Forms.Button button_auto_resume;
    }
}

