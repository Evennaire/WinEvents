using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace WinEvents
{
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main()
        {
            //Thread thread = new Thread(run);
            //thread.Start();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Thread t = new Thread(run);
            t.Start();

            try {
                Application.Run(new MyApplicationContext());
            } catch (Exception ex) {
                MessageBox.Show("程序异常退出，错误信息：\n"+ex.Message, "提示");
            }
        }

        
        public static void run() {
            WindowSwitcher.SwitchToWindow("Feishu");
        }
    }
}
