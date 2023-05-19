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
            try {
                Application.Run(new MyApplicationContext());
            } catch (Exception ex) {
                MessageBox.Show("程序异常退出，错误信息：\n"+ex.Message, "提示");
            }

            
            // 测试op.json的生成
            /*
            string event_path = "D:\\download\\实验数据-一周\\1681010985192\\log_1681010985192_event.json";
            string op_path = "D:\\download\\实验数据-一周\\1681026527919\\log_1681010985192_op.json";

            OperationList op = new OperationList(event_path, op_path); // 从event文件生成op文件
            */
            
        }

        /*
        public static async void run() {
            Console.WriteLine("calling openai");
            var result = await OpenAIUtils.callAPI("tell me who is the first president of USA.");
            Console.WriteLine(result);
            Thread.Sleep(10000);
        }*/
    }
}
