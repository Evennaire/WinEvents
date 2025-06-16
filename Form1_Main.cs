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
using Captura;
using UIAutomationClient;
using CefSharp.WinForms;
using CefSharp;

namespace WinEvents {
    public partial class Form1_Main : Form {
        public static Form1_Main Instance { get; private set; }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool SetProcessDPIAware();

        GlobalHook hook = null;
        GlobalHook hook_auto_control = null;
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
        public List<string> down_keys_script_control = new List<string>();

        //判断左键
        double mouseVerticalPosition;
        double mouseHorizontalPosition;
        DateTime clickedTime;
        TimeSpan DOUBLECLICK_THRESHOLD = new TimeSpan(TimeSpan.TicksPerMillisecond * 400);// 400ms=0.4s

        //是否记录鼠标中键
        public bool record_middle = true;
        public string last_event = "";

        public string load_file_path = "undefined";
        public string load_file_name = "undefined";
        public string uitree_path = "undefined";
        public string log_filepath = "undefined";

        public string task_token = "undefined";

        Form2_Loop task_form = null;
        Form4_TaskSelection taskSelectionForm = null;
        public Form3_Graph task_graph = null;
        Form8_GlobalSettings settings_form = null;


        // execute
        public Runner script = null;
        bool script_pause = true;

        // record screen
        //FFmpegScreenRecorder rec = new FFmpegScreenRecorder();
        Recorder rec = null;

        // 记录点击element
        IUIAutomationElement clicked = null;

        // 最新的gpt分析结果，用于进化性
        public static ActionInfoCollection actionInfoCollection = new ActionInfoCollection();
        

        public Form1_Main() {
            Instance = this;
            InitializeComponent();
            //NotifyIcon nicon = new NotifyIcon();
            //nicon.Icon = new Icon("icon.ico");
            //nicon.Visible = true;
            //this.Text = String.Empty;
            //this.ControlBox = false;
            //this.FormBorderStyle = FormBorderStyle.None;

            this.AcceptButton = null;  // 取消回车键默认点击
            this.CancelButton = null;  // 取消Esc键默认点击

        }

        public void Form1_Load(object sender, EventArgs e) {
            SetProcessDPIAware();

            int x = Utils.WorkingArea.Width - this.Width;
            int y = Utils.WorkingArea.Height - this.Height * 2;
            Point p = new Point(x, y);
            this.PointToScreen(p);
            this.Location = p;



            TopMost = true;
            //this.ShowInTaskbar = false;
            this.WindowState = FormWindowState.Minimized;
            this.ShowInTaskbar = false; // 不在任务栏显示
            this.Visible = false; // 可选：启动时直接隐藏窗口


            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
            this.AutoScaleMode = AutoScaleMode.Dpi;


            load_file_name = load_file_path.Split('\\').Last();
            initialize();

        }

        private void Form1_Paint(object sender, PaintEventArgs e) {
        }

        public void call_refresh() {
            // 新连接，或断开连接
            if (Utils.automating || Utils.recording || Utils.selecting) {
                Utils.extension.start_chrome();
            } else {
                Utils.extension.stop_chrome();
            }

        }

        public void update_app(string app_name) {

            if (label_process.InvokeRequired) { //判断当前线程是否和控件所属线程为同一线程
                label_process.Invoke(new Action<String>(update_app), app_name);  //不为同一线程，则使用委托执行该方法本身
            } else {
                label_process.Text = app_name;
                Update();
            }
            
        }


        /*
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
        */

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
            if (hook_auto_control != null) {
                hook_auto_control.Stop();
            }
            if (op_list != null) {
                op_list.thread.Abort();
            }
            if (Utils.extension != null) {
                Utils.extension.stop();
            }
        }

        public void initialize() {
            // 初始化钩子对象
            if (hook == null) {
                hook = new GlobalHook();
                hook.KeyDown += new KeyEventHandler(hook_KeyDown);
                hook.KeyPress += new KeyPressEventHandler(hook_KeyPress);
                hook.KeyUp += new KeyEventHandler(hook_KeyUp);
                hook.OnMouseActivity += new MyMouseEventHandler(hook_OnMouseActivity);
                hook.OnMouseUp += new MyMouseEventHandler(hook_MouseUp);
            }

            if (hook_auto_control == null) {
                hook_auto_control = new GlobalHook();
                hook_auto_control.KeyDown += new KeyEventHandler(Form1_KeyDown);
                hook_auto_control.KeyUp += new KeyEventHandler(Form1_KeyUp);
            }

            /// 初始化chrome插件
            Utils.extension = new ChromeExtension(this);
            Utils.extension.start(50000);

            /// 记录文件
            if (!Directory.Exists(Utils.log_dir)) {
                Directory.CreateDirectory(Utils.log_dir);
            }

            if (!Directory.Exists(Path.Combine(Utils.log_dir, "tmp"))) {
                Directory.CreateDirectory(Path.Combine(Utils.log_dir, "tmp"));
            }
        }



        /// <summary>
        /// 安装钩子，开始记录
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void btnInstallHook_Click(object sender, EventArgs e) {
            if (btnInstallHook.Enabled == true) {
                bool r = hook.Start();
                if (r) {
                    
                    

                    btnInstallHook.Enabled = false;
                    btnUnInstall.Enabled = true;
                    Utils.extension.start_chrome();
                    Utils.recording = true;

                    this.WindowState = FormWindowState.Minimized; // 最小化窗口
                    MyApplicationContext.Instance.change_icon_recording(); // 更改托盘图标为录制状态

                    /// 设置记录文件
                    task_token = get_timestamp_ms().ToString(); // 根据时间戳随机生成task记录名，也可以自己指定
                    Utils.extension.task_token = task_token;

                    string task_log_path = Utils.log_dir + task_token;
                    if (!Directory.Exists(task_log_path)) {
                        Directory.CreateDirectory(task_log_path);
                    }

                    string event_file = Path.Combine(Utils.log_dir, task_token, "log_" + task_token + "_event.json");
                    //string op_file = Path.Combine(Utils.log_dir, task_token, "log_" + task_token + "_op.json");
                    string uitree_file = Path.Combine(Utils.log_dir, task_token, "log_" + task_token + "_uitree.json");
                    log_filepath = Path.Combine(Utils.log_dir, task_token, "log_" + task_token + "_log.txt");
                    load_file_path = event_file;
                    uitree_path = uitree_file;
                    load_file_name = load_file_path.Split('\\').Last();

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
                    ui_json.WriteStartArray();
                    ui_list = new List<JObject>();

                    // op_list = new OperationList(this, ref event_list, op_file);
                    // op_list.callback += loop_info;

                    rec = new Recorder(new ScreenRecorder(Path.Combine(Utils.log_dir, task_token, "log_" + task_token + "_rec.avi"), 5, 0, 30)); //SharpAvi.KnownFourCCs.Codecs.MotionJpeg
                    //rec.StartRecording(Path.Combine(Utils.res_dir, "ffmpeg.exe"), Path.Combine(Utils.log_dir, task_token, "log_" + task_token + "_rec.mp4"));

                    //Automation.AddStructureChangedEventHandler(AutomationElement.RootElement, TreeScope.Children, OnStructureChanged);

                    Console.WriteLine("\n\n\n\n====================== Start recording! ======================");
                    Console.Out.Flush();
                    Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] User Action: start demonstartion");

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
        public void btnUnInstall_Click(object sender, EventArgs e) {
            if (btnUnInstall.Enabled == true) {
                hook.Stop();
                Console.WriteLine("====================== Stop recording! ======================");
                Console.Out.Flush();

                Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] User Action: stop demonstartion");

                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;
                Utils.extension.stop_chrome();
                Utils.recording = false;

                //this.WindowState = FormWindowState.Normal; // 恢复窗口
                MyApplicationContext.Instance.change_icon_normal(); // 更改托盘图标为正常状态

                //// 保存文件
                //for (int i = 0; i < event_list.Count; i++) {
                //    event_list[i].WriteTo(json);
                //    json.Flush();
                //}
                //json.WriteEndArray();
                ////event_list.WriteTo(json);
                //json.Flush();
                //streamWriter.Close();


                //// 记录UI树
                //ui_json.WriteStartArray();
                //for (int i = 0; i < ui_list.Count; i++) {
                //    ui_list[i].WriteTo(ui_json);
                //    ui_json.Flush();
                //}
                //ui_json.WriteEndArray();
                //ui_json.Flush();
                //ui_streamWriter.Close();

                //ui_list.Clear();
                //ui_list = null;


                //if (op_list != null) {
                //    op_list.event_num = event_list.Count;
                //}

                ////last_frame = null;
                //event_idx = 0;

                //if (rec != null) {
                //    //rec.StopRecording();
                //    rec.Dispose();
                //    rec = null;
                //}

                FlushAndCloseAll(); // 保存所有数据到文件



            } else {
                MessageBox.Show("卸载钩子失败!");
            }
        }



        // 静态清理方法
        public static void SafeCleanupOnCrash() {
            try {
                Instance?.FlushAndCloseAll();
            } catch { }
        }

        // 实例方法，关闭所有流和录制器
        public void FlushAndCloseAll() {
            try {
                // 保存文件
                //for (int i = 0; i < event_list.Count; i++) {
                //    event_list[i].WriteTo(json);
                //    json.Flush();
                //}
                json.WriteEndArray();
                //event_list.WriteTo(json);
                json.Flush();
                streamWriter.Close();

                //last_frame = null;
                event_idx = 0;

                if (op_list != null) {
                    op_list.event_num = event_list.Count;
                }
            } catch { }

            try {
                // 记录UI树
                //ui_json.WriteStartArray();
                //for (int i = 0; i < ui_list.Count; i++) {
                //    ui_list[i].WriteTo(ui_json);
                //    ui_json.Flush();
                //}
                ui_json.WriteEndArray();
                ui_json.Flush();
                ui_streamWriter.Close();

                ui_list.Clear();
                ui_list = null;

                

                
            } catch { }

            try {
                rec?.Dispose();
                rec = null;
            } catch { }

        }





        // leftclick, rightclick, doubleclick, middleclick, key
        public void event_list_add(JObject event_obj) {
            if (event_list != null) {
                event_obj.Add("event_index", event_idx++);
                event_list.Add(event_obj);
            }

            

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

        public void TryWriteEventToFile(JObject event_obj) {
            lock (event_obj) {
                if ((int)event_obj["uncomplete"] == 0 && event_obj["written"] == null) {
                    event_obj["written"] = true;
                    lock (json) {
                        event_obj.WriteTo(json);
                        json.Flush();
                        streamWriter.Flush();
                    }
                }
            }
        }


        public void ui_list_add(JObject uitree_item) {
            if (ui_list != null) {
                ui_list.Add(uitree_item);

                // 实时写入到文件
                if (ui_json != null) {
                    uitree_item.WriteTo(ui_json);
                    ui_json.Flush();
                    ui_streamWriter.Flush();
                }
            }
        }

        /// <summary>
        /// 鼠标事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                string process_name = UIController.get_process();
                if (process_name == "chrome") return;

                //fillLastBitOfTextInput();
                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键按下
                    if ((e.Y - mouseVerticalPosition == 0) && (e.X - mouseHorizontalPosition == 0) && (DateTime.Now - clickedTime < DOUBLECLICK_THRESHOLD)) {
                        /// 双击事件
                        try {
                            JObject event_object = new JObject();
                            event_list_add(event_object);
                            double_click(event_object, e, get_timestamp_ms(), process_name);
                            /*
                            Thread t = new Thread(new ThreadStart(() => double_click(event_object, e, get_timestamp_ms())));
                            t.SetApartmentState(ApartmentState.STA);
                            t.Start();
                            */
                            last_event = "doubleclick";
                        } catch (Exception x) { MessageBox.Show("mouse double click error: " + x.ToString()); }


                    } else {
                        try {
                            /// 单击事件
                            clickedTime = DateTime.Now;
                            mouseVerticalPosition = e.Y;
                            mouseHorizontalPosition = e.X;
                            JObject event_object = new JObject();
                            event_list_add(event_object);
                            left_click(event_object, e, get_timestamp_ms(), false, process_name);

                            /*
                            Thread t = new Thread(new ThreadStart(() => left_click(event_object, e, get_timestamp_ms())));
                            t.SetApartmentState(ApartmentState.STA);
                            t.Start();
                            */
                            last_event = "click";
                        } catch (Exception x) { MessageBox.Show("mouse left click error: " + x.ToString()); }


                    }

                } else if (e.Button == MouseButtons.Right & e.Clicks == 1) { /// 右键按下
                    try {
                        JObject event_object = new JObject();
                        event_list_add(event_object);
                        right_click(event_object, e, get_timestamp_ms(), process_name);

                        /*
                        Thread t = new Thread(new ThreadStart(() => right_click(event_object, e, get_timestamp_ms())));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        */
                        last_event = "rightclick";
                    } catch (Exception x) { MessageBox.Show("mouse right click error: " + x.ToString()); }
                } else if (e.Button == MouseButtons.Left & e.Clicks == -1) {// ?
                } else if (record_middle && e.Button == MouseButtons.Middle) {
                    try {
                        JObject event_object = new JObject();
                        event_list_add(event_object);
                        middle_click(event_object, e, get_timestamp_ms(), process_name, last_event != "middleclick");
                        last_event = "middleclick";
                    } catch (Exception x) { MessageBox.Show("mouse middle error: " + x.ToString()); }
                }
            }
        }

        int abs(int a) {
            return a >= 0 ? a : -a;
        }

        void hook_MouseUp(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                //fillLastBitOfTextInput();

                string process_name = UIController.get_process();
                if (process_name == "chrome") return;

                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键抬起
                                                                     /// 单击事件
                    clickedTime = DateTime.Now;
                    mouseVerticalPosition = e.Y;
                    mouseHorizontalPosition = e.X;

                    try {
                        int distance = 10;//允许click按下和抬起间的差距 不被识别成拖拽的最小距离
                        if (event_list.Count == 0) { return; }
                        JToken last = event_list.Last();
                        while (last != null && last["type"].ToString() != "mouse") {
                            last = last.Previous;
                        }
                        if (last != null && !(abs(e.X - (int)last["x"]) < distance && (e.Y - (int)last["y"]) < distance)) {
                            JObject event_object = new JObject();
                            event_list_add(event_object);
                            left_click(event_object, e, get_timestamp_ms(), true, process_name);
                            last_event = "click";
                        }
                    } catch (Exception x) {
                        MessageBox.Show("在event list中识别插入mouseup事件错误: " + x.ToString());
                    }
                }
            }
        }


        /// <summary>
        /// 键盘按下
        /// </summary>
        void hook_KeyDown(object sender, KeyEventArgs e) {
            try {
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

                string process_name = UIController.get_process();
                if (process_name == "chrome") return;

                JObject event_object = new JObject();
                event_list_add(event_object);
                key_input(event_object, e, get_timestamp_ms(), process_name);
                last_event = "keyinput";
            } catch (Exception x) {
                MessageBox.Show("key down error: " + x.Message);
            }
            
        }

        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e) {
            try {
                foreach (JToken key in down_keys) {
                    if (key.ToString() == e.KeyData.ToString()) {
                        down_keys.Remove(key);
                        break;
                    }
                }
            } catch (Exception x) {
                MessageBox.Show("key up error: " + x.Message);
            }
        }

        /// <summary>
        /// 键盘输入
        /// </summary>
        void hook_KeyPress(object sender, KeyPressEventArgs e) {
        }

        /// <summary>
        /// LeftClick事件处理
        /// </summary>
        private void left_click(JObject event_object, MouseEventArgs e, long timestamp, bool is_up, string process_name) {
            
            Utils.stopwatch.Restart();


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
            if ((clicked = UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, process_name, false)) == null) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => {
                    clicked = UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, process_name, true);
                    TryWriteEventToFile(event_object);
                }));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }
            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (UIController.getFocusedElementInfo(element_focused, process_name, false) == null) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => {
                    UIController.getFocusedElementInfo(element_focused, process_name, true);
                    TryWriteEventToFile(event_object);
                }));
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

            event_object.Add("context", UIController.getContext());
            IUIAutomationElement top_window = null;
            JObject top_window_info = UIController.get_top_window(ref top_window);
            event_object.Add("top_window", top_window_info);
            event_object.Add("clipboard", UIController.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            TryWriteEventToFile(event_object);

            if (!is_up) {
                record_uitree(event_object.Value<int>("event_index"), task_token);
            }


            Utils.stopwatch.Stop();
            TimeSpan tt = Utils.stopwatch.Elapsed;
            double at = tt.TotalMilliseconds;
            Console.WriteLine("left click total run time: " + at.ToString());
            Console.Out.Flush();
        }

        /// <summary>
        /// RightClick事件处理
        /// </summary>
        private void right_click(JObject event_object, MouseEventArgs e, long timestamp, string process_name) {
            Utils.stopwatch.Restart();

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, process_name, false) == null) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => {
                    UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, process_name, true);
                    TryWriteEventToFile(event_object);
                }));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (UIController.getFocusedElementInfo(element_focused, process_name, false) == null) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => {
                    UIController.getFocusedElementInfo(element_focused, process_name, true);
                    TryWriteEventToFile(event_object);
                }));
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

            event_object.Add("context", UIController.getContext());

            IUIAutomationElement top_window = null;
            JObject top_window_info = UIController.get_top_window(ref top_window);
            event_object.Add("top_window", top_window_info);

            event_object.Add("clipboard", UIController.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            TryWriteEventToFile(event_object);


            record_uitree(event_object.Value<int>("event_index"), task_token);

            Utils.stopwatch.Stop();
            TimeSpan tt = Utils.stopwatch.Elapsed;
            double at = tt.TotalMilliseconds;
            Console.WriteLine("right click total run time: " + at.ToString());
            Console.Out.Flush();
        }

        /// <summary>
        /// MiddleClick事件处理
        /// </summary>
        private void middle_click(JObject event_object, MouseEventArgs e, long timestamp, string process_name, bool record=false) {
            Console.WriteLine("middle");
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            event_object.Add("delta", e.Delta);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (true) { //(AutomationTree.getElementInfoFromCursor(e.X, e.Y, element_fromcursor) == null) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => {
                    UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, process_name, true);
                    TryWriteEventToFile(event_object);
                }));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }


            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            //if (true) { //AutomationTree.getFocusedElementInfo(element_focused) == false) {
            //    event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
            //    Thread t1 = new Thread(new ThreadStart(() => UIController.getFocusedElementInfo(element_focused, true)));
            //    t1.SetApartmentState(ApartmentState.STA);
            //    t1.Start();
            //}

            event_object.Add("context", UIController.getContext());
            IUIAutomationElement top_window = null;
            JObject top_window_info = UIController.get_top_window(ref top_window);
            event_object.Add("top_window", top_window_info);

            event_object.Add("clipboard", UIController.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            TryWriteEventToFile(event_object);
            if (record) record_uitree(event_object.Value<int>("event_index"), task_token);
        }

        /// <summary>
        /// 双击事件处理
        /// </summary>
        private void double_click(JObject event_object, MouseEventArgs e, long timestamp, string process_name) {
            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 2);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("uncomplete", 1);

            JObject element_fromcursor = new JObject();
            event_object.Add("element", element_fromcursor);
            if (UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, process_name, false) == null) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => {
                    UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor, process_name, true);
                    TryWriteEventToFile(event_object);
                }));
                t1.SetApartmentState(ApartmentState.STA);
                t1.Start();
            }

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            if (UIController.getFocusedElementInfo(element_focused, process_name, false) == null) {
                event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                Thread t1 = new Thread(new ThreadStart(() => {
                    UIController.getFocusedElementInfo(element_focused, process_name, true);
                    TryWriteEventToFile(event_object);
                }));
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
            event_object.Add("context", UIController.getContext());

            IUIAutomationElement top_window = null;
            JObject top_window_info = UIController.get_top_window(ref top_window);
            event_object.Add("top_window", top_window_info);

            event_object.Add("clipboard", UIController.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            TryWriteEventToFile(event_object);
            /// 双击时不记录，因为上一个单击事件已经记录了
            //record_uitree(ui_list, event_object.Value<int>("event_index"));
        }


        /// <summary>
        /// keyboard事件处理
        /// </summary>
        private void key_input(object _event_object, object _e, long timestamp, string process_name) {

            Utils.stopwatch.Restart();

            KeyEventArgs e = (KeyEventArgs)_e;
            JObject event_object = (JObject)_event_object;

            event_object.Add("timestamp_ms", timestamp);
            event_object.Add("type", "keyboard");
            event_object.Add("keydata", e.KeyData.ToString());
            event_object.Add("keys", down_keys);
            event_object.Add("uncomplete", 1);

            JObject element_focused = new JObject();
            event_object.Add("focused_element", element_focused);
            //var focused_element = ui.getFocusedElementInfo(element_focused); // 耗时太久

            // 检查上一次点击的元素是否还可用
            bool is_valid = true;
            try {
                if (clicked != null) {
                    var t = clicked.CurrentName;
                } else {
                    is_valid = false;
                }
            } catch (Exception) {
                is_valid = false;
            }
            //if (label_process.Text == "POWERPNT" && is_valid) {// 对于特定app，用上一次点击的元素作为当前正在编辑输入的元素
                //UIController.getElementInfo(clicked, element_focused);
            //} else { // 否则用focused element作为当前正在编辑元素
                if (UIController.getFocusedElementInfo(element_focused, process_name, false) == null) {
                    event_object["uncomplete"] = (int)event_object["uncomplete"] + 1;
                    Thread t1 = new Thread(new ThreadStart(() => {
                        UIController.getFocusedElementInfo(element_focused, process_name, true);
                        TryWriteEventToFile(event_object);
                    }));
                    t1.SetApartmentState(ApartmentState.STA);
                    t1.Start();
                }
            //}
            
            event_object.Add("context", UIController.getContext());


            // 先用上一个事件的top window (for speedup)
            bool has_top_window = false;
            for (int i = event_list.Count - 2; i >= 0; i--) {
                JObject t = event_list[i];
                if (t.ContainsKey("top_window")) {
                    event_object.Add("top_window", t["top_window"]);
                    event_object["top_window"]["changed"] = false;
                    has_top_window = true;
                    break;
                }
            }
            if (!has_top_window) {
                IUIAutomationElement top_window = null;
                JObject top_window_info = UIController.get_top_window(ref top_window);
                event_object.Add("top_window", top_window_info);
            }


            event_object.Add("clipboard", UIController.get_clipboard());
            event_object["uncomplete"] = (int)event_object["uncomplete"] - 1;
            TryWriteEventToFile(event_object);


            if (OperationList.IsFunctionalKey(e.KeyData.ToString()) || e.KeyData.ToString() == "Return") {
                record_uitree(event_object.Value<int>("event_index"), task_token);
            }

            Utils.stopwatch.Stop();
            TimeSpan tt = Utils.stopwatch.Elapsed;
            double at = tt.TotalMilliseconds;
            Console.WriteLine("key input total run time: " + at.ToString());
            Console.Out.Flush();
        }

        public static long get_timestamp_ms() {
            var ts = DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0);
            long times = Convert.ToInt64(ts.TotalMilliseconds);
            return times;
        }

        public void record_uitree(int event_index, string task_token) {
            //var element_arr = AutomationTree.cache_uitree(event_index);
            //AutomationTree.record_uitree_run(element_arr, ui_list, event_index);
            //return;
            Thread t = new Thread(
                new ThreadStart(
                    () => {
                        UIController.thread_run(event_index, task_token, this);

                    }
                )
            );
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }








        public void button_loop_Click(object sender, EventArgs e) {
            Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] User Action: start generating graph");
            if (load_file_path == "undefined") {
                //load_file_path = "./log/test/log_1687251578863_event.json";
                MessageBox.Show("未选择文件", "提示");
                return;
            }

            string event_filename = load_file_path;
            string op_filename = event_filename.Replace("_event.json", "_op.json");
            string ui_filename = event_filename.Replace("_event.json", "_uitree.json");
            string data_filename = event_filename.Replace("_event.json", "_data.json");
            string graph_filename = event_filename.Replace("_event.json", "_graph.json");
            string goal_filename = Path.Combine(Path.GetDirectoryName(event_filename), "log_goal.txt");
            log_filepath = event_filename.Replace("_event.json", "_log.txt");
            Console.WriteLine("====================== Start UIExtractor ======================");
            Console.WriteLine(event_filename);
            Console.Out.Flush();

            update_app("正在分析任务...");

            // 从event文件生成op文件
            OperationList op = new OperationList(event_filename, op_filename); 
            // 调用UI模块挖掘单个operation语义信息，生成data文件
            UIExtractor ui = new UIExtractor(op_filename, ui_filename, data_filename, log_filepath);

            update_app("耐心等待GPT结果...");
            Console.WriteLine("====================== Start DependencyExtractor ======================");
            Console.Out.Flush();
            // 调用gpt发现依赖关系，生成graph文件
            Utils.stopwatch.Restart();
            DependencyExtractor gpt_res = new DependencyExtractor(data_filename, graph_filename, log_filepath);
            //return;
            Utils.stopwatch.Stop();
            TimeSpan tt = Utils.stopwatch.Elapsed;
            double at = tt.TotalSeconds;
            Console.WriteLine("Dependency Extractor time (s): " + at.ToString());
            Console.Out.Flush();

            update_app("GPT调用成功！");

            show_task_graph(data_filename, graph_filename, goal_filename, is_llm:false, task_token);
        }

        public void choose_file() {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Multiselect = true;      //该值确定是否可以选择多个文件
            dialog.Title = "请选择要加载的log文件";     //弹窗的标题
            dialog.InitialDirectory = ".\\log";       //默认打开的文件夹的位置
            dialog.Filter = "log文件(*.json)|*.json";       //筛选文件
            dialog.ShowHelp = true;     //是否显示“帮助”按钮

            if (dialog.ShowDialog() == DialogResult.OK) {
                load_file_path = dialog.FileName;
                load_file_name = load_file_path.Split('\\').Last();
                uitree_path = load_file_path.Replace("_event", "_uitree");
                task_token = Path.GetFileName(Path.GetDirectoryName(load_file_path));
                Console.WriteLine("Load " + load_file_path);
                Console.Out.Flush();
            }
        }

        public void set_replay_text(string op) {
            if (textBox_auto.InvokeRequired) { //判断当前线程是否和控件所属线程为同一线程
                textBox_auto.Invoke(new Action<String>(set_replay_text), op);  //不为同一线程，则使用委托执行该方法本身
            } else {
                textBox_auto.Text = op;
            }

        }




        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)//取消方向键对控件的焦点的控件，用自己自定义的函数处理各个方向键的处理函数
        {
            switch (keyData) {
                case Keys.Delete:
                    return true;
                case Keys.Escape:
                    return true;
                case Keys.Right:
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void button_loop_trigger_Click(object sender, EventArgs e) {
            if (btnUnInstall.Enabled == true) {
                if (op_list == null || op_list.extraction == null) return;
                /// 重新读取一下uitree
                op_list.extraction.reset_uitree_dict(Utils.List2JArray(ui_list));
                btnUnInstall_Click(null, null);
                //btnUnInstall.Enabled = false;
                //btnInstallHook.Enabled = true;
                Thread.Sleep(1000);
                task_form = new Form2_Loop(this);
                task_form.run_trigger(op_list.extraction);


                /*
                btnInstallHook_Click(null, null);
                btnUnInstall.Enabled = true;
                btnInstallHook.Enabled = false;
                */

            } else {
                if (load_file_path == "undefined") {
                    MessageBox.Show("未选择文件!", "错误");
                    return;
                }
                task_form = new Form2_Loop(this);
                task_form.run(load_file_path, uitree_path);
            }

        }


        private void loop_info(int count) {
            // 更新loop信息
            if (count > 0)
                set_info("检测到循环，包含" + count + "个操作");
            else
                set_info("未检测到循环");

        }


        public void set_info(String info) {
            if (label_loop_info.InvokeRequired) { //判断当前线程是否和控件所属线程为同一线程
                label_loop_info.Invoke(new Action<String>(set_info), info);  //不为同一线程，则使用委托执行该方法本身
            } else {
                label_loop_info.Text = info;
            }

        }

        private void button_repo_Click(object sender, EventArgs e) {
            show_task_selection();
        }

        private void show_task_selection() {
            Console.WriteLine("====================== show task repo ======================");
            Console.Out.Flush();
            if (taskSelectionForm == null) {
                taskSelectionForm = new Form4_TaskSelection();
            } else {
                taskSelectionForm.refresh();
            }
            var res = taskSelectionForm.ShowDialog();

            if (res == DialogResult.No) { // Edit
                string task_path = TaskRepository.GetTaskPath(taskSelectionForm.SelectedTaskName);
                task_path = Path.Combine(Utils.log_dir, task_path);
                // 获取task_path里的op文件
                if (Directory.Exists(task_path)) {
                    string[] dataJsonFiles = Directory.GetFiles(task_path, "*_data.json");
                    string data_filename = "";
                    if (dataJsonFiles.Length > 0) { data_filename = dataJsonFiles[0]; }

                    string[] graphJsonFiles = Directory.GetFiles(task_path, "*_graph.json");
                    string graph_filename = "";
                    if (graphJsonFiles.Length > 0) { graph_filename = graphJsonFiles[0]; }

                    string goal_filename = Path.Combine(Path.GetDirectoryName(graph_filename), "log_goal.txt");

                    log_filepath = data_filename.Replace("_data.json", "_log.txt");


                    show_task_graph(data_filename, graph_filename, goal_filename, is_llm: false, taskSelectionForm.SelectedTaskName);
                } else {
                    MessageBox.Show("任务源文件已移除！", "提示");
                    TaskRepository.DeleteTask(taskSelectionForm.SelectedTaskName);
                    show_task_selection();

                }


            //} else if (res == DialogResult.Yes) { // Run
            //    Console.WriteLine("Task saved and run!");
            //    string task_path = TaskRepository.GetTaskPath(taskSelectionForm.SelectedTaskName);
            //    task_path = Path.Combine(Utils.log_dir, task_path);
            //    string[] graphJsonFiles = Directory.GetFiles(task_path, "*_graph.json");
            //    string graph_filename = "";
            //    if (graphJsonFiles.Length > 0) { graph_filename = graphJsonFiles[0]; }

            //    string[] dataJsonFiles = Directory.GetFiles(task_path, "*_data.json");
            //    string data_filename = "";
            //    if (dataJsonFiles.Length > 0) { data_filename = dataJsonFiles[0]; }

            //    if (graph_filename != "") {
            //        this.ActiveControl = null;
            //        execute_script(data_filename, graph_filename);
            //        Console.WriteLine("Task Run!");
            //        Console.Out.Flush();

            //    } else {
            //        MessageBox.Show("找不到任务图文件！");
            //    }
            } else if (res == DialogResult.OK) { // Edit LLM instruction
                string task_path = TaskRepository.GetTaskPath(taskSelectionForm.SelectedTaskName);
                task_path = Path.Combine(Utils.log_dir, task_path);
                // 获取task_path里的op文件
                if (Directory.Exists(task_path)) {
                    string[] dataJsonFiles = Directory.GetFiles(task_path, "*_data.json");
                    string data_filename = "";
                    if (dataJsonFiles.Length > 0) { data_filename = dataJsonFiles[0]; }

                    string[] graphJsonFiles = Directory.GetFiles(task_path, "*_graph.json");
                    string graph_filename = "";
                    if (graphJsonFiles.Length > 0) { graph_filename = graphJsonFiles[0]; }

                    string goal_filename = Path.Combine(Path.GetDirectoryName(graph_filename), "log_goal.txt");

                    log_filepath = data_filename.Replace("_data.json", "_log.txt");

                    show_task_graph(data_filename, graph_filename, goal_filename, is_llm: true, taskSelectionForm.SelectedTaskName);
                } else {
                    MessageBox.Show("任务源文件已移除！", "提示");
                    TaskRepository.DeleteTask(taskSelectionForm.SelectedTaskName);
                    show_task_selection();

                }


            } else {

            }
        }


        private void show_task_graph(string data_filename, string graph_filename, string goal_filename, bool is_llm, string task_name = "") {

            string edit = "graph";
            if (is_llm) edit = "command";
            Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] User Action: start editing {edit}");

            Console.WriteLine("====================== Show graph ======================");
            Console.Out.Flush();
            if (task_graph == null) {
                task_graph = new Form3_Graph();
                var settings = new CefSettings();
                settings.CefCommandLineArgs.Add("disable-web-security", "1");
                Cef.Initialize(settings);
            } else {
                task_graph.Dispose();
                task_graph = new Form3_Graph();
            }
            task_graph.init(data_filename, graph_filename, goal_filename, is_llm: is_llm, task_name:task_name, log_file:log_filepath);
            task_graph.ShowDialog();

            if (task_graph.DialogResult == DialogResult.OK) { // 执行
                this.ActiveControl = null;
                execute_script(data_filename, graph_filename);
                Console.WriteLine("Task Run!");
                Console.Out.Flush();
            } else if (task_graph.DialogResult == DialogResult.Retry) { // GPT执行
                Console.WriteLine("Task saved and run with off-the-shelf GPT!");
                this.ActiveControl = null;
                execute_script(data_filename, graph_filename, goal_filename, is_gpt: true);
                Console.WriteLine("Task Run!");
                Console.Out.Flush();
            } else {
                Console.WriteLine("Task Saved!");
                Console.Out.Flush();
            }

            /*
            task_form = new Form2(this);
            task_form.run(load_file_path, uitree_path);
            */
        }



        // ====================================== 执行 ==========================================


        
        /// 执行脚本
        Thread execute_script_thread = null;
        public void execute_script(string data_filename, string graph_filename, string goal_filename="", bool is_gpt = false) {
            Console.WriteLine("====================== Start running script! ======================");
            Console.Out.Flush();
            script_pause = false;
            //button_auto_pause.Enabled = true;
            bool r = hook_auto_control.Start();
            if (!r) Console.Error.WriteLine("!!!!!!!!!!!hook_auto_control start failed!!!!!!!!!!");
            Console.Out.Flush();

            string run = "graph";
            if (is_gpt) run = "command";
            Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] User Action: start running {run}");

            if (is_gpt) {
                execute_script_thread = new Thread(new ParameterizedThreadStart(execute_script_run_gpt));
                execute_script_thread.SetApartmentState(ApartmentState.STA);
                execute_script_thread.Start(new List<string> { data_filename, graph_filename, goal_filename });
            } else {
                execute_script_thread = new Thread(new ParameterizedThreadStart(execute_script_run));
                execute_script_thread.SetApartmentState(ApartmentState.STA);
                execute_script_thread.Start(graph_filename);
            }
           
        }

        // TaskMind方法执行
        private async void execute_script_run(object graph_filename) {
            Utils.semaphore = new SemaphoreSlim(0);
            script = new Runner(this);
            Utils.extension.start_chrome();
            Utils.automating = true;
            Thread.Sleep(100);
            string res = await script.run((string)graph_filename, log_filepath);
            script = null;
            script_pause = true;
            Utils.extension.stop_chrome();

            if (Utils.automating) {
                Utils.automating = false;
                update_app("执行完毕");
                hook_auto_control.Stop();
                Console.WriteLine("====================== Stopping running script! ======================");
                Console.Out.Flush();

                Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] Running stoped!");

                Form7_FeedBack fb = new Form7_FeedBack(res);
                fb.ShowDialog();
                if (fb.DialogResult == DialogResult.OK) {
                    Console.WriteLine(fb.res);
                    Console.WriteLine(fb.success);
                    Console.WriteLine(fb.feedback);
                    Console.Out.Flush();
                    if (log_filepath != "undefined") {
                        //Utils.append_file(log_filepath, $"new run, res: {fb.res}, success: {fb.success}, feedback:{fb.feedback}");
                    }
                }
                fb.Dispose();
                //MessageBox.Show(res, "Loop Helper");
            }
            
        }

        // 用现成的GPT直接执行
        private async void execute_script_run_gpt(object data) {
            List<string> datalist = data as List<string>;
            string data_filename = datalist[0];
            string graph_filename = datalist[1];
            string goal_filename = datalist[2];
            string goal = "";
            if (goal_filename != "" && File.Exists(goal_filename)) {
                goal = File.ReadAllText(goal_filename);
            } else {
                Console.WriteLine("Goal file does not exist: " + goal_filename);
            }

            Utils.semaphore = new SemaphoreSlim(0);
            script = new Runner(this);
            Utils.extension.start_chrome();
            Utils.automating = true;
            Thread.Sleep(100);
            string res = await script.run_gpt(data_filename, graph_filename, goal, log_filepath);
            script = null;
            script_pause = true;
            Utils.extension.stop_chrome();

            if (Utils.automating) {
                Utils.automating = false;
                update_app(res);
                hook_auto_control.Stop();
                Console.WriteLine("====================== Stopping running script! ======================");
                Console.Out.Flush();
                Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] Running stoped!");
            }
        }


        /// <summary>
        /// 鼠标点击按钮控制自动执行流程（暂停，继续，跳过）
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button_auto_pause_Click(object sender, EventArgs e) {
            if (script != null) {
                if (!script_pause) {
                    script.pause = true;
                    script_pause = true;
                    button_auto_pause.BackgroundImage = Properties.Resources.image_play;
                } else {
                    script.resume = true;
                    script_pause = false;
                    button_auto_pause.BackgroundImage = Properties.Resources.image_pause;
                }
            }
        }

        private void button_auto_skip_Click(object sender, EventArgs e) {
            if (script != null) {
                if (script.pause) {
                    script.next = true;
                }
            }
            //extension.send_test();
        }

        // 停止
        private void button_auto_stop_Click(object sender, EventArgs e) {
            script_abort();
        }

        private void script_abort() {
            if (execute_script_thread != null) {
                Utils.extension.stop_chrome();
                Utils.automating = false;
                Console.WriteLine("semaphore released from script abort");
                Console.Out.Flush();
                //execute_script_thread.Abort();
                execute_script_thread = null;
                script = null;
                script_pause = true;
                this.Invoke((MethodInvoker)(() =>
                {
                    hook_auto_control.Stop();

                }));
                
                update_app("执行中止");
                Console.WriteLine("====================== Stopping running script from script abort! ======================");
                Console.WriteLine("waiting semaphore: " + Utils.waiting_cnt);
                Console.Out.Flush();
                for (int i= 0; i < Utils.waiting_cnt; i ++) {
                    Utils.semaphore.Release();
                }
                Utils.waiting_cnt = 0;

                Utils.append_file(log_filepath, $"[{Utils.GenerateCustomTimestamp()}] Running aborted!");
                Form7_FeedBack fb = new Form7_FeedBack("自动执行已中止");
                fb.ShowDialog();
                if (fb.DialogResult == DialogResult.OK) {
                    Console.WriteLine(fb.res);
                    Console.WriteLine(fb.success);
                    Console.WriteLine(fb.feedback);
                    Console.Out.Flush();
                    if (log_filepath != "undefined") {
                        //Utils.append_file(log_filepath, $"new run, res: {fb.res}, success: {fb.success}, feedback:{fb.feedback}");
                    }
                }
                fb.Dispose();
                //MessageBox.Show("自动执行已中止", "Loop Helper");
            }
        }


        /// 键盘控制自动执行流程（暂停，继续，跳过）
        private void Form1_KeyDown(object sender, KeyEventArgs e) {
            //Console.WriteLine("!!!!!!!!!! " + e.KeyCode + " " + down_keys_script_control);
            try {
                bool contains = false;
                foreach (string key in down_keys_script_control) {
                    if (key == e.KeyData.ToString()) {
                        contains = true;
                        break;
                    }
                }
                if (!contains) {
                    down_keys_script_control.Add(e.KeyData.ToString());
                }
            } catch { }

            if (script != null) {
                if (e.KeyCode == Keys.Delete) {
                    if (!script_pause) {
                        script.pause = true;
                        script_pause = true;
                        button_auto_pause.BackgroundImage = Properties.Resources.image_play;
                        //button_auto_pause.Enabled = false;
                    } else {
                        script.resume = true;
                        script_pause = false;
                        button_auto_pause.BackgroundImage = Properties.Resources.image_pause;
                        //button_auto_pause.Enabled = true;
                    }

                } else if (e.KeyCode == Keys.Right) {
                    if (script.pause) {
                        script.next = true;
                    }
                } else if (e.KeyCode == Keys.Escape) {
                    if (down_keys_script_control.Contains("RShiftKey") || down_keys_script_control.Contains("LShiftKey")) {
                        Console.WriteLine("!!! abort script from key shortcut");
                        Console.Out.Flush();
                        script_abort();
                    }
                }
                    
            }

        }
        private void Form1_KeyUp(object sender, KeyEventArgs e) {
            //Console.WriteLine("!!!!!!!!!! " + e.KeyCode + " " + down_keys_script_control);
            try {
                foreach (string key in down_keys_script_control) {
                    if (key == e.KeyData.ToString()) {
                        down_keys_script_control.Remove(key);
                        break;
                    }
                }
            } catch (Exception x) {
                MessageBox.Show("key up error: " + x.Message);
            }
        }


        public void replay() {

            //script = new ShowEvent(this);

            //以后会加上
            /*if (op_list == null)
            {
                MessageBox.Show("没有可以复现的操作！");
                return;
            }*/

            /*
            JArray o = null;
            string jsonfile = load_file_path;
            if (load_file_path == "undefined") {
                MessageBox.Show("未选择文件!", "错误");
                return;
            }


            using (StreamReader file = File.OpenText(jsonfile)) {
                using (JsonTextReader reader = new JsonTextReader(file)) {
                    o = (JArray)JToken.ReadFrom(reader);
                }
            }

            JArray fail_list = script.showevent(o);
            MessageBox.Show(fail_list.ToString(), "复现完成!以下是复现失败的操作");
            script = null;
            */
            Console.WriteLine("replay not implemented");
        }

        public void global_settings() {
            if (settings_form == null) {
                settings_form = new Form8_GlobalSettings();
            }
            settings_form.ShowDialog();
        }

        private void button_llm_Click(object sender, EventArgs e) {
            if (load_file_path == "undefined") {
                //load_file_path = "./log/test/log_1687251578863_event.json";
                MessageBox.Show("未选择文件", "提示");
                return;
            }

            string event_filename = load_file_path;
            string op_filename = event_filename.Replace("_event.json", "_op.json");
            string ui_filename = event_filename.Replace("_event.json", "_uitree.json");
            string data_filename = event_filename.Replace("_event.json", "_data.json");
            string graph_filename = event_filename.Replace("_event.json", "_graph.json");
            string goal_filename = Path.Combine(Path.GetDirectoryName(event_filename), "log_goal.txt");
            log_filepath = event_filename.Replace("_event.json", "_log.txt");
            Console.WriteLine("====================== Start UIExtractor ======================");
            Console.WriteLine(event_filename);
            Console.Out.Flush();

            update_app("正在分析任务...");

            // 从event文件生成op文件
            OperationList op = new OperationList(event_filename, op_filename);
            // 调用UI模块挖掘单个operation语义信息，生成data文件
            UIExtractor ui = new UIExtractor(op_filename, ui_filename, data_filename, log_filepath);

            JArray data_arr = (JArray)Utils.read_json(data_filename);
            JObject task_graph = TaskGraph.build_graph(data_arr, new JArray(), new JArray());

            Utils.write_json(graph_filename, task_graph);

            show_task_graph(data_filename, graph_filename, goal_filename, is_llm: true, task_token);
        }
    }

}
