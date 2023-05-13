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
            //test_op();
            //test_data();
            //return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try {
                Application.Run(new MyApplicationContext());
            } catch (Exception ex) {
                MessageBox.Show("程序异常退出，错误信息：\n"+ex.Message, "提示");
            }
            
            
        }
        static void test_op() {
            // 测试op.json的生成
            string log_dir = "./log";
            string[] dirs = Directory.GetDirectories(log_dir);
            foreach (string dir in dirs) {
                //if (
                //    dir.Split('\\')[1] != "填表2"
                //) continue;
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
        }

        static void test_data() {
            // 测试data.json的生成
            string log_dir = "./log";
            string[] dirs = Directory.GetDirectories(log_dir);
            foreach (string dir in dirs) {
                //if (
                //    dir.Split('\\')[1] != "填表2"
                //) continue;
                string[] files = Directory.GetFiles(dir);
                foreach (string file in files) {
                    if (file.EndsWith("_op.json")) {

                        string op_filename = file;
                        string ui_filename = op_filename.Replace("_op.json", "_uitree.json");
                        string data_filename = op_filename.Replace("_op.json", "_data.json");
                        Console.WriteLine(op_filename);
                        UIExtractor op = new UIExtractor(op_filename, ui_filename, data_filename); // 从event文件生成op文件
                    }
                }
            }
        }
    }
}
