using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace WinEvents {
    class MyApplicationContext : ApplicationContext {
        //Component declarations
        private NotifyIcon TrayIcon;
        private ContextMenuStrip TrayIconContextMenu;
        private ToolStripMenuItem CloseMenuItem;
        private ToolStripMenuItem StartRecordMenuItem;
        private ToolStripMenuItem StopRecordMenuItem;
        private ToolStripMenuItem ChooseFileMenuItem;
        private ToolStripMenuItem OpenFileMenuItem;
        private ToolStripMenuItem ReplayMenuItem;
        private ToolStripMenuItem MiddleClickMenuItem;
        private ToolStripMenuItem OpenBlueToothMenuItem;
        private ToolStripMenuItem CloseBlueToothMenuItem;
        private Form1 mainForm;

        public MyApplicationContext() {
            Application.ApplicationExit += new EventHandler(this.OnApplicationExit);
            InitializeComponent();
            TrayIcon.Visible = true;
            mainForm = new Form1();
            mainForm.Show();
            //mainForm.Hide();
        }

        private void InitializeComponent() {
            TrayIcon = new NotifyIcon();

            TrayIcon.BalloonTipIcon = ToolTipIcon.Info;
            TrayIcon.BalloonTipText =
              "I noticed that you double-clicked me! What can I do for you?";
            TrayIcon.BalloonTipTitle = "You called Master?";
            TrayIcon.Text = "My fabulous tray icon demo application";


            //The icon is added to the project resources.
            //Here, I assume that the name of the file is 'TrayIcon.ico'
            TrayIcon.Icon = new Icon("icon.ico");

            //Optional - handle doubleclicks on the icon:
            TrayIcon.MouseClick += TrayIcon_Click;

            //Optional - Add a context menu to the TrayIcon:
            TrayIconContextMenu = new ContextMenuStrip();
            CloseMenuItem = new ToolStripMenuItem();
            StartRecordMenuItem = new ToolStripMenuItem();
            StopRecordMenuItem = new ToolStripMenuItem();
            ChooseFileMenuItem = new ToolStripMenuItem();
            OpenFileMenuItem = new ToolStripMenuItem();
            ReplayMenuItem = new ToolStripMenuItem();
            MiddleClickMenuItem = new ToolStripMenuItem();
            OpenBlueToothMenuItem = new ToolStripMenuItem();
            CloseBlueToothMenuItem = new ToolStripMenuItem();
            TrayIconContextMenu.SuspendLayout();

            // 
            // TrayIconContextMenu
            // 
            this.TrayIconContextMenu.Items.AddRange(new ToolStripItem[] {
                StartRecordMenuItem, 
                StopRecordMenuItem,
                ChooseFileMenuItem,
                OpenFileMenuItem,
                ReplayMenuItem,
                MiddleClickMenuItem,
                OpenBlueToothMenuItem,
                CloseBlueToothMenuItem,
                CloseMenuItem});
            this.TrayIconContextMenu.Name = "TrayIconContextMenu";
            this.TrayIconContextMenu.Size = new Size(153, 70);
            // CloseMenuItem
            this.CloseMenuItem.Name = "CloseMenuItem";
            this.CloseMenuItem.Size = new Size(152, 22);
            this.CloseMenuItem.Text = "退出程序";
            this.CloseMenuItem.Click += new EventHandler(this.CloseMenuItem_Click);
            // StartRecordMenuItem
            this.StartRecordMenuItem.Name = "StartRecordMenuItem";
            this.StartRecordMenuItem.Size = new Size(152, 22);
            this.StartRecordMenuItem.Text = "开始记录";
            this.StartRecordMenuItem.Click += new EventHandler(this.StartRecordMenuItem_Click);
            this.StartRecordMenuItem.Enabled = true;
            // StopRecordMenuItem
            this.StopRecordMenuItem.Name = "StopRecordMenuItem";
            this.StopRecordMenuItem.Size = new Size(152, 22);
            this.StopRecordMenuItem.Text = "停止记录";
            this.StopRecordMenuItem.Click += new EventHandler(this.StopRecordMenuItem_Click);
            this.StopRecordMenuItem.Enabled = false;
            // ChooseFileMenuItem
            this.ChooseFileMenuItem.Name = "ChooseFileMenuItem";
            this.ChooseFileMenuItem.Size = new Size(152, 22);
            this.ChooseFileMenuItem.Text = "加载记录文件";
            this.ChooseFileMenuItem.Click += new EventHandler(this.ChooseFileMenuItem_Click);
            // OpenFileMenuItem
            this.OpenFileMenuItem.Name = "OpenFileMenuItem";
            this.OpenFileMenuItem.Size = new Size(152, 22);
            this.OpenFileMenuItem.Text = "打开记录文件";
            this.OpenFileMenuItem.Click += new EventHandler(this.OpenFileMenuItem_Click);
            // ReplayMenuItem
            this.ReplayMenuItem.Name = "ReplayMenuItem";
            this.ReplayMenuItem.Size = new Size(152, 22);
            this.ReplayMenuItem.Text = "复现记录操作";
            this.ReplayMenuItem.Click += new EventHandler(this.ReplayMenuItem_Click);
            // MiddleClickMenuItem
            this.MiddleClickMenuItem.Name = "MiddleClickMenuItem";
            this.MiddleClickMenuItem.Size = new Size(152, 22);
            this.MiddleClickMenuItem.Text = "记录鼠标中键";
            this.MiddleClickMenuItem.Click += new EventHandler(this.MiddleClickMenuItem_Click);
            this.MiddleClickMenuItem.Checked = false;
            // OpenBlueToothMenuItem
            this.OpenBlueToothMenuItem.Name = "OpenBlueToothMenuItem";
            this.OpenBlueToothMenuItem.Size = new Size(152, 22);
            this.OpenBlueToothMenuItem.Text = "打开蓝牙";
            this.OpenBlueToothMenuItem.Click += new EventHandler(this.OpenBlueToothMenuItem_Click);
            this.OpenBlueToothMenuItem.Checked = false;
            // CloseBlueToothMenuItem
            this.CloseBlueToothMenuItem.Name = "CloseBlueToothMenuItem";
            this.CloseBlueToothMenuItem.Size = new Size(152, 22);
            this.CloseBlueToothMenuItem.Text = "关闭蓝牙";
            this.CloseBlueToothMenuItem.Click += new EventHandler(this.CloseBlueToothMenuItem_Click);
            this.CloseBlueToothMenuItem.Checked = false;
            OpenBlueToothMenuItem.Enabled = true;
            CloseBlueToothMenuItem.Enabled = false;

            TrayIconContextMenu.ResumeLayout(false);
            TrayIcon.ContextMenuStrip = TrayIconContextMenu;
        }


        private void TrayIcon_Click(object sender, MouseEventArgs e) {
            //Here, you can do stuff if the tray icon is doubleclicked
            //TrayIcon.ShowBalloonTip(10000);
            if (e.Button == MouseButtons.Left) {
                mainForm.Show();
            }
            
        }


        private void StartRecordMenuItem_Click(object sender, EventArgs e) {
            mainForm.btnInstallHook_Click(null, null);
            StopRecordMenuItem.Enabled = true;
            StartRecordMenuItem.Enabled = false;
        }

        private void StopRecordMenuItem_Click(object sender, EventArgs e) {
            mainForm.btnUnInstall_Click(null, null);
            mainForm.Show();
            Thread.Sleep(1000);
            mainForm.button_loop_Click(null, null);
            StopRecordMenuItem.Enabled = false;
            StartRecordMenuItem.Enabled = true;
        }

        private void ChooseFileMenuItem_Click(Object sender, EventArgs e) {
            mainForm.choose_file();
        }

        private void OpenFileMenuItem_Click(Object sender, EventArgs e) {
            if (mainForm.load_file_path == "undefined") {
                MessageBox.Show("未选择文件!", "错误");
            } else {
                System.Diagnostics.Process.Start(mainForm.load_file_path);
            }
        }

        private void ReplayMenuItem_Click(object sender, EventArgs e) {
            mainForm.replay();
        }

        private void MiddleClickMenuItem_Click(object sender, EventArgs e) {
            this.MiddleClickMenuItem.Checked = !this.MiddleClickMenuItem.Checked;
            mainForm.record_middle = !mainForm.record_middle;
        }

        private void OpenBlueToothMenuItem_Click(object sender, EventArgs e) {
            if (OpenBlueToothMenuItem.Enabled == true) {
                OpenBlueToothMenuItem.Enabled = false;
                CloseBlueToothMenuItem.Enabled = true;
                mainForm.bluetooth_start();
            }
        }

        private void CloseBlueToothMenuItem_Click(object sender, EventArgs e) {
            if (CloseBlueToothMenuItem.Enabled == true) {
                CloseBlueToothMenuItem.Enabled = false;
                OpenBlueToothMenuItem.Enabled = true;
                mainForm.bluetooth_stop();
            }
        }

        private void CloseMenuItem_Click(object sender, EventArgs e) {
            /*if (MessageBox.Show("您真的要退出吗？", 
                                "退出程序", 
                                MessageBoxButtons.YesNo, 
                                MessageBoxIcon.Exclamation,
                                MessageBoxDefaultButton.Button2) 
                                == DialogResult.Yes) {
                TrayIcon.Visible = false;
                Application.Exit();
            }*/
            TrayIcon.Visible = false;
            Application.Exit();
        }

        private void OnApplicationExit(object sender, EventArgs e) {
            mainForm.Close();
        }
    }
}
