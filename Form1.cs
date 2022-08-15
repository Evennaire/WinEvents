using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Security.Permissions;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Diagnostics;

namespace WinEvents
{
    public partial class Form1 : Form
    {

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        GlobalHook hook = null;
        UIElement ui = null;
        JsonWriter json = null;
        StreamWriter streamWriter = null;
        List<JObject> event_list = null;

        JsonWriter ui_json = null;
        StreamWriter ui_streamWriter = null;
        public List<JObject> ui_list = null;

        OperationList op_list = null;
        int buffer_len = 100; //每buffer_len个item清空一次
        int safe_len = 50; // 过safe_len个item后前面的不再改动
        public bool is_flush = false;

        int event_idx = 0;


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
        String uitree_path = "undefined";

        Bluetooth bt = null;
        Form2 task_form = null;

        //string last_frame = null;
        AutomationElement element_for_textedit;
        JArray autoid_for_textedit;


        public Form1()
        {
            InitializeComponent();
            //NotifyIcon nicon = new NotifyIcon();
            //nicon.Icon = new Icon("icon.ico");
            //nicon.Visible = true;
            //this.Text = String.Empty;
            //this.ControlBox = false;

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            SetProcessDPIAware();

            //TopMost = true;
            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
            bluetooth_start.Enabled = true;
            bluetooth_stop.Enabled = false;
            this.AutoScaleMode = AutoScaleMode.Dpi;


            this.label_load_filename.Text = load_file_path.Split('\\').Last();
            initialize();

        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            bluetooth_label.Text = bt.status_info.ToString();
        }

        public void call_refresh()
        {
            if (bluetooth_label.InvokeRequired)
            { //判断当前线程是否和控件所属线程为同一线程
                bluetooth_label.Invoke(new Action(call_refresh));  //不为同一线程，则使用委托执行该方法本身
            }
            else
            {
                bluetooth_label.Text = bt.status_info.ToString();
            }
        }

        public void append_info(String info)
        {
            if (state.InvokeRequired)
            { //判断当前线程是否和控件所属线程为同一线程
                state.Invoke(new Action<String>(append_info), info);  //不为同一线程，则使用委托执行该方法本身
            }
            else
            {
                state.AppendText("info from other thread: " + info);
                state.AppendText(Environment.NewLine);
            }

        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
            }
            else
            {
                stop_all();
                this.Dispose();//清理正在使用的资源     `在这里插入代码片`
                Environment.Exit(0);//退出全部线程  
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }

        }

        public void stop_all()
        {
            if (btnUnInstall.Enabled == true && hook != null)
            {
                hook.Stop();
            }
            if (op_list != null)
            {
                op_list.thread.Abort();
            }
            if (bt != null)
            {
                bt.stop();
            }
        }

        private void initialize()
        {
            // 初始化钩子对象
            if (hook == null)
            {
                hook = new GlobalHook();
                hook.KeyDown += new KeyEventHandler(hook_KeyDown);
                hook.KeyPress += new KeyPressEventHandler(hook_KeyPress);
                hook.KeyUp += new KeyEventHandler(hook_KeyUp);
                hook.OnMouseActivity += new MyMouseEventHandler(hook_OnMouseActivity);
                hook.OnMouseUp += new MyMouseEventHandler(hook_MouseUp);
                
            }
            // 初始化UI工具
            if (ui == null)
            {
                ui = new UIElement();
            }

            if (bt == null)
            {
                bt = new Bluetooth(this);
            }
            /// 记录文件
            if (!Directory.Exists(Global.log_dir))
            {
                Directory.CreateDirectory(Global.log_dir);
            }
        }



        /// <summary>
        /// 安装钩子，开始记录
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void btnInstallHook_Click(object sender, EventArgs e)
        {
            if (btnInstallHook.Enabled == true)
            {
                bool r = hook.Start();
                if (r)
                {
                    btnInstallHook.Enabled = false;
                    btnUnInstall.Enabled = true;
                    /// 设置记录文件
                    String timestamp = get_timestamp_ms().ToString();
                    String event_file = Global.log_dir + "log_" + timestamp + "_event.json";
                    String op_file = Global.log_dir + "log_" + timestamp + "_op.json";
                    String uitree_file = Global.log_dir + "log_" + timestamp + "_uitree.json";
                    load_file_path = op_file;
                    uitree_path = uitree_file;
                    this.label_load_filename.Text = load_file_path.Split('\\').Last();

                    /// 设置event记录文件
                    
                    streamWriter = File.CreateText(event_file);
                    json = new JsonTextWriter(streamWriter);
                    json.Formatting = Formatting.Indented;
                    json.WriteStartArray();
                    event_list = new List<JObject>();

                    /// 设置uitree记录文件
                    ui_streamWriter = File.CreateText(uitree_file);
                    ui_json = new JsonTextWriter(ui_streamWriter);
                    ui_json.Formatting = Formatting.Indented;
                    ui_list = new List<JObject>();

                    op_list = new OperationList(this, ref event_list, op_file);

                    //Automation.AddStructureChangedEventHandler(AutomationElement.RootElement, TreeScope.Children, OnStructureChanged);

                }
                else
                {
                    MessageBox.Show("安装钩子失败!");
                }
            }
        }
        
        /*
        private void OnStructureChanged(object sender, StructureChangedEventArgs e) {

            
            if (sender != null) {
                Console.WriteLine("============= changed" + e.ToString());
                try {
                    UIElement ui = new UIElement();
                    ui.highlight((AutomationElement)sender, "blue");
                    Console.WriteLine(((AutomationElement)sender).Current.Name);
                } catch {
                    Console.WriteLine("not avai");
                }
                
            }
            //throw new NotImplementedException();
        }
        */

        /// <summary>
        /// 卸载钩子，停止记录
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void btnUnInstall_Click(object sender, EventArgs e)
        {
            if (btnUnInstall.Enabled == true)
            {
                progressBar_save.Visible = true;
                progressBar_save.Maximum = 100;
                progressBar_save.Step = 1;
                progressBar_save.Value = 20;
                


                hook.Stop();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;

                // 保存文件
                for (int i = 0; i < event_list.Count; i++)
                {
                    event_list[i].WriteTo(json);
                    json.Flush();
                }
                json.WriteEndArray();
                //event_list.WriteTo(json);
                json.Flush();
                streamWriter.Close();

                progressBar_save.Value = 50;

                // 记录UI树
                //JObject uitree_end = UIElement.DumpUIATree(System.Windows.Automation.AutomationElement.RootElement);
                //ui_list.Add(uitree_end);
                ui_json.WriteStartArray();
                for (int i = 0; i < ui_list.Count; i++) {
                    ui_list[i].WriteTo(ui_json);
                    ui_json.Flush();
                }
                ui_json.WriteEndArray();
                ui_json.Flush();
                ui_streamWriter.Close();




                progressBar_save.Value = 100;
                op_list.event_num = event_list.Count;

                progressBar_save.Value = 0;
                progressBar_save.Visible = false;

                //last_frame = null;
                event_idx = 0;


            }
            else
            {
                MessageBox.Show("卸载钩子失败!");
            }
        }


        // leftclick, rightclick, doubleclick, middleclick, key
        void event_list_add(JObject event_obj)
        {
            event_obj.Add("event_index", event_idx++);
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
        void hook_OnRetActivity(object sender, EventArgs e, int timestamp) {
            Console.WriteLine("!!!!!!!!!!!!!hook_OnRetActivity");
        }

        /// <summary>
        /// 鼠标事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e, int timestamp)
        {
            if (e.Button != MouseButtons.None)
            { /// 点击/滚轮（非移动事件）
                //fillLastBitOfTextInput();
                if (e.Button == MouseButtons.Left & e.Clicks == 1)
                { /// 左键按下
                    if ((e.Y - mouseVerticalPosition == 0) && (e.X - mouseHorizontalPosition == 0) && (DateTime.Now - clickedTime < DOUBLECLICK_THRESHOLD))
                    {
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

                    }
                    else
                    {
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

                }
                else if (e.Button == MouseButtons.Right & e.Clicks == 1)
                { /// 右键按下
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try
                    {
                        JObject event_object = new JObject();
                        event_list_add(event_object);
                        right_click(event_object, e, get_timestamp_ms());

                        /*
                        Thread t = new Thread(new ThreadStart(() => right_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                    }
                    catch { }
                }
                else if (e.Button == MouseButtons.Left & e.Clicks == -1)
                {
                    state.AppendText("BUTTON:" + e.Button + " Clicks: up" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                }
                else if (record_middle && e.Button == MouseButtons.Middle)
                {
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try
                    {
                        JObject event_object = new JObject();
                        event_list_add(event_object);
                        middle_click(event_object, e, get_timestamp_ms());
                    }
                    catch { }
                }
            }
        }

        int abs(int a)
        {
            return a >= 0 ? a : -a;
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

                    try{
                        int distance = 10;//允许click按下和抬起间的差距 不被识别成拖拽的最小距离
                        JToken last = event_list.Last();
                        while (last != null && last["type"].ToString() != "mouse")
                        {
                            last = last.Previous;
                        }
                        if (last != null && !(abs(e.X - (int)last["x"]) < distance && (e.Y - (int)last["y"]) < distance))
                        {
                            JObject event_object = new JObject();
                            event_list_add(event_object);
                            left_click(event_object, e, get_timestamp_ms(), true);
                        }
                    }
                    catch
                    {
                        System.Diagnostics.Debug.WriteLine("在event list中识别插入mouseup事件错误");
                    }
                }
            }
        }


        /// <summary>
        /// 键盘按下
        /// </summary>
        void hook_KeyDown(object sender, KeyEventArgs e)
        {
            state.AppendText("键盘按下, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            bool contains = false;
            foreach (JToken key in down_keys)
            {
                if (key.ToString() == e.KeyData.ToString())
                {
                    contains = true;
                    break;
                }
            }
            if (!contains)
            {
                down_keys.Add(e.KeyData.ToString());
            }

            JObject event_object = new JObject();
            event_list_add(event_object);
            key_input(event_object, e, get_timestamp_ms());

            if (e.KeyValue != 27 && e.KeyValue != 8 && e.KeyValue != 9 && e.KeyValue != 91 && e.KeyValue != 92
               && !(e.KeyValue >= 160 && e.KeyValue <= 165) && e.KeyValue != 20
               && !(e.KeyValue >= 112 && e.KeyValue <= 123) && !(e.KeyValue >= 37 && e.KeyValue <= 40)
               && e.KeyValue != 44 && e.KeyValue != 145 && e.KeyValue != 19 && e.KeyValue != 46 && e.KeyValue != 35
               && e.KeyValue != 34 && false)
            {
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
        void hook_KeyUp(object sender, KeyEventArgs e)
        {
            state.AppendText("键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            foreach (JToken key in down_keys)
            {
                if (key.ToString() == e.KeyData.ToString())
                {
                    down_keys.Remove(key);
                    break;
                }
            }
        }
        /// <summary>
        /// 键盘输入
        /// </summary>
        void hook_KeyPress(object sender, KeyPressEventArgs e)
        {
            state.AppendText("键盘输入, " + e.KeyChar.ToString());
            state.AppendText(Environment.NewLine);
        }

        /// <summary>
        /// LeftClick事件处理
        /// </summary>
        private void left_click(JObject event_object, MouseEventArgs e, long timestamp, bool is_up)
        {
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
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false)
            {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false)
            {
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
            AutomationElement topwindow = ui.top_window_test();
            IntPtr handle = ui.get_handle();
            JArray autoids = new JArray();
            string process_name = "";
            string title = "";
            string path = "";
            if (topwindow != null) {
                    autoids = ui.getAutoIds(topwindow);
                    
                    Process p = Process.GetProcessById(topwindow.Current.ProcessId);
                    process_name = p.ProcessName;
                    title = p.MainWindowTitle;
                    path = p.MainModule.FileName;
                    //uitree = DumpUIATree(top_window);
                }
            JObject top_window_info = new JObject();
            top_window_info.Add("autoids",autoids);
            top_window_info.Add("handle",handle.ToInt64());
            top_window_info.Add("process_name", process_name);
            top_window_info.Add("title", title);
            top_window_info.Add("path", path);
            top_window_info.Add("changed","false");

            event_object.Add("top_window", top_window_info);
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;

            if (!is_up) {
                /*
                string this_frame = UITree.capture_screen(event_object.Value<int>("event_index"));
                if (last_frame != null) {
                    UITree.compare_screen(last_frame, this_frame, event_object.Value<int>("event_index").ToString());
                }
                last_frame = this_frame;
                */

                UIElement.record_uitree(ui_list, event_object.Value<int>("event_index"), topwindow);
            }
        }

        /// <summary>
        /// RightClick事件处理
        /// </summary>
        private void right_click(JObject event_object, MouseEventArgs e, long timestamp)
        {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false)
            {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false)
            {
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
            AutomationElement topwindow = ui.top_window_test();
            IntPtr handle = ui.get_handle();
            JArray autoids = new JArray();
            string process_name = "";
            string title = "";
            string path = "";
            if (topwindow != null) {
                    autoids = ui.getAutoIds(topwindow);
                    
                    Process p = Process.GetProcessById(topwindow.Current.ProcessId);
                    process_name = p.ProcessName;
                    title = p.MainWindowTitle;
                    path = p.MainModule.FileName;
                    //uitree = DumpUIATree(top_window);
                }
            JObject top_window_info = new JObject();
            top_window_info.Add("autoids",autoids);
            top_window_info.Add("handle",handle.ToInt64());
            top_window_info.Add("process_name", process_name);
            top_window_info.Add("title", title);
            top_window_info.Add("path", path);
            top_window_info.Add("changed","false");

            event_object.Add("top_window", top_window_info);
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            UIElement.record_uitree(ui_list, event_object.Value<int>("event_index"), topwindow);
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
            if (true)
            { //(ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }


            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (true)
            { //ui.getFocusedElementInfo(element_focused) == false) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getFocusedElementInfo(element_focused, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            //event_object.Add("context", ui.getContext());
            AutomationElement topwindow = ui.top_window_test();
            IntPtr handle = ui.get_handle();
            JArray autoids = new JArray();
            string process_name = "";
            string title = "";
            string path = "";
            if (topwindow != null) {
                    autoids = ui.getAutoIds(topwindow);
                    
                    Process p = Process.GetProcessById(topwindow.Current.ProcessId);
                    process_name = p.ProcessName;
                    title = p.MainWindowTitle;
                    path = p.MainModule.FileName;
                    //uitree = DumpUIATree(top_window);
                }
            JObject top_window_info = new JObject();
            top_window_info.Add("autoids",autoids);
            top_window_info.Add("handle",handle.ToInt64());
            top_window_info.Add("process_name", process_name);
            top_window_info.Add("title", title);
            top_window_info.Add("path", path);
            top_window_info.Add("changed","false");

            event_object.Add("top_window", top_window_info);
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //UIElement.record_uitree(ui_list, event_object.Value<int>("event_index"), topwindow);
        }

        /// <summary>
        /// 双击事件处理
        /// </summary>
        private void double_click(JObject event_object, MouseEventArgs e, long timestamp)
        {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 2);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == false)
            {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => ui.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, true)));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (ui.getFocusedElementInfo(element_focused) == false)
            {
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
            AutomationElement topwindow = ui.top_window_test();
            IntPtr handle = ui.get_handle();
            JArray autoids = new JArray();
            string process_name = "";
            string title = "";
            string path = "";
            if (topwindow != null) {
                    autoids = ui.getAutoIds(topwindow);
                    
                    Process p = Process.GetProcessById(topwindow.Current.ProcessId);
                    process_name = p.ProcessName;
                    title = p.MainWindowTitle;
                    path = p.MainModule.FileName;
                    //uitree = DumpUIATree(top_window);
                }
            JObject top_window_info = new JObject();
            top_window_info.Add("autoids",autoids);
            top_window_info.Add("handle",handle.ToInt64());
            top_window_info.Add("process_name", process_name);
            top_window_info.Add("title", title);
            top_window_info.Add("path", path);
            top_window_info.Add("changed","false");

            event_object.Add("top_window", top_window_info);
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            /// 双击时不记录，因为上一个单击事件已经记录了
            //UIElement.record_uitree(ui_list, event_object.Value<int>("event_index"), topwindow);
        }


        /// <summary>
        /// keyboard事件处理
        /// </summary>
        private void key_input(object _event_object, object _e, long timestamp)
        {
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
            event_object.Add("context", ui.getContext());
            JObject text_edited = ui.getEditedText();
            Stopwatch watch = new Stopwatch();
            watch.Start();
            if (text_edited != null && (bool)text_edited["is_excel_edit"])
            {
                //记录下当前的坐标同时获取该坐标的text
                int num = event_list.Count;
                for(int i = num - 2; i >= 0; i--)
                {
                    JObject t = event_list[i];
                    //System.Diagnostics.Debug.WriteLine(t.ToString());
                    // 获取之前点击进入编辑状态的单元格,存在bug：如果未双击进入编辑状态？目前中断
                    JArray element_autoids = null;
                    
                    if (t["element"] != null && t["element"]["autoids"][0]["controltype"].ToString()== "ControlType.DataItem" && t["element"]["autoids"][1]["autoid"].ToString() == "Grid") {
                        element_autoids = (JArray)t["element"]["autoids"];
                    }
                    if (t["focused_element"] != null && t["focused_element"]["autoids"][0]["controltype"].ToString() == "ControlType.DataItem" && t["focused_element"]["autoids"][1]["autoid"].ToString() == "Grid") {
                        element_autoids = (JArray)t["focused_element"]["autoids"];
                    }
                    if (element_autoids != null) {
                        Stopwatch watch1 = new Stopwatch();
                        watch1.Start();
                        text_edited.Add("autoids", element_autoids);
                        if(element_autoids != autoid_for_textedit) { 
                            autoid_for_textedit = element_autoids;
                            element_for_textedit = TryFindElementByAutoIds(autoid_for_textedit);
                        }
                        watch1.Stop();
                        string text = ui.isText(element_for_textedit);
                        
                        TimeSpan ts1 = watch1.Elapsed; //获取当前测量得出的总运行时间。
                        double exe1 = ts1.TotalMilliseconds;//毫秒
                        System.Diagnostics.Debug.WriteLine("iTryFindElementByAutoIds时间：" + exe1.ToString());
                        if (text != null)
                            text_edited.Add("text", text);
                        text_edited.Add("original_text", "");
                        break;
                    }
                }
            }
            watch.Stop();
            TimeSpan ts = watch.Elapsed; //获取当前测量得出的总运行时间。
            double exe = ts.TotalMilliseconds;//毫秒
            System.Diagnostics.Debug.WriteLine("excel textedit时间：" + exe.ToString());
            event_object.Add("text_edited", text_edited);
            AutomationElement topwindow = ui.top_window_test();
            IntPtr handle = ui.get_handle();
            JArray autoids = new JArray();
            string process_name = "";
            string title = "";
            string path = "";
            if (topwindow != null) {
                    autoids = ui.getAutoIds(topwindow);
                    
                    Process p = Process.GetProcessById(topwindow.Current.ProcessId);
                    process_name = p.ProcessName;
                    title = p.MainWindowTitle;
                    path = p.MainModule.FileName;
                    //uitree = DumpUIATree(top_window);
                }
            JObject top_window_info = new JObject();
            top_window_info.Add("autoids",autoids);
            top_window_info.Add("handle",handle.ToInt64());
            top_window_info.Add("process_name", process_name);
            top_window_info.Add("title", title);
            top_window_info.Add("path", path);
            top_window_info.Add("changed","false");

            event_object.Add("top_window", top_window_info);
            event_object.Add("clipboard", ui.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            //UIElement.record_uitree(ui_list, event_object.Value<int>("event_index"), topwindow, iskeyboard:true);
        }

        ///通过autoids查找目标元素
        public AutomationElement TryFindElementByAutoIds(JArray autoids, UIElement ui = null)
        {
            AutomationElement x = AutomationElement.RootElement;
            int max_len = 5;
            bool is_root = true;
            for (int i = autoids.Count() - 1; i >= 0; i--)
            {
                if (i < autoids.Count() - 1)
                {
                    max_len = 1;
                    is_root = false;
                }
                JObject element = (JObject)autoids[i];
                //找同时符合name、autoid、classname的
                AutomationElement y = null;
                Task findall = Task.Run(() => {
                    y = FindTreeViewDescendants(x, 1, element["name"].ToString(), element["autoid"].ToString(), element["classname"].ToString(), max_len, is_root);
                });
                TimeSpan ts = TimeSpan.FromMilliseconds(3000);
                if (findall.Wait(ts) == true && y != null)
                {
                    x = y;
                    continue;
                }
                //如果前几级元素没找到，继续找下一级
                //如果最后一级元素没有找到，就视作查找失败
                //v,if(i==0)
                x = null;
                break;
            }
            return x;
        }
        private AutomationElement FindTreeViewDescendants(AutomationElement rootElement, int treeviewIndex, string target_name, string target_autoid, string target_classname, int max_depth, bool is_root = false)
        {
            if (rootElement == null)
                return null;
            //三个条件都为空时
            if (target_name == "" && target_autoid == "" && target_classname == "")
                return null;
            //Console.WriteLine(treeviewIndex + " " + rootElement.Current.Name);
            if (is_root)
            {
                try
                {
                    bool flag = true;
                    if (target_name != "")
                    {
                        if (target_name != rootElement.Current.Name)
                        {
                            flag = false;
                        }
                    }
                    if (target_autoid != "")
                    {
                        if (target_autoid != rootElement.Current.AutomationId)
                        {
                            flag = false;
                        }
                    }
                    if (target_classname != "")
                    {
                        if (target_classname != rootElement.Current.ClassName)
                        {
                            flag = false;
                        }
                    }
                    if (flag)
                        return rootElement;

                }
                catch { }
            }


            if (treeviewIndex > max_depth)
            { // 规定最大查找深度
                return null;
            }

            AutomationElement elementNode = TreeWalker.ControlViewWalker.GetFirstChild(rootElement);

            while (elementNode != null)
            {
                try
                {
                    //Console.WriteLine(treeviewIndex + " " + elementNode.Current.Name);
                    bool flag = true;
                    if (target_name != "")
                    {
                        if (target_name != elementNode.Current.Name)
                        {
                            flag = false;
                        }
                    }
                    /*
                    if(target_autoid != ""){
                         if (target_autoid != elementNode.Current.AutomationId) {
                               flag = false;
                         }
                    }
                    */
                    if (target_classname != "")
                    {
                        if (target_classname != elementNode.Current.ClassName)
                        {
                            flag = false;
                        }
                    }
                    if (flag)
                        return elementNode;

                }
                catch { }

                var res = FindTreeViewDescendants(elementNode, treeviewIndex + 1, target_name, target_autoid, target_classname, max_depth);
                if (res != null)
                {
                    return res;
                }
                elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);

            }
            return null;
        }


        public static long get_timestamp_ms()
        {
            var ts = DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0);
            long times = Convert.ToInt64(ts.TotalMilliseconds);
            return times;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            show = new ShowEvent();

            //以后会加上
            /*if (op_list == null)
            {
                MessageBox.Show("没有可以复现的操作！");
                return;
            }*/

            JArray o = null;
            string jsonfile = load_file_path;
            if (load_file_path == "undefined")
            {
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

            using (StreamReader file = File.OpenText(jsonfile))
            {
                using (JsonTextReader reader = new JsonTextReader(file))
                {
                    o = (JArray)JToken.ReadFrom(reader);
                }
            }

            JArray fail_list = show.showevent(o);
            MessageBox.Show(fail_list.ToString(), "复现完成!以下是复现失败的操作");

        }

        private void bluetooth_start_Click(object sender, EventArgs e)
        {
            if (bluetooth_start.Enabled == true)
            {
                bluetooth_start.Enabled = false;
                bluetooth_stop.Enabled = true;
                bt.run();
            }
        }

        private void bluetooth_stop_Click(object sender, EventArgs e)
        {
            if (bluetooth_stop.Enabled == true)
            {
                bluetooth_stop.Enabled = false;
                bluetooth_start.Enabled = true;
                bt.stop();
            }
        }

        public void button_loop_Click(object sender, EventArgs e)
        {
            if (load_file_path == "undefined")
            {
                MessageBox.Show("未选择文件!", "错误");
                return;
            }
            task_form = new Form2();
            task_form.run(load_file_path, uitree_path);

        }

        private void 记录鼠标中键ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.记录鼠标中键ToolStripMenuItem.Checked = !this.记录鼠标中键ToolStripMenuItem.Checked;
            record_middle = !record_middle;
            ((ToolStripMenuItem)sender).DropDown.AutoClose = false;
        }

        private void 加载记录文件ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            choose_file();
        }

        private void button_load_Click(object sender, EventArgs e)
        {
            choose_file();
        }

        private void choose_file()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Multiselect = true;      //该值确定是否可以选择多个文件
            dialog.Title = "请选择要加载的log文件";     //弹窗的标题
            dialog.InitialDirectory = ".\\log";       //默认打开的文件夹的位置
            dialog.Filter = "log文件(*.json)|*.json";       //筛选文件
            dialog.ShowHelp = true;     //是否显示“帮助”按钮

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                load_file_path = dialog.FileName;
                this.label_load_filename.Text = load_file_path.Split('\\').Last();
                uitree_path = load_file_path.Replace("_op", "_uitree");
                Console.WriteLine("Load " + load_file_path);
                
            }
        }

        private void button_openfile_Click(object sender, EventArgs e)
        {
            if (load_file_path == "undefined") {
                MessageBox.Show("未选择文件!", "错误");
                return;
            }
            System.Diagnostics.Process.Start(load_file_path);
        }
    }
}
