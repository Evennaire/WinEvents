using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

using System.Windows.Automation;
using Newtonsoft.Json;

namespace WinEvents
{
    public partial class Form1 : Form
    {
        GlobalHook hook = null;
        UIElement ui = null;
        StringWriter sw = null;
        JsonWriter json = null;
        StreamWriter streamWriter = null;

        public Form1()
        {
            InitializeComponent();
        }


        private void Form1_Load(object sender, EventArgs e)
        {
            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
            // 初始化钩子对象
            if (hook == null)
            {
                hook = new GlobalHook();
                hook.KeyDown += new KeyEventHandler(hook_KeyDown);
                hook.KeyPress += new KeyPressEventHandler(hook_KeyPress);
                hook.KeyUp += new KeyEventHandler(hook_KeyUp);
                hook.OnMouseActivity += new MouseEventHandler(hook_OnMouseActivity);
            }
            // 初始化UI工具
            if (ui == null) {
                ui = new UIElement();
            }

        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (btnUnInstall.Enabled == true)
            {
                hook.Stop();
            }
        }

        private void btnInstallHook_Click(object sender, EventArgs e) {
            if (btnInstallHook.Enabled == true) {
                bool r = hook.Start();
                if (r) {
                    btnInstallHook.Enabled = false;
                    btnUnInstall.Enabled = true;
                    /// 设置记录文件
                    streamWriter = File.CreateText(gen_log_path());
                    json = new JsonTextWriter(streamWriter);
                    json.Formatting = Formatting.Indented;
                    json.WriteStartArray();
                    MessageBox.Show("开始记录！");
                }
                else {
                    MessageBox.Show("安装钩子失败!");
                }
            }
        }
        private void btnUnInstall_Click(object sender, EventArgs e)
        {
            if (btnUnInstall.Enabled == true)
            {
                hook.Stop();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;
                MessageBox.Show("停止记录!");
                // 保存文件
                json.WriteEndArray();
                json.Flush();
                streamWriter.Close();
            } else {
                MessageBox.Show("卸载钩子失败!");
            }
        }


        /// <summary>
        /// 鼠标移动事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.None) {
                state.AppendText("BUTTON:" + e.Button + " Clicks:" + e.Clicks + " X:" + e.X + " Y:" + e.Y);
                state.AppendText(Environment.NewLine);
            }
               
            if (e.Button == MouseButtons.Left & e.Clicks == 1)
            {
                try
                {
                    this.element.Text = ui.getBrowserInfo();
                    // 记录
                    json.WriteStartObject();
                    json.WritePropertyName("type");
                    json.WriteValue("MOUSE");
                    json.WritePropertyName("button");
                    json.WriteValue(e.Button);
                    json.WritePropertyName("clicks");
                    json.WriteValue(e.Clicks);
                    json.WritePropertyName("x");
                    json.WriteValue(e.X);
                    json.WritePropertyName("y");
                    json.WriteValue(e.Y);
                    json.WritePropertyName("element");
                    json.WriteValue(ui.getTextFromCursor());
                    json.WriteEndObject();
                    json.Flush();
                } catch { }

            }
        }
        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e)
        {
            state.AppendText("键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
        }
        /// <summary>
        /// 键盘输入
        /// </summary>
        void hook_KeyPress(object sender, KeyPressEventArgs e) {
            state.AppendText("键盘输入, " + e.KeyChar.ToString());
            state.AppendText(Environment.NewLine);
        }
        /// <summary>
        /// 键盘按下
        /// </summary>
        void hook_KeyDown(object sender, KeyEventArgs e) {
            state.AppendText("键盘按下, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            // 记录
            json.WriteStartObject();
            json.WritePropertyName("type");
            json.WriteValue("KEYBOARD");
            json.WritePropertyName("keydata");
            json.WriteValue(e.KeyData.ToString());
            json.WritePropertyName("keyvalue");
            json.WriteValue(e.KeyValue);
            json.WriteEndObject();
        }

        private void traverse_button_Click(object sender, EventArgs e) {
            this.element.Text = ui.getAllText(AutomationElement.RootElement);
        }

        /// <summary>
        /// 根据时间戳生成新的log文件路径
        /// </summary>
        /// <returns></returns>
        private string gen_log_path() {
            string dir = "./log/";
            if (!Directory.Exists(dir)) {
                Directory.CreateDirectory(dir);
            }
            var dt = DateTime.Now;
            DateTime dtStart = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1));
            DateTime dtNow = DateTime.Parse(DateTime.Now.ToString());
            TimeSpan toNow = dtNow.Subtract(dtStart);
            string timeStamp = toNow.Ticks.ToString();
            timeStamp = timeStamp.Substring(0, timeStamp.Length - 4);
            return dir + "log_" + timeStamp + ".json";
        }
    }
}
