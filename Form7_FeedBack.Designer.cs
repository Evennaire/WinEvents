namespace WinEvents {
    partial class Form7_FeedBack {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent() {
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.tableLayoutPanel2 = new System.Windows.Forms.TableLayoutPanel();
            this.radioButton_success = new System.Windows.Forms.RadioButton();
            this.radioButton_cancel = new System.Windows.Forms.RadioButton();
            this.radioButton_fail = new System.Windows.Forms.RadioButton();
            this.label_res = new System.Windows.Forms.Label();
            this.textBox_feedback = new System.Windows.Forms.TextBox();
            this.tableLayoutPanel3 = new System.Windows.Forms.TableLayoutPanel();
            this.button_ok = new System.Windows.Forms.Button();
            this.tableLayoutPanel1.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.tableLayoutPanel2.SuspendLayout();
            this.tableLayoutPanel3.SuspendLayout();
            this.SuspendLayout();
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 1;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.Controls.Add(this.groupBox1, 0, 1);
            this.tableLayoutPanel1.Controls.Add(this.label_res, 0, 0);
            this.tableLayoutPanel1.Controls.Add(this.textBox_feedback, 0, 2);
            this.tableLayoutPanel1.Controls.Add(this.tableLayoutPanel3, 0, 3);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 4;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 0F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(319, 109);
            this.tableLayoutPanel1.TabIndex = 0;
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.tableLayoutPanel2);
            this.groupBox1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.groupBox1.Font = new System.Drawing.Font("SimSun", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.groupBox1.Location = new System.Drawing.Point(3, 68);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(313, 1);
            this.groupBox1.TabIndex = 0;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "您对这次任务的评价Comment for this task";
            this.groupBox1.Visible = false;
            // 
            // tableLayoutPanel2
            // 
            this.tableLayoutPanel2.ColumnCount = 3;
            this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 223F));
            this.tableLayoutPanel2.Controls.Add(this.radioButton_success, 0, 0);
            this.tableLayoutPanel2.Controls.Add(this.radioButton_cancel, 2, 0);
            this.tableLayoutPanel2.Controls.Add(this.radioButton_fail, 1, 0);
            this.tableLayoutPanel2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel2.Location = new System.Drawing.Point(3, 22);
            this.tableLayoutPanel2.Name = "tableLayoutPanel2";
            this.tableLayoutPanel2.RowCount = 1;
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel2.Size = new System.Drawing.Size(307, 0);
            this.tableLayoutPanel2.TabIndex = 0;
            // 
            // radioButton_success
            // 
            this.radioButton_success.AutoSize = true;
            this.radioButton_success.Dock = System.Windows.Forms.DockStyle.Fill;
            this.radioButton_success.Font = new System.Drawing.Font("SimSun", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.radioButton_success.Location = new System.Drawing.Point(3, 3);
            this.radioButton_success.Name = "radioButton_success";
            this.radioButton_success.Size = new System.Drawing.Size(36, 1);
            this.radioButton_success.TabIndex = 0;
            this.radioButton_success.TabStop = true;
            this.radioButton_success.Text = "成功Success";
            this.radioButton_success.UseVisualStyleBackColor = true;
            this.radioButton_success.CheckedChanged += new System.EventHandler(this.radioButton_success_CheckedChanged);
            // 
            // radioButton_cancel
            // 
            this.radioButton_cancel.AutoSize = true;
            this.radioButton_cancel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.radioButton_cancel.Font = new System.Drawing.Font("SimSun", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.radioButton_cancel.Location = new System.Drawing.Point(87, 3);
            this.radioButton_cancel.Name = "radioButton_cancel";
            this.radioButton_cancel.Size = new System.Drawing.Size(217, 1);
            this.radioButton_cancel.TabIndex = 2;
            this.radioButton_cancel.TabStop = true;
            this.radioButton_cancel.Text = "这次不算Not this time";
            this.radioButton_cancel.UseVisualStyleBackColor = true;
            this.radioButton_cancel.CheckedChanged += new System.EventHandler(this.radioButton_cancel_CheckedChanged);
            // 
            // radioButton_fail
            // 
            this.radioButton_fail.AutoSize = true;
            this.radioButton_fail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.radioButton_fail.Font = new System.Drawing.Font("SimSun", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.radioButton_fail.Location = new System.Drawing.Point(45, 3);
            this.radioButton_fail.Name = "radioButton_fail";
            this.radioButton_fail.Size = new System.Drawing.Size(36, 1);
            this.radioButton_fail.TabIndex = 1;
            this.radioButton_fail.TabStop = true;
            this.radioButton_fail.Text = "失败Fail";
            this.radioButton_fail.UseVisualStyleBackColor = true;
            this.radioButton_fail.CheckedChanged += new System.EventHandler(this.radioButton_fail_CheckedChanged);
            // 
            // label_res
            // 
            this.label_res.AutoSize = true;
            this.label_res.Dock = System.Windows.Forms.DockStyle.Fill;
            this.label_res.Font = new System.Drawing.Font("Trebuchet MS", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_res.Location = new System.Drawing.Point(3, 0);
            this.label_res.Name = "label_res";
            this.label_res.Size = new System.Drawing.Size(313, 65);
            this.label_res.TabIndex = 1;
            this.label_res.Text = "执行结果";
            this.label_res.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // textBox_feedback
            // 
            this.textBox_feedback.Dock = System.Windows.Forms.DockStyle.Fill;
            this.textBox_feedback.Font = new System.Drawing.Font("SimSun", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.textBox_feedback.Location = new System.Drawing.Point(3, 68);
            this.textBox_feedback.Multiline = true;
            this.textBox_feedback.Name = "textBox_feedback";
            this.textBox_feedback.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textBox_feedback.Size = new System.Drawing.Size(313, 1);
            this.textBox_feedback.TabIndex = 2;
            this.textBox_feedback.Text = "如果执行失败，请描述当前情况和错误原因（如果知道的话）；请填写您的意见，如使用体验If the execution fails, please describe " +
    "the current situation and the reasons for the error (if known); provide your fee" +
    "dback on the user experience.";
            this.textBox_feedback.Visible = false;
            this.textBox_feedback.TextChanged += new System.EventHandler(this.textBox_feedback_TextChanged);
            // 
            // tableLayoutPanel3
            // 
            this.tableLayoutPanel3.ColumnCount = 2;
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 61.66008F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 38.33992F));
            this.tableLayoutPanel3.Controls.Add(this.button_ok, 1, 0);
            this.tableLayoutPanel3.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel3.Location = new System.Drawing.Point(3, 68);
            this.tableLayoutPanel3.Name = "tableLayoutPanel3";
            this.tableLayoutPanel3.RowCount = 1;
            this.tableLayoutPanel3.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel3.Size = new System.Drawing.Size(313, 38);
            this.tableLayoutPanel3.TabIndex = 3;
            // 
            // button_ok
            // 
            this.button_ok.Dock = System.Windows.Forms.DockStyle.Fill;
            this.button_ok.Font = new System.Drawing.Font("Trebuchet MS", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.button_ok.Location = new System.Drawing.Point(195, 3);
            this.button_ok.Name = "button_ok";
            this.button_ok.Size = new System.Drawing.Size(115, 32);
            this.button_ok.TabIndex = 0;
            this.button_ok.Text = "OK";
            this.button_ok.UseVisualStyleBackColor = true;
            this.button_ok.Click += new System.EventHandler(this.button_ok_Click);
            // 
            // Form7_FeedBack
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(319, 109);
            this.Controls.Add(this.tableLayoutPanel1);
            this.Name = "Form7_FeedBack";
            this.Text = "Info";
            this.tableLayoutPanel1.ResumeLayout(false);
            this.tableLayoutPanel1.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.tableLayoutPanel2.ResumeLayout(false);
            this.tableLayoutPanel2.PerformLayout();
            this.tableLayoutPanel3.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel2;
        private System.Windows.Forms.RadioButton radioButton_success;
        private System.Windows.Forms.RadioButton radioButton_fail;
        private System.Windows.Forms.RadioButton radioButton_cancel;
        private System.Windows.Forms.Label label_res;
        private System.Windows.Forms.TextBox textBox_feedback;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel3;
        private System.Windows.Forms.Button button_ok;
    }
}