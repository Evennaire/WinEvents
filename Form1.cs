<<<<<<< HEAD
<<<<<<< HEAD
﻿using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Security.Permissions;
using System.Threading;

namespace WinEvents
{
    public partial class Form1 : Form {

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        GlobalHook hook = null;
        UIElement ui = null;
        JsonWriter json = null;
        StreamWriter streamWriter = null;
        JArray event_list = null;

        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        OperationList op_list = null;

        JArray down_keys = new JArray();

        ShowEvent show = null;
        //判断左键
        double mouseVerticalPosition;
        double mouseHorizontalPosition;
        DateTime clickedTime;
        TimeSpan DOUBLECLICK_THRESHOLD = new TimeSpan(TimeSpan.TicksPerMillisecond * 500);// 500ms=0.5s


        Bluetooth bt = null;
        Form2 task_form = null;


        public Form1() {
            InitializeComponent();
            //NotifyIcon nicon = new NotifyIcon();
            //nicon.Icon = new Icon("icon.ico");
            //nicon.Visible = true;
        }

        private void Form1_Load(object sender, EventArgs e) {
            SetProcessDPIAware();

            //TopMost = true;
            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
            bluetooth_start.Enabled = true;
            bluetooth_stop.Enabled = false;

            initialize();

        }

        private void Form1_Paint(object sender, PaintEventArgs e) {
            bluetooth_label.Text = bt.status_info.ToString();
        }

        public void call_refresh() {
            if (bluetooth_label.InvokeRequired) { //判断当前线程是否和控件所属线程为同一线程
                bluetooth_label.Invoke(new Action(call_refresh));  //不为同一线程，则使用委托执行该方法本身
            } else {
                bluetooth_label.Text = bt.status_info.ToString();
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                this.Hide();
            } else {
                stop_all();
                this.Dispose();//清理正在使用的资源     `在这里插入代码片`
                Environment.Exit(0);//退出全部线程  
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }

        }

        public void stop_all() {
            if (btnUnInstall.Enabled == true && hook != null) {
                hook.Stop();
            }
            if (op_list != null) {
                op_list.thread.Abort();
            }
            if (bt != null) {
                bt.stop();
            }
        }

        private void initialize() {
            // 初始化钩子对象
            if (hook == null) {
                hook = new GlobalHook();
                hook.KeyDown += new KeyEventHandler(hook_KeyDown);
                hook.KeyPress += new KeyPressEventHandler(hook_KeyPress);
                hook.KeyUp += new KeyEventHandler(hook_KeyUp);
                hook.OnMouseActivity += new MyMouseEventHandler(hook_OnMouseActivity);
                hook.OnMouseUp += new MyMouseEventHandler(hook_MouseUp);
            }
            // 初始化UI工具
            if (ui == null) {
                ui = new UIElement();
            }

            if (bt == null) {
                bt = new Bluetooth(this);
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
                    op_list = new OperationList(ref event_list, op_json, op_sw);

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
        private void btnUnInstall_Click(object sender, EventArgs e) {
            if (btnUnInstall.Enabled == true) {
                hook.Stop();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;

                // 保存文件
                //json.WriteEndArray();
                event_list.WriteTo(json);
                json.Flush();
                streamWriter.Close();

                op_list.event_num = event_list.Count;

                /*
                op_list.Clear();
                op_list.op_list.WriteTo(op_json);
                op_json.Flush();
                op_sw.Close();
                */

            } else {
                MessageBox.Show("卸载钩子失败!");
            }
        }

        void fillLastBitOfTextInput()
        {
            JObject lastEvent = (JObject)event_list.Last;
            if(lastEvent != null) { 
                //System.Diagnostics.Debug.WriteLine(lastEvent["type"]);
                if(lastEvent["type"].ToString() == "keyboard")
                {
                    //System.Diagnostics.Debug.WriteLine(event_object);
                    JObject element_focused = new JObject();
                    ui.getFocusedElementInfo(element_focused);
                    //System.Diagnostics.Debug.WriteLine(element_focused);
                    //System.Diagnostics.Debug.WriteLine(temp);
                    //应该或许不用remove上一个操作
                    //event_list.Remove(event_list.Last());
                    lastEvent["timestamp_ms"] = get_timestamp_ms();
                    lastEvent["text_edited"]["text"] = element_focused["text"];
                    lastEvent["text_edited"]["original_text"] = element_focused["text"];
                    lastEvent["focused_element"]["text"] = element_focused["text"];
                    lastEvent["uncomplete"] = 0;
                    event_list.Add(lastEvent);

                    //TODO 插入一个新的textInput
                    //op_list.new_event_keyboard(event_list);
                }
            }
        }

        /// <summary>
        /// 鼠标事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                //fillLastBitOfTextInput();
                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键按下
                    if ((e.Y - mouseVerticalPosition == 0) && (e.X - mouseHorizontalPosition == 0) && (DateTime.Now - clickedTime < DOUBLECLICK_THRESHOLD)) {
                        /// 双击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 2" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        //event_list.Remove(event_list.Last());
                        //op_list.remove_last();
                        JObject event_object = new JObject();
                        event_list.Add(event_object);
                        double_click(event_object, e, get_timestamp_ms());
                        /*
                        Thread t = new Thread(new ThreadStart(() => double_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */

                    } else {
                        /// 单击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        clickedTime = DateTime.Now;
                        mouseVerticalPosition = e.Y;
                        mouseHorizontalPosition = e.X;
                        JObject event_object = new JObject();
                        event_list.Add(event_object);

                        left_click(event_object, e, get_timestamp_ms(), false);

                        /*
                        Thread t = new Thread(new ThreadStart(() => left_click(event_object, e, get_timestamp_ms(), false)));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                    }

                } 
                else if (e.Button == MouseButtons.Right & e.Clicks == 1) { /// 右键按下
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        JObject event_object = new JObject();
                        event_list.Add(event_object);

                        right_click(event_object, e, get_timestamp_ms());

                        /*
                        Thread t = new Thread(new ThreadStart(() => right_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                    } catch { }
                } 
                else if (e.Button == MouseButtons.Middle) {
                    //TODO 鼠标中键事件的记录
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        JObject event_object = new JObject();
                        event_list.Add(event_object);

                        middle_click(event_object, e, get_timestamp_ms());
                    } catch { }
                }
            }
        }


        void hook_MouseUp(object sender, MouseEventArgs e, int timestamp)
        {
            if (e.Button != MouseButtons.None)
            { /// 点击/滚轮（非移动事件）
                //fillLastBitOfTextInput();
                if (e.Button == MouseButtons.Left & e.Clicks == 1)
                { /// 左键抬起
                        /// 单击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks Up" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        clickedTime = DateTime.Now;
                        mouseVerticalPosition = e.Y;
                        mouseHorizontalPosition = e.X;
                        JObject event_object = new JObject();
                        event_list.Add(event_object);

                        left_click(event_object, e, get_timestamp_ms(), true);

                }
            }
        }

        /// <summary>
        /// 键盘按下
        /// </summary>
        void hook_KeyDown(object sender, KeyEventArgs e) {
            state.AppendText("键盘按下, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            bool contains = false;
            foreach (JToken key in down_keys) {
                if (key.ToString() == e.KeyData.ToString()) {
                    contains = true;
                    break;
                }
            }
            if (!contains) {
                down_keys.Add(e.KeyData.ToString());
            }
            
            JObject event_object = new JObject();
            //System.Diagnostics.Debug.WriteLine(event_list.Last);
            event_list.Add(event_object);
            key_input(event_object, e, get_timestamp_ms());               

            if(e.KeyValue != 27 && e.KeyValue != 8 && e.KeyValue != 9 && e.KeyValue != 91 && e.KeyValue != 92
               && !(e.KeyValue >= 160 && e.KeyValue <= 165) && e.KeyValue != 20 
               && !(e.KeyValue >= 112 && e.KeyValue <= 123) && !(e.KeyValue >= 37 && e.KeyValue <= 40) 
               && e.KeyValue != 44 && e.KeyValue != 145 && e.KeyValue != 19 && e.KeyValue != 46 && e.KeyValue != 35 
               && e.KeyValue != 34 && false) { 
                //让它这个不要因为ctrl c/v等触发textinput
                /*
                esc:27，tab:9，back:8，大写:20，shift:160 161，ctrl:162 163，win:91 92，alt:164 165，enter:13，f1-f12:112-123，上下左右:37 38 39 40，六个功能键:44 145 19 46  35 34
                 */
                // 记录
                //JObject event_object = new JObject();
                //System.Diagnostics.Debug.WriteLine(event_list.Last);
                //event_list.Add(event_object);
                //key_input(event_object, e, get_timestamp_ms());
            }
        }

        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e) {
            state.AppendText("键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            foreach (JToken key in down_keys) {
                if (key.ToString() == e.KeyData.ToString()) {
                    down_keys.Remove(key);
                    break;
                }
            }
        }
        /// <summary>
        /// 键盘输入
        /// </summary>
        void hook_KeyPress(object sender, KeyPressEventArgs e) {
            state.AppendText("键盘输入, " + e.KeyChar.ToString());
            state.AppendText(Environment.NewLine);
        }

        /// <summary>
        /// LeftClick事件处理
        /// </summary>
        private void left_click(JObject event_object, MouseEventArgs e, long timestamp, bool is_up) {
            event_object.Add("timestamp_ms", timestamp);
            if(is_up)
                event_object.Add("type", "mouse_up");
            else
                event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */

            event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //newEventEventHandler.BeginInvoke(event_list, null, null);
            //op_list.new_event(event_list);

        }

        /// <summary>
        /// RightClick事件处理
        /// </summary>
        private void right_click(JObject event_object, MouseEventArgs e, long timestamp) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */

            event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //op_list.new_event(event_list);
            //newEventEventHandler.BeginInvoke(event_list, null, null);
        }

        /// <summary>
        /// MiddleClick事件处理
        /// </summary>
        private void middle_click(JObject event_object, MouseEventArgs e, long timestamp)
        {
            //System.Diagnostics.Debug.WriteLine("执行middle click");

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            //TODO 需要额外记录些什么信息吗
            event_object.Add("delta", e.Delta);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (true) { //(ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            
            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (true) { //ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            
            //event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
        }
        
        /// <summary>
        /// 双击事件处理
        /// </summary>
        private void double_click(JObject event_object, MouseEventArgs e, long timestamp) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 2);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */
            event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //op_list.new_event(event_list);
            //newEventEventHandler.BeginInvoke(event_list, null, null);
        }


        /// <summary>
        /// keyboard事件处理
        /// </summary>
        private void key_input(object _event_object, object _e, long timestamp) {
            KeyEventArgs e = (KeyEventArgs)_e;
            JObject event_object = (JObject)_event_object;

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "keyboard");
            event_object.Add("keydata", e.KeyData.ToString());
            event_object.Add("keys", down_keys);
            event_object.Add("uncomplete", 1);

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            ui.getFocusedElementInfo(element_focused);
            //weinengzhengchanggognzuo
            /*
            if (ui.getFocusedElementInfo(element_focused) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }*/

            //JObject element_window = new JObject();
            //event_object.Add("window", element_window);
            //ui.getWindowInfo(ui.focused_window, element_window);
            /*
            if (ui.getWindowInfo(ui.focused_window, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfo(ui.focused_window, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }*/

            event_object.Add("context", ui.getContext());
            event_object.Add("text_edited", ui.getEditedText());
            event_object.Add("top_window", ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //newKeyboardEventEventHandler.BeginInvoke(event_list, null, null);
            //op_list.new_event_keyboard(event_list);
        }


        /// <summary>
        /// 根据时间戳生成新的log文件路径
        /// </summary>
        /// <returns></returns>
        private string gen_log_path(string type = "event") {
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

        public static long get_timestamp_ms() {
            var ts = DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0);
            long times = Convert.ToInt64(ts.TotalMilliseconds);
            return times;
        }

        private void button1_Click(object sender, EventArgs e) {
            show = new ShowEvent();

            //以后会加上
            /*if (op_list == null)
            {
                MessageBox.Show("没有可以复现的操作！");
                return;
            }*/

            
            JArray o = null;
            string jsonfile = "";

            /// 复现最新的json文件
            DateTime lastHigh = new DateTime(1900, 1, 1);
            foreach (string subdir in Directory.GetFiles("./log/")) {
                DirectoryInfo fi1 = new DirectoryInfo(subdir);
                DateTime created = fi1.LastWriteTime;
                if (subdir.EndsWith("_op.json") && subdir.CompareTo(jsonfile) > 0) {// created > lastHigh) {
                    jsonfile = subdir;
                    lastHigh = created;
                }
            }
            //Console.WriteLine(jsonfile);

            using (StreamReader file = File.OpenText(jsonfile)) {
                using (JsonTextReader reader = new JsonTextReader(file)) {
                     o = (JArray)JToken.ReadFrom(reader);
                }
            }

           JArray fail_list= show.showevent(o,ui);
           MessageBox.Show(fail_list.ToString(),"复现完成!以下是复现失败的操作");
           
        }

        private void bluetooth_start_Click(object sender, EventArgs e) {
            if (bluetooth_start.Enabled == true) {
                bluetooth_start.Enabled = false;
                bluetooth_stop.Enabled = true;
                bt.run();
            }
        }

        private void bluetooth_stop_Click(object sender, EventArgs e) {
            if (bluetooth_stop.Enabled == true) {
                bluetooth_stop.Enabled = false;
                bluetooth_start.Enabled = true;
                bt.stop();
            }
           
        }

        private void button_loop_Click(object sender, EventArgs e) {
            task_form = new Form2();
            task_form.run();

        }
    }
}
=======
﻿using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Security.Permissions;
using System.Threading;

namespace WinEvents
{
    public partial class Form1 : Form {

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        GlobalHook hook = null;
        UIElement ui = null;
        JsonWriter json = null;
        StreamWriter streamWriter = null;
        JArray event_list = null;

        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        OperationList op_list = null;

        JArray down_keys = new JArray();

        ShowEvent show = null;
        //判断左键
        double mouseVerticalPosition;
        double mouseHorizontalPosition;
        DateTime clickedTime;
        TimeSpan DOUBLECLICK_THRESHOLD = new TimeSpan(TimeSpan.TicksPerMillisecond * 500);// 500ms=0.5s


        WebSocket bt = null;
        Form2 task_form = null;


        public Form1() {
            InitializeComponent();
            //NotifyIcon nicon = new NotifyIcon();
            //nicon.Icon = new Icon("icon.ico");
            //nicon.Visible = true;
        }

        private void Form1_Load(object sender, EventArgs e) {
            SetProcessDPIAware();

            //TopMost = true;
            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
            bluetooth_start.Enabled = true;
            bluetooth_stop.Enabled = false;

            initialize();

        }

        private void Form1_Paint(object sender, PaintEventArgs e) {
            bluetooth_label.Text = bt.status_info.ToString();
        }

        public void call_refresh() {
            if (bluetooth_label.InvokeRequired) { //判断当前线程是否和控件所属线程为同一线程
                bluetooth_label.Invoke(new Action(call_refresh));  //不为同一线程，则使用委托执行该方法本身
            } else {
                bluetooth_label.Text = bt.status_info.ToString();
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                this.Hide();
            } else {
                stop_all();
                this.Dispose();//清理正在使用的资源     `在这里插入代码片`
                Environment.Exit(0);//退出全部线程  
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }

        }

        public void stop_all() {
            if (btnUnInstall.Enabled == true && hook != null) {
                hook.Stop();
            }
            if (op_list != null) {
                op_list.thread.Abort();
            }
            if (bt != null) {
                bt.stop();
            }
        }

        private void initialize() {
            // 初始化钩子对象
            if (hook == null) {
                hook = new GlobalHook();
                hook.KeyDown += new KeyEventHandler(hook_KeyDown);
                hook.KeyPress += new KeyPressEventHandler(hook_KeyPress);
                hook.KeyUp += new KeyEventHandler(hook_KeyUp);
                hook.OnMouseActivity += new MyMouseEventHandler(hook_OnMouseActivity);
            }
            // 初始化UI工具
            if (ui == null) {
                ui = new UIElement();
            }

            if (bt == null) {
                bt = new WebSocket(this);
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
                    op_list = new OperationList(ref event_list, op_json, op_sw);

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
        private void btnUnInstall_Click(object sender, EventArgs e) {
            if (btnUnInstall.Enabled == true) {
                hook.Stop();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;

                // 保存文件
                //json.WriteEndArray();
                event_list.WriteTo(json);
                json.Flush();
                streamWriter.Close();

                op_list.event_num = event_list.Count;

                /*
                op_list.Clear();
                op_list.op_list.WriteTo(op_json);
                op_json.Flush();
                op_sw.Close();
                */

            } else {
                MessageBox.Show("卸载钩子失败!");
            }
        }

        void fillLastBitOfTextInput()
        {
            JObject lastEvent = (JObject)event_list.Last;
            if(lastEvent != null) { 
                //System.Diagnostics.Debug.WriteLine(lastEvent["type"]);
                if(lastEvent["type"].ToString() == "keyboard")
                {
                    //System.Diagnostics.Debug.WriteLine(event_object);
                    JObject element_focused = new JObject();
                    ui.getFocusedElementInfo(element_focused);
                    //System.Diagnostics.Debug.WriteLine(element_focused);
                    //System.Diagnostics.Debug.WriteLine(temp);
                    //应该或许不用remove上一个操作
                    //event_list.Remove(event_list.Last());
                    lastEvent["timestamp_ms"] = get_timestamp_ms();
                    lastEvent["text_edited"]["text"] = element_focused["text"];
                    lastEvent["text_edited"]["original_text"] = element_focused["text"];
                    lastEvent["focused_element"]["text"] = element_focused["text"];
                    lastEvent["uncomplete"] = 0;
                    event_list.Add(lastEvent);

                    //TODO 插入一个新的textInput
                    //op_list.new_event_keyboard(event_list);
                }
            }
        }

        /// <summary>
        /// 鼠标事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                //fillLastBitOfTextInput();
                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键按下
                    if ((e.Y - mouseVerticalPosition == 0) && (e.X - mouseHorizontalPosition == 0) && (DateTime.Now - clickedTime < DOUBLECLICK_THRESHOLD)) {
                        /// 双击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 2" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        //event_list.Remove(event_list.Last());
                        //op_list.remove_last();
                        JObject event_object = new JObject();
                        event_list.Add(event_object);
                        double_click(event_object, e, get_timestamp_ms());
                        /*
                        Thread t = new Thread(new ThreadStart(() => double_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */

                    } else {
                        /// 单击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        clickedTime = DateTime.Now;
                        mouseVerticalPosition = e.Y;
                        mouseHorizontalPosition = e.X;
                        JObject event_object = new JObject();
                        event_list.Add(event_object);

                        left_click(event_object, e, get_timestamp_ms());

                        /*
                        Thread t = new Thread(new ThreadStart(() => left_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                    }

                } else if (e.Button == MouseButtons.Right & e.Clicks == 1) { /// 右键按下
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        JObject event_object = new JObject();
                        event_list.Add(event_object);

                        right_click(event_object, e, get_timestamp_ms());

                        /*
                        Thread t = new Thread(new ThreadStart(() => right_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                    } catch { }
                } else if (e.Button == MouseButtons.Middle) {
                    //TODO 鼠标中键事件的记录
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        JObject event_object = new JObject();
                        event_list.Add(event_object);

                        middle_click(event_object, e, get_timestamp_ms());
                    } catch { }
                }
            }
        }


        /// <summary>
        /// 键盘按下
        /// </summary>
        void hook_KeyDown(object sender, KeyEventArgs e) {
            state.AppendText("键盘按下, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            bool contains = false;
            foreach (JToken key in down_keys) {
                if (key.ToString() == e.KeyData.ToString()) {
                    contains = true;
                    break;
                }
            }
            if (!contains) {
                down_keys.Add(e.KeyData.ToString());
            }
            
            JObject event_object = new JObject();
            //System.Diagnostics.Debug.WriteLine(event_list.Last);
            event_list.Add(event_object);
            key_input(event_object, e, get_timestamp_ms());               

            if(e.KeyValue != 27 && e.KeyValue != 8 && e.KeyValue != 9 && e.KeyValue != 91 && e.KeyValue != 92
               && !(e.KeyValue >= 160 && e.KeyValue <= 165) && e.KeyValue != 20 
               && !(e.KeyValue >= 112 && e.KeyValue <= 123) && !(e.KeyValue >= 37 && e.KeyValue <= 40) 
               && e.KeyValue != 44 && e.KeyValue != 145 && e.KeyValue != 19 && e.KeyValue != 46 && e.KeyValue != 35 
               && e.KeyValue != 34 && false) { 
                //让它这个不要因为ctrl c/v等触发textinput
                /*
                esc:27，tab:9，back:8，大写:20，shift:160 161，ctrl:162 163，win:91 92，alt:164 165，enter:13，f1-f12:112-123，上下左右:37 38 39 40，六个功能键:44 145 19 46  35 34
                 */
                // 记录
                //JObject event_object = new JObject();
                //System.Diagnostics.Debug.WriteLine(event_list.Last);
                event_list.Add(event_object);
                key_input(event_object, e, get_timestamp_ms());
            }
        }

        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e) {
            state.AppendText("键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            foreach (JToken key in down_keys) {
                if (key.ToString() == e.KeyData.ToString()) {
                    down_keys.Remove(key);
                    break;
                }
            }
        }
        /// <summary>
        /// 键盘输入
        /// </summary>
        void hook_KeyPress(object sender, KeyPressEventArgs e) {
            state.AppendText("键盘输入, " + e.KeyChar.ToString());
            state.AppendText(Environment.NewLine);
        }

        /// <summary>
        /// LeftClick事件处理
        /// </summary>
        private void left_click(JObject event_object, MouseEventArgs e, long timestamp) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */

            event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //newEventEventHandler.BeginInvoke(event_list, null, null);
            //op_list.new_event(event_list);

        }

        /// <summary>
        /// RightClick事件处理
        /// </summary>
        private void right_click(JObject event_object, MouseEventArgs e, long timestamp) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */

            event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //op_list.new_event(event_list);
            //newEventEventHandler.BeginInvoke(event_list, null, null);
        }

        /// <summary>
        /// MiddleClick事件处理
        /// </summary>
        private void middle_click(JObject event_object, MouseEventArgs e, long timestamp)
        {
            //System.Diagnostics.Debug.WriteLine("执行middle click");

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            //TODO 需要额外记录些什么信息吗
            event_object.Add("delta", e.Delta);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (true) { //(ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            
            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (true) { //ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            
            //event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
        }
        
        /// <summary>
        /// 双击事件处理
        /// </summary>
        private void double_click(JObject event_object, MouseEventArgs e, long timestamp) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 2);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */
            event_object.Add("context", ui.getContext());
            event_object.Add("top_window",ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //op_list.new_event(event_list);
            //newEventEventHandler.BeginInvoke(event_list, null, null);
        }


        /// <summary>
        /// keyboard事件处理
        /// </summary>
        private void key_input(object _event_object, object _e, long timestamp) {
            KeyEventArgs e = (KeyEventArgs)_e;
            JObject event_object = (JObject)_event_object;

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "keyboard");
            event_object.Add("keydata", e.KeyData.ToString());
            event_object.Add("keys", down_keys);
            event_object.Add("uncomplete", 1);

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            ui.getFocusedElementInfo(element_focused);
            //weinengzhengchanggognzuo
            /*
            if (ui.getFocusedElementInfo(element_focused) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }*/

            //JObject element_window = new JObject();
            //event_object.Add("window", element_window);
            //ui.getWindowInfo(ui.focused_window, element_window);
            /*
            if (ui.getWindowInfo(ui.focused_window, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfo(ui.focused_window, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }*/

            event_object.Add("context", ui.getContext());
            event_object.Add("text_edited", ui.getEditedText());
            event_object.Add("top_window", ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //newKeyboardEventEventHandler.BeginInvoke(event_list, null, null);
            //op_list.new_event_keyboard(event_list);
        }


        /// <summary>
        /// 根据时间戳生成新的log文件路径
        /// </summary>
        /// <returns></returns>
        private string gen_log_path(string type = "event") {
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

        public static long get_timestamp_ms() {
            var ts = DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0);
            long times = Convert.ToInt64(ts.TotalMilliseconds);
            return times;
        }

        private void button1_Click(object sender, EventArgs e) {
            show = new ShowEvent();

            //以后会加上
            /*if (op_list == null)
            {
                MessageBox.Show("没有可以复现的操作！");
                return;
            }*/

            
            JArray o = null;
            string jsonfile = "";

            /// 复现最新的json文件
            DateTime lastHigh = new DateTime(1900, 1, 1);
            foreach (string subdir in Directory.GetFiles("./log/")) {
                DirectoryInfo fi1 = new DirectoryInfo(subdir);
                DateTime created = fi1.LastWriteTime;
                if (subdir.EndsWith("_op.json") && subdir.CompareTo(jsonfile) > 0) {// created > lastHigh) {
                    jsonfile = subdir;
                    lastHigh = created;
                }
            }
            //Console.WriteLine(jsonfile);

            using (StreamReader file = File.OpenText(jsonfile)) {
                using (JsonTextReader reader = new JsonTextReader(file)) {
                     o = (JArray)JToken.ReadFrom(reader);
                }
            }

           JArray fail_list= show.showevent(o,ui);
           MessageBox.Show(fail_list.ToString(),"复现完成!以下是复现失败的操作");
           
        }

        private void bluetooth_start_Click(object sender, EventArgs e) {
            if (bluetooth_start.Enabled == true) {
                bluetooth_start.Enabled = false;
                bluetooth_stop.Enabled = true;
                bt.run();
            }
        }

        private void bluetooth_stop_Click(object sender, EventArgs e) {
            if (bluetooth_stop.Enabled == true) {
                bluetooth_stop.Enabled = false;
                bluetooth_start.Enabled = true;
                bt.stop();
            }
           
        }

        private void button_loop_Click(object sender, EventArgs e) {
            task_form = new Form2();
            task_form.run();

        }
    }
}
>>>>>>> 1c9acd628a0c920fc0686e6216992c4709d90ff6
=======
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

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Security.Permissions;
using System.Threading;
using System.Runtime.InteropServices;

namespace WinEvents {
    public partial class Form1 : Form {

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        GlobalHook hook = null;
        UIElement ui = null;
        JsonWriter json = null;
        StreamWriter streamWriter = null;
        List<JObject> event_list = null;

        OperationList op_list = null;
        string log_dir = ".\\log\\";
        int buffer_len = 100; //每buffer_len个item清空一次
        int safe_len = 50; // 过safe_len个item后前面的不再改动
        public bool is_flush = false;

        JArray down_keys = new JArray();

        ShowEvent show = null;
        //判断左键
        double mouseVerticalPosition;
        double mouseHorizontalPosition;
        DateTime clickedTime;
        TimeSpan DOUBLECLICK_THRESHOLD = new TimeSpan(TimeSpan.TicksPerMillisecond * 500);// 500ms=0.5s

        //是否记录鼠标中键
        bool record_middle = false;

        String load_file_path = "undefined";

        Bluetooth bt = null;
        Form2 task_form = null;


        public Form1() {
            InitializeComponent();
            //NotifyIcon nicon = new NotifyIcon();
            //nicon.Icon = new Icon("icon.ico");
            //nicon.Visible = true;
            //this.Text = String.Empty;
            //this.ControlBox = false;

        }

        private void Form1_Load(object sender, EventArgs e) {
            SetProcessDPIAware();

            //TopMost = true;
            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
            bluetooth_start.Enabled = true;
            bluetooth_stop.Enabled = false;

            this.label_load_filename.Text = load_file_path.Split('\\').Last();
            initialize();

        }

        private void Form1_Paint(object sender, PaintEventArgs e) {
            bluetooth_label.Text = bt.status_info.ToString();
        }

        public void call_refresh() {
            if (bluetooth_label.InvokeRequired) { //判断当前线程是否和控件所属线程为同一线程
                bluetooth_label.Invoke(new Action(call_refresh));  //不为同一线程，则使用委托执行该方法本身
            } else {
                bluetooth_label.Text = bt.status_info.ToString();
            }
        }

        public void append_info(String info) {
            if (state.InvokeRequired) { //判断当前线程是否和控件所属线程为同一线程
                state.Invoke(new Action<String>(append_info), info);  //不为同一线程，则使用委托执行该方法本身
            } else {
                state.AppendText("info from other thread: " + info);
                state.AppendText(Environment.NewLine);
            }

        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) {
                e.Cancel = true;
                this.Hide();
            } else {
                stop_all();
                this.Dispose();//清理正在使用的资源     `在这里插入代码片`
                Environment.Exit(0);//退出全部线程  
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }

        }

        public void stop_all() {
            if (btnUnInstall.Enabled == true && hook != null) {
                hook.Stop();
            }
            if (op_list != null) {
                op_list.thread.Abort();
            }
            if (bt != null) {
                bt.stop();
            }
        }

        private void initialize() {
            // 初始化钩子对象
            if (hook == null) {
                hook = new GlobalHook();
                hook.KeyDown += new KeyEventHandler(hook_KeyDown);
                hook.KeyPress += new KeyPressEventHandler(hook_KeyPress);
                hook.KeyUp += new KeyEventHandler(hook_KeyUp);
                hook.OnMouseActivity += new MyMouseEventHandler(hook_OnMouseActivity);
                hook.OnMouseUp += new MyMouseEventHandler(hook_MouseUp);
            }
            // 初始化UI工具
            if (ui == null) {
                ui = new UIElement();
            }

            if (bt == null) {
                bt = new Bluetooth(this);
            }
            /// 记录文件
            if (!Directory.Exists(log_dir)) {
                Directory.CreateDirectory(log_dir);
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
                    String timestamp = get_timestamp_ms().ToString();
                    String event_file = log_dir + "log_" + timestamp + "_event.json";
                    String op_file = log_dir + "log_" + timestamp + "_op.json";
                    load_file_path = op_file;
                    this.label_load_filename.Text = load_file_path.Split('\\').Last();

                    streamWriter = File.CreateText(event_file);
                    json = new JsonTextWriter(streamWriter);
                    json.Formatting = Formatting.Indented;
                    json.WriteStartArray();
                    event_list = new List<JObject>();
                    /// 设置操作记录文件
                    op_list = new OperationList(this, ref event_list, op_file);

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
        private void btnUnInstall_Click(object sender, EventArgs e) {
            if (btnUnInstall.Enabled == true) {
                hook.Stop();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;

                // 保存文件
                for (int i = 0; i < event_list.Count; i++) {
                    event_list[i].WriteTo(json);
                    json.Flush();
                }
                json.WriteEndArray();
                //event_list.WriteTo(json);
                //json.Flush();
                streamWriter.Close();

                op_list.event_num = event_list.Count;

            } else {
                MessageBox.Show("卸载钩子失败!");
            }
        }


        void event_list_add(JObject event_obj) {
            event_list.Add(event_obj);

            /*
            if (event_list.Count > buffer_len + safe_len) {
                is_flush = true; // 加锁

                for (int i = 0; i < buffer_len; i++) {
                    event_list[i].WriteTo(json);
                    json.Flush();
                }
                List<JObject> rest = new List<JObject>();

                for (int i = buffer_len; i < event_list.Count; i++) {
                    rest.Add(event_list[i]);
                }
                event_list.Clear();
                event_list = rest;

                is_flush = false; // 解锁
            }
            */

        }

        /// <summary>
        /// 鼠标事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                //fillLastBitOfTextInput();
                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键按下
                    if ((e.Y - mouseVerticalPosition == 0) && (e.X - mouseHorizontalPosition == 0) && (DateTime.Now - clickedTime < DOUBLECLICK_THRESHOLD)) {
                        /// 双击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 2" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        //event_list.Remove(event_list.Last());
                        //op_list.remove_last();
                        JObject event_object = new JObject();
                        event_list_add(event_object);
                        double_click(event_object, e, get_timestamp_ms());
                        /*
                        Thread t = new Thread(new ThreadStart(() => double_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */

                    } else {
                        /// 单击事件
                        state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                        state.AppendText(Environment.NewLine);
                        clickedTime = DateTime.Now;
                        mouseVerticalPosition = e.Y;
                        mouseHorizontalPosition = e.X;
                        JObject event_object = new JObject();
                        event_list_add(event_object);

                        left_click(event_object, e, get_timestamp_ms(), false);

                        /*
                        Thread t = new Thread(new ThreadStart(() => left_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                    }

                } else if (e.Button == MouseButtons.Right & e.Clicks == 1) { /// 右键按下
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        JObject event_object = new JObject();
                        event_list_add(event_object);

                        right_click(event_object, e, get_timestamp_ms());

                        /*
                        Thread t = new Thread(new ThreadStart(() => right_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                    } catch { }
                } else if (e.Button == MouseButtons.Left & e.Clicks == -1) {
                    state.AppendText("BUTTON:" + e.Button + " Clicks: up" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                } else if (record_middle && e.Button == MouseButtons.Middle) {
                    //TODO 鼠标中键事件的记录
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        JObject event_object = new JObject();
                        event_list_add(event_object);

                        middle_click(event_object, e, get_timestamp_ms());
                    } catch { }
                }
            }
        }

        void hook_MouseUp(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                //fillLastBitOfTextInput();
                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键抬起
                                                                     /// 单击事件
                    state.AppendText("BUTTON:" + e.Button + " Clicks Up" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    clickedTime = DateTime.Now;
                    mouseVerticalPosition = e.Y;
                    mouseHorizontalPosition = e.X;
                    JObject event_object = new JObject();
                    event_list.Add(event_object);

                    left_click(event_object, e, get_timestamp_ms(), true);

                }
            }
        }


        /// <summary>
        /// 键盘按下
        /// </summary>
        void hook_KeyDown(object sender, KeyEventArgs e) {
            state.AppendText("键盘按下, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            bool contains = false;
            foreach (JToken key in down_keys) {
                if (key.ToString() == e.KeyData.ToString()) {
                    contains = true;
                    break;
                }
            }
            if (!contains) {
                down_keys.Add(e.KeyData.ToString());
            }

            JObject event_object = new JObject();
            event_list_add(event_object);
            key_input(event_object, e, get_timestamp_ms());

            if (e.KeyValue != 27 && e.KeyValue != 8 && e.KeyValue != 9 && e.KeyValue != 91 && e.KeyValue != 92
               && !(e.KeyValue >= 160 && e.KeyValue <= 165) && e.KeyValue != 20
               && !(e.KeyValue >= 112 && e.KeyValue <= 123) && !(e.KeyValue >= 37 && e.KeyValue <= 40)
               && e.KeyValue != 44 && e.KeyValue != 145 && e.KeyValue != 19 && e.KeyValue != 46 && e.KeyValue != 35
               && e.KeyValue != 34 && false) {
                //让它这个不要因为ctrl c/v等触发textinput
                /*
                esc:27，tab:9，back:8，大写:20，shift:160 161，ctrl:162 163，win:91 92，alt:164 165，enter:13，f1-f12:112-123，上下左右:37 38 39 40，六个功能键:44 145 19 46  35 34
                 */
                // 记录
                //JObject event_object = new JObject();
                //event_list_add(event_object);
                //key_input(event_object, e, get_timestamp_ms());
            }
        }

        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e) {
            state.AppendText("键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            foreach (JToken key in down_keys) {
                if (key.ToString() == e.KeyData.ToString()) {
                    down_keys.Remove(key);
                    break;
                }
            }
        }
        /// <summary>
        /// 键盘输入
        /// </summary>
        void hook_KeyPress(object sender, KeyPressEventArgs e) {
            state.AppendText("键盘输入, " + e.KeyChar.ToString());
            state.AppendText(Environment.NewLine);
        }

        /// <summary>
        /// LeftClick事件处理
        /// </summary>
        private void left_click(JObject event_object, MouseEventArgs e, long timestamp, bool is_up) {
            event_object.Add("timestamp_ms", timestamp);
            if (is_up)
                event_object.Add("type", "mouse_up");
            else
                event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */

            event_object.Add("context", ui.getContext());
            event_object.Add("top_window", ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;

        }

        /// <summary>
        /// RightClick事件处理
        /// </summary>
        private void right_click(JObject event_object, MouseEventArgs e, long timestamp) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */

            event_object.Add("context", ui.getContext());
            event_object.Add("top_window", ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
        }

        /// <summary>
        /// MiddleClick事件处理
        /// </summary>
        private void middle_click(JObject event_object, MouseEventArgs e, long timestamp) {
            //System.Diagnostics.Debug.WriteLine("执行middle click");

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            //TODO 需要额外记录些什么信息吗
            event_object.Add("delta", e.Delta);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (true) { //(ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }


            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (true) { //ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            //event_object.Add("context", ui.getContext());
            event_object.Add("top_window", ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
        }

        /// <summary>
        /// 双击事件处理
        /// </summary>
        private void double_click(JObject event_object, MouseEventArgs e, long timestamp) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 2);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            /*
            JObject element_window = new JObject();
            event_object.Add("window", element_window);
            if (ui.getWindowInfoFromCursor(e.X, e.Y, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfoFromCursor(e.X, e.Y, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            */
            event_object.Add("context", ui.getContext());
            event_object.Add("top_window", ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
        }


        /// <summary>
        /// keyboard事件处理
        /// </summary>
        private void key_input(object _event_object, object _e, long timestamp) {
            KeyEventArgs e = (KeyEventArgs)_e;
            JObject event_object = (JObject)_event_object;

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "keyboard");
            event_object.Add("keydata", e.KeyData.ToString());
            event_object.Add("keys", down_keys);
            event_object.Add("uncomplete", 1);

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            ui.getFocusedElementInfo(element_focused);
            //weinengzhengchanggognzuo
            /*
            if (ui.getFocusedElementInfo(element_focused) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }*/

            //JObject element_window = new JObject();
            //event_object.Add("window", element_window);
            //ui.getWindowInfo(ui.focused_window, element_window);
            /*
            if (ui.getWindowInfo(ui.focused_window, element_window) == false) {
                Thread t1 = new Thread(new ThreadStart(() => ui.getWindowInfo(ui.focused_window, element_window)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }*/

            event_object.Add("context", ui.getContext());
            event_object.Add("text_edited", ui.getEditedText());
            event_object.Add("top_window", ui.get_top_window());
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
        }


        public static long get_timestamp_ms() {
            var ts = DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0);
            long times = Convert.ToInt64(ts.TotalMilliseconds);
            return times;
        }

        private void button1_Click(object sender, EventArgs e) {
            show = new ShowEvent();

            //以后会加上
            /*if (op_list == null)
            {
                MessageBox.Show("没有可以复现的操作！");
                return;
            }*/

            JArray o = null;
            string jsonfile = load_file_path;
            if (load_file_path == "") {
                MessageBox.Show("未选择文件!", "错误");
                return;
            }

            /*
            /// 复现最新的json文件
            DateTime lastHigh = new DateTime(1900, 1, 1);
            foreach (string subdir in Directory.GetFiles("./log/")) {
                DirectoryInfo fi1 = new DirectoryInfo(subdir);
                DateTime created = fi1.LastWriteTime;
                if (subdir.EndsWith("_op.json") && subdir.CompareTo(jsonfile) > 0) {// created > lastHigh) {
                    jsonfile = subdir;
                    lastHigh = created;
                }
            }
            */
            //Console.WriteLine(jsonfile);

            using (StreamReader file = File.OpenText(jsonfile)) {
                using (JsonTextReader reader = new JsonTextReader(file)) {
                    o = (JArray)JToken.ReadFrom(reader);
                }
            }

            JArray fail_list = show.showevent(o, ui);
            MessageBox.Show(fail_list.ToString(), "复现完成!以下是复现失败的操作");

        }

        private void bluetooth_start_Click(object sender, EventArgs e) {
            if (bluetooth_start.Enabled == true) {
                bluetooth_start.Enabled = false;
                bluetooth_stop.Enabled = true;
                bt.run();
            }
        }

        private void bluetooth_stop_Click(object sender, EventArgs e) {
            if (bluetooth_stop.Enabled == true) {
                bluetooth_stop.Enabled = false;
                bluetooth_start.Enabled = true;
                bt.stop();
            }
        }

        private void button_loop_Click(object sender, EventArgs e) {
            if (load_file_path == "") {
                MessageBox.Show("未选择文件!", "错误");
                return;
            }
            task_form = new Form2();
            task_form.run(load_file_path);

        }

        private void 记录鼠标中键ToolStripMenuItem_Click(object sender, EventArgs e) {
            this.记录鼠标中键ToolStripMenuItem.Checked = !this.记录鼠标中键ToolStripMenuItem.Checked;
            record_middle = !record_middle;
            ((ToolStripMenuItem)sender).DropDown.AutoClose = false;
        }

        private void 加载记录文件ToolStripMenuItem_Click(object sender, EventArgs e) {
            choose_file();
        }

        private void button_load_Click(object sender, EventArgs e) {
            choose_file();
        }

        private void choose_file() {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Multiselect = true;      //该值确定是否可以选择多个文件
            dialog.Title = "请选择要加载的log文件";     //弹窗的标题
            dialog.InitialDirectory = ".\\log";       //默认打开的文件夹的位置
            dialog.Filter = "log文件(*.json)|*.json";       //筛选文件
            dialog.ShowHelp = true;     //是否显示“帮助”按钮

            if (dialog.ShowDialog() == DialogResult.OK) {
                load_file_path = dialog.FileName;
                this.label_load_filename.Text = load_file_path.Split('\\').Last();
                Console.WriteLine("Load " + load_file_path);
            }
        }

        private void button_openfile_Click(object sender, EventArgs e) {
            System.Diagnostics.Process.Start(load_file_path);
        }
    }
}
>>>>>>> f01fb21b9fc6f506b115cb2b32c4a5fcc81668fa
