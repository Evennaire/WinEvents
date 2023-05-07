using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try {
                Application.Run(new MyApplicationContext());
            } catch (Exception ex) {
                MessageBox.Show("程序异常退出，错误信息：\n"+ex.Message, "提示");
            }
            
            /*
            // 测试op.json的生成
            string log_dir = "./log";
            string[] dirs = Directory.GetDirectories(log_dir);
            foreach (string dir in dirs) {
                string[] files = Directory.GetFiles(dir);
                foreach (string file in files) {
                    if (file.EndsWith("_event.json")) {
                        string event_filename = file;
                        string op_filename = event_filename.Replace("_event.json", "_op.json");
                        Console.WriteLine(op_filename);
                        OperationList op = new OperationList(event_filename, op_filename); // 从event文件生成op文件
                    }
                }
            }
            */

            
            
            
        }
    }
}
