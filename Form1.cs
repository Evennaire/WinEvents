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
using Newtonsoft.Json.Linq;

namespace WinEvents
{
    public partial class Form1 : Form
    {
        GlobalHook hook = null;
        UIElement ui = null;
        JsonWriter json = null;
        StreamWriter streamWriter = null;
        JArray event_list = null;

        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        OperationList op_list = null;

        HashSet<string> down_keys = new HashSet<string>();

        //判断左键
        double mouseVerticalPosition;
        double mouseHorizontalPosition;
        DateTime clickedTime;
        TimeSpan DOUBLECLICK_THRESHOLD = new TimeSpan(TimeSpan.TicksPerMillisecond*500);// 500ms=0.5s

        public Form1()
        {
            InitializeComponent();
        }


        private void Form1_Load(object sender, EventArgs e)
        {
            TopMost = true;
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
            //Console.ReadLine();
            //Automation.RemoveAllEventHandlers();


        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (btnUnInstall.Enabled == true)
            {
                hook.Stop();
            }
        }
        /// <summary>
        /// 安装钩子，开始记录
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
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
                    //json.WriteStartArray();
                    event_list = new JArray();
                    /// 设置操作记录文件
                    op_sw = File.CreateText(gen_log_path("op"));
                    op_json = new JsonTextWriter(op_sw);
                    op_json.Formatting = Formatting.Indented;
                    op_list = new OperationList();
                    MessageBox.Show("开始记录！");
                    Automation.AddAutomationEventHandler(
                        eventId: WindowPattern.WindowOpenedEvent,
                        element: AutomationElement.RootElement,
                        scope: TreeScope.Children,
                        eventHandler: OnWindowOpened);
                    Automation.AddAutomationFocusChangedEventHandler(OnFocusChanged);

                    op_list.file_watcher();

                } else {
                    MessageBox.Show("安装钩子失败!");
                }
            }
        }
        /// <summary>
        /// 卸载钩子，停止记录
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnUnInstall_Click(object sender, EventArgs e)
        {
            if (btnUnInstall.Enabled == true)
            {
                hook.Stop();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;
                MessageBox.Show("停止记录!");
                // 保存文件
                //json.WriteEndArray();
                event_list.WriteTo(json);
                json.Flush();
                streamWriter.Close();
                op_list.Clear();
                op_list.op_list.WriteTo(op_json);
                op_json.Flush();
                op_sw.Close();

            } else {
                MessageBox.Show("卸载钩子失败!");
            }
        }

        /// <summary>
        /// 鼠标事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键按下
                    if ((e.Y - mouseVerticalPosition == 0) && (e.X - mouseHorizontalPosition == 0) && (DateTime.Now - clickedTime < DOUBLECLICK_THRESHOLD)) {
                        /// 双击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 2" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        try {
                            this.element.Text = "double click!";
                            event_list.Remove(event_list.Last());
                            op_list.remove_last();
                            JObject event_object = new JObject();
                            event_object.Add("type", "mouse");
                            event_object.Add("button", e.Button.ToString());
                            event_object.Add("clicks", 2);
                            event_object.Add("x", e.X);
                            event_object.Add("y", e.Y);
                            event_object.Add("element", ui.getElementInfoFromCursor());
                            //event_object.Add("path", ui.getPathFromCursor());
                            event_object.Add("window", ui.getWindowInfoFromCursor());
                            //event_object.Add("context", ui.getContext());
                            event_list.Add(event_object);
                            op_list.new_event(event_object);
                        } catch { }
                    } else {
                        /// 单击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        clickedTime = DateTime.Now;
                        mouseVerticalPosition = e.Y;
                        mouseHorizontalPosition = e.X;
                        try {
                            this.element.Text = "seefile";// ui.getTxtInfo();
                            JObject event_object = new JObject();
                            event_object.Add("type", "mouse");
                            event_object.Add("button", e.Button.ToString());
                            event_object.Add("clicks", 1);
                            event_object.Add("x", e.X);
                            event_object.Add("y", e.Y);
                            event_object.Add("element", ui.getElementInfoFromCursor());
                            event_object.Add("element_type", ui.getTypeFromCursor());
                            event_object.Add("window", ui.getWindowInfoFromCursor());
                            //event_object.Add("context", ui.getContext());
                            event_list.Add(event_object);
                            op_list.new_event(event_object);
                        } catch { }
                    }
                } else if (e.Button == MouseButtons.Right & e.Clicks == 1) { /// 右键按下
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        this.element.Text = "right";
                        JObject event_object = new JObject();
                        event_object.Add("type", "mouse");
                        event_object.Add("button", e.Button.ToString());
                        event_object.Add("clicks", 1);
                        event_object.Add("x", e.X);
                        event_object.Add("y", e.Y);
                        event_object.Add("element", ui.getElementInfoFromCursor());
                        event_object.Add("window", ui.getWindowInfoFromCursor());
                        //event_object.Add("context", ui.getContext());
                        event_list.Add(event_object);
                        op_list.new_event(event_object);
                    } catch { }
                }
            }
               
            
        }
        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e)
        {
            state.AppendText("键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            down_keys.Remove(e.KeyData.ToString());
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
            down_keys.Add(e.KeyData.ToString());
            // 记录
            JObject event_object = new JObject();
            event_object.Add("type", "keyboard");
            event_object.Add("keydata", e.KeyData.ToString());
            event_object.Add("keys", JArray.FromObject(down_keys));
            event_object.Add("window", ui.getWindowInfo(ui.focused_window));
            event_list.Add(event_object);
            op_list.new_event_keyboard(event_object);
        }

        private void traverse_button_Click(object sender, EventArgs e) {
            this.element.Text = ui.getAllText(AutomationElement.RootElement);
        }

        /// <summary>
        /// 根据时间戳生成新的log文件路径
        /// </summary>
        /// <returns></returns>
        private string gen_log_path(string type="event") {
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
            return dir + "log_" + timeStamp + "_" + type + ".json";
        }

        private void OnWindowOpened(object sender, AutomationEventArgs automationEventArgs) {
            try {
                var window = sender as AutomationElement;
                if (window != null) {
                    op_list.window_opened(window.Current.Name);
                }
                    
            } catch (ElementNotAvailableException) {
            }
        }

        static AutomationElement _lastWindow;
        private void OnFocusChanged(object sender, AutomationFocusChangedEventArgs e) {
            AutomationElement elementFocused = sender as AutomationElement;
            if (elementFocused == null) return;
            try {
                AutomationElement topLevelWindow = UIElement.GetParentWindow(elementFocused);
                if (topLevelWindow == null) return;
                if (topLevelWindow != _lastWindow) {
                    _lastWindow = topLevelWindow;
                    op_list.window_focus_changed(topLevelWindow.Current.Name);
                    ui.focused_window = topLevelWindow;
                } else {
                    //Console.WriteLine("Focused element: Type: '{0}', Name:'{1}'", elementFocused.Current.LocalizedControlType, elementFocused.Current.Name);
                }
            } catch (ElementNotAvailableException) {
            }
        }
    }
}
