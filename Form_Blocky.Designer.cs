namespace WinEvents {
    partial class Form_Blocky {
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
            this.webBrowser_main = new System.Windows.Forms.WebBrowser();
            this.ShowCodeButton = new System.Windows.Forms.Button();
            this.RunCodeButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // webBrowser_main
            // 
            this.webBrowser_main.Location = new System.Drawing.Point(56, 68);
            this.webBrowser_main.MinimumSize = new System.Drawing.Size(20, 20);
            this.webBrowser_main.Name = "webBrowser_main";
            this.webBrowser_main.Size = new System.Drawing.Size(685, 358);
            this.webBrowser_main.TabIndex = 0;
            this.webBrowser_main.DocumentCompleted += new System.Windows.Forms.WebBrowserDocumentCompletedEventHandler(this.WebBrowser_LoadCompleted);
            // 
            // ShowCodeButton
            // 
            this.ShowCodeButton.Location = new System.Drawing.Point(109, 23);
            this.ShowCodeButton.Name = "ShowCodeButton";
            this.ShowCodeButton.Size = new System.Drawing.Size(146, 23);
            this.ShowCodeButton.TabIndex = 1;
            this.ShowCodeButton.Text = "ShowCodeButton";
            this.ShowCodeButton.UseVisualStyleBackColor = true;
            // 
            // RunCodeButton
            // 
            this.RunCodeButton.Location = new System.Drawing.Point(413, 23);
            this.RunCodeButton.Name = "RunCodeButton";
            this.RunCodeButton.Size = new System.Drawing.Size(146, 23);
            this.RunCodeButton.TabIndex = 2;
            this.RunCodeButton.Text = "RunCodeButton";
            this.RunCodeButton.UseVisualStyleBackColor = true;
            // 
            // Form_Blocky
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 450);
            this.Controls.Add(this.RunCodeButton);
            this.Controls.Add(this.ShowCodeButton);
            this.Controls.Add(this.webBrowser_main);
            this.Name = "Form_Blocky";
            this.Text = "Form_Blocky";
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.WebBrowser webBrowser_main;
        private System.Windows.Forms.Button ShowCodeButton;
        private System.Windows.Forms.Button RunCodeButton;
    }
}