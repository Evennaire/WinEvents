using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinEvents {
    public partial class Form2 : Form {
        public Form2() {
            InitializeComponent();
            
        }

        public void run(String jsonfile) {
            /*
            /// 复现最新的json文件
            
            string jsonfile = "";
            foreach (string subdir in Directory.GetFiles("./log/")) {
                DirectoryInfo fi1 = new DirectoryInfo(subdir);
                DateTime created = fi1.LastWriteTime;
                if (subdir.EndsWith("_op.json") && subdir.CompareTo(jsonfile) > 0) {// created > lastHigh) {
                    jsonfile = subdir;
                }
            }
            */
            //Console.WriteLine(jsonfile);
            JArray op_list_from_file = null;
            using (StreamReader file = File.OpenText(jsonfile)) {
                using (JsonTextReader reader = new JsonTextReader(file)) {
                    op_list_from_file = (JArray)JToken.ReadFrom(reader);
                }
            }
            LoopTask loopTask = new LoopTask();
            bool res = loopTask.extract_loop(op_list_from_file);
            if (res) {
                loopTask.show_loop(textbox_task);
            } else {
                // 抽取循环失败
                textbox_task.AppendText("Loop failed!");
            }
            this.ShowDialog();
        }

        public void button_yes_Click(object sender, EventArgs e) {
            Console.WriteLine("execute!");
            this.Close();
        }

        public void button_no_Click(object sender, EventArgs e) {
            this.Close();
        }
    }
}
