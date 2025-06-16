using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinEvents
{
    public static class Main_Program {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        /// 
        [STAThread]
        public static void Main(string[] args) {
            //test_op();test_data();return;

            Utils.GPT.load_apikey();

            if (args.Length > 0) {
                string new_root_dir = args[0];
                Utils.reset_log_dir(new_root_dir);
            }
            

            if (!Directory.Exists(Utils.log_dir)) {
                Directory.CreateDirectory(Utils.log_dir);
            }

            if (!File.Exists(Utils.global_log_path)) {
                using (FileStream fs = File.Create(Utils.global_log_path)) { }
            }

            Utils.logWriter = new StreamWriter(Utils.global_log_path, true);

            if (Utils.print_to_log_file) {
                Console.SetOut(Utils.logWriter);
                Console.SetError(Utils.logWriter);
            }

            Console.WriteLine("start applicaition.run");

            //Application.ThreadException += (sender, args_) => HandleException(args_.Exception);
            //AppDomain.CurrentDomain.UnhandledException += (sender, args_) => HandleException(args_.ExceptionObject as Exception);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            //try {
            Application.Run(new MyApplicationContext());

            Utils.logWriter.Flush();
            Utils.logWriter.Close();
            /*} catch (Exception ex) {
                Console.Error.WriteLine("程序异常退出，错误信息：\n" + ex.Message, "提示");
                Console.Out.Flush();
                Utils.logWriter.Flush();
                Utils.logWriter.Close();
                MessageBox.Show("程序异常退出，错误信息：\n"+ex.Message, "提示");
                
            */
            
            
        }

        static void HandleException(Exception ex) {
            // 这里可以记录异常信息到日志
            Form1_Main.SafeCleanupOnCrash();
            MessageBox.Show("程序发生异常并已自动保存数据：" + ex?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.Exit(1);
        }

        static void test_op() {
            // 测试op.json的生成
            string log_dir = "./log";
            string[] dirs = Directory.GetDirectories(log_dir);
            foreach (string dir in dirs) {
                /*if (
                    dir.Split('\\')[1] != "图注3"
                ) continue;*/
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
                /*if (
                    dir.Split('\\')[1] != "图注3"
                ) continue;*/
                string[] files = Directory.GetFiles(dir);
                foreach (string file in files) {
                    if (file.EndsWith("_op.json")) {

                        string op_filename = file;
                        string ui_filename = op_filename.Replace("_op.json", "_uitree.json");
                        string data_filename = op_filename.Replace("_op.json", "_data.json");
                        Console.WriteLine(op_filename);
                        UIExtractor op = new UIExtractor(op_filename, ui_filename, data_filename, ""); // 从event文件生成op文件
                    }
                }
            }
        }
    }
}
