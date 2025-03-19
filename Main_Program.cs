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
        public static void Main() {
            //test_op();test_data();return;

            //string ret = "dsafadfs, s Type: FunctionKey, Element: id=[180], Key: \"LControlKey D\"";

            //var regex = new Regex(@"Type:\s*(?<Type>[^,]+)(?:,\s*(?:Element:\s*id\s*=\s*(?<ElementId>[^\]]+\])|Window:\s*id\s*=\s*(?<WindowId>.+)|Url:\s*""(?<Url>[^""]+)""|Key:\s*""(?<Key>[^""]+)""|Text:\s*""(?<Text>[^""]*)""))*");

            //var match = regex.Match(ret);

            //if (match.Success) {
            //    string type_infer = match.Groups["Type"].Value.Trim('.');
            //    string elementIdStr = match.Groups["ElementId"].Success ? match.Groups["ElementId"].Value : null;
            //    string text = match.Groups["Text"].Success ? match.Groups["Text"].Value : null;
            //    string url = match.Groups["Url"].Success ? match.Groups["Url"].Value : null;
            //    string key = match.Groups["Key"].Success ? match.Groups["Key"].Value : null;
            //    int WindowId = match.Groups["WindowId"].Success ? int.Parse(match.Groups["WindowId"].Value.Trim('[').Trim(']')) : -1;
            //    Console.WriteLine(elementIdStr);
            //    Console.WriteLine(key);
            //}
            //return;

            Utils.GPT.load_apikey();

            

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
