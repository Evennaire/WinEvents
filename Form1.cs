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
using System.Security.Permissions;
using System.Diagnostics;
using System.Threading;

namespace WinEvents
{
    public partial class Form1 : Form {
        GlobalHook hook = null;
        bool callback = false;
        UIElement ui = null;
        JsonWriter json = null;
        StreamWriter streamWriter = null;
        JArray event_list = null;

        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        OperationList op_list = null;
        List<FileSystemWatcher> fileSystemWatchers = new List<FileSystemWatcher>();

// HashSet<string> down_keys = new HashSet<string>();
        JArray down_keys = new JArray();

        ShowEvent show = null;
        //判断左键
        double mouseVerticalPosition;
        double mouseHorizontalPosition;
        DateTime clickedTime;
        TimeSpan DOUBLECLICK_THRESHOLD = new TimeSpan(TimeSpan.TicksPerMillisecond * 500);// 500ms=0.5s

        public Form1() {
            InitializeComponent();
        }


        private void Form1_Load(object sender, EventArgs e) {
            //TopMost = true;
            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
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
            //Console.ReadLine();
            //Automation.RemoveAllEventHandlers();


        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e) {
            if (btnUnInstall.Enabled == true) {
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

                    if (!callback) init_callback();
                    
                    MessageBox.Show("开始记录！");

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
                //remove_callback();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;

                // 保存文件
                //json.WriteEndArray();
                event_list.WriteTo(json);
                json.Flush();
                streamWriter.Close();
                op_list.Clear();
                op_list.op_list.WriteTo(op_json);
                op_json.Flush();
                op_sw.Close();
                MessageBox.Show("停止记录!");

            } else {
                MessageBox.Show("卸载钩子失败!");
            }
        }

        /// <summary>
        /// 鼠标事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                /*
                CacheRequest cacheRequest = new CacheRequest();
                cacheRequest.Add(AutomationElement.NameProperty);
                cacheRequest.Add(AutomationElement.IsEnabledProperty);
                cacheRequest.Add(SelectionItemPattern.Pattern);
                cacheRequest.Add(SelectionItemPattern.SelectionContainerProperty);
                */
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
                            event_list.Add(event_object);
                            Thread t = new Thread(new ThreadStart(() => double_click(event_object, e)));
                            t.SetApartmentState(ApartmentState.STA);
                            t.Start();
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
                            event_list.Add(event_object);
                            Thread t = new Thread(new ThreadStart(() => left_click(event_object, e)));
                            t.SetApartmentState(ApartmentState.STA);
                            t.Start();
                        } catch { }
                    }

                    //Thread t_edit = new Thread(new ThreadStart(() => mouse_edit_input(e)));
                    //t_edit.Start();

                } else if (e.Button == MouseButtons.Right & e.Clicks == 1) { /// 右键按下
                    state.AppendText("BUTTON:" + e.Button + " Clicks: 1" + " X:" + e.X + " Y:" + e.Y);
                    state.AppendText(Environment.NewLine);
                    try {
                        this.element.Text = "right";
                        JObject event_object = new JObject();
                        event_list.Add(event_object);
                        
                        Thread t = new Thread(new ThreadStart(() => right_click(event_object, e)));
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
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
            down_keys.Add(e.KeyData.ToString());
            //JObject element_obj = null;
            //element_obj = ui.getEditedText();
            //Thread t2 = new Thread(new ThreadStart(() => edit_input(e)));
            //t2.Start();
        }
        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e) {
            state.AppendText("键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue);
            state.AppendText(Environment.NewLine);
            down_keys.Remove(e.KeyData.ToString());
            
            // 记录
            JObject event_object = new JObject();
            event_list.Add(event_object);
            Thread t1 = new Thread(new ThreadStart(() => key_input(event_object, e)));
            t1.SetApartmentState(ApartmentState.STA);
            t1.Start();


            if(e.KeyValue != 27 && e.KeyValue != 8 && e.KeyValue != 9 && e.KeyValue != 91 && e.KeyValue != 92
               && !(e.KeyValue >= 160 && e.KeyValue <= 165) && e.KeyValue != 20 && e.KeyValue != 13
               && !(e.KeyValue >= 112 && e.KeyValue <= 123) && !(e.KeyValue >= 37 && e.KeyValue <= 40) 
               && e.KeyValue != 44 && e.KeyValue != 145 && e.KeyValue != 19 && e.KeyValue != 46 && e.KeyValue != 35 && e.KeyValue != 34) { 
                //让它这个不要因为ctrl c/v等触发textinput
                /*
                esc:27，tab:9，back:8，大写:20，shift:160 161，ctrl:162 163，win:91 92，alt:164 165，enter:13，f1-f12:112-123，上下左右:37 38 39 40，六个功能键:44 145 19 46  35 34
                 */
               
                Thread t2 = new Thread(new ThreadStart(() => edit_input(e)));
                t2.Start();
                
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
        /// LeftClick事件多线程处理
        /// </summary>
        private void left_click(object _event_object, object _e) {
            MouseEventArgs e = (MouseEventArgs)_e;
            JObject event_object = (JObject)_event_object;
            event_object.Add("timestamp_ms", get_timestamp_ms());
            Console.WriteLine("timestamp_ms" + event_object["timestamp_ms"]);
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("element", ui.getElementInfoFromCursor());
            event_object.Add("focused_element", ui.getFocusedElementInfo());
            event_object.Add("window", ui.getWindowInfoFromCursor());
            //event_object.Add("context", ui.getContext());
            op_list.new_event(event_object);
        }

        /// <summary>
        /// RightClick事件多线程处理
        /// </summary>
        private void right_click(object _event_object, object _e) {
            MouseEventArgs e = (MouseEventArgs)_e;
            JObject event_object = (JObject)_event_object;
            event_object.Add("timestamp_ms", get_timestamp_ms());
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 1);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("element", ui.getElementInfoFromCursor());
            event_object.Add("focused_element", ui.getFocusedElementInfo());
            event_object.Add("window", ui.getWindowInfoFromCursor());
            //event_object.Add("context", ui.getContext());
            op_list.new_event(event_object);
        }
        

        /// <summary>
        /// 双击事件多线程处理
        /// </summary>
        private void double_click(object _event_object, object _e) {
            MouseEventArgs e = (MouseEventArgs)_e;
            JObject event_object = (JObject)_event_object;
            event_object.Add("timestamp_ms", get_timestamp_ms());
            event_object.Add("type", "mouse");
            event_object.Add("button", e.Button.ToString());
            event_object.Add("clicks", 2);
            event_object.Add("x", e.X);
            event_object.Add("y", e.Y);
            event_object.Add("element", ui.getElementInfoFromCursor());
            event_object.Add("focused_element", ui.getFocusedElementInfo());    
            //event_object.Add("path", ui.getPathFromCursor());
            event_object.Add("window", ui.getWindowInfoFromCursor());
            //event_object.Add("context", ui.getContext());
            op_list.new_event(event_object);
        }

        /// <summary>
        /// keyboard事件多线程处理
        /// </summary>
        private void key_input(object _event_object, object _e) {
            KeyEventArgs e = (KeyEventArgs)_e;
            JObject event_object = (JObject)_event_object;
            event_object.Add("timestamp_ms", get_timestamp_ms());
            event_object.Add("type", "keyboard");
            event_object.Add("keydata", e.KeyData.ToString());
            event_object.Add("keys", down_keys); // 集合已修改，无法进行遍历
            event_object.Add("window", ui.getWindowInfo(ui.focused_window));
            event_object.Add("focused_element", ui.getFocusedElementInfo());
            event_object.Add("text_edited", ui.getEditedText());
            op_list.new_event_keyboard(event_object, (JObject)event_list.Last().Previous.Previous); //增加参数：eventlist尾部数据，用于粘贴时获取excel选中位置
        }

        /// <summary>
        /// window focus change事件多线程处理
        /// </summary>
        private void window_focus_change(object sender, AutomationFocusChangedEventArgs e) {
            AutomationElement elementFocused = sender as AutomationElement;
            long timestamp_ms = get_timestamp_ms();
            if (elementFocused == null) return;
            try {
                AutomationElement topLevelWindow = UIElement.GetParentWindow(elementFocused);
                if (topLevelWindow == null) return;
                if (topLevelWindow != _lastWindow) {
                    _lastWindow = topLevelWindow;
                    JObject element_info = new JObject();
                    element_info.Add("autoid", topLevelWindow.Current.AutomationId);
                    element_info.Add("name", topLevelWindow.Current.Name);
                    element_info.Add("classname", topLevelWindow.Current.ClassName);
                    op_list.window_focus_changed(element_info, timestamp_ms);
                    ui.focused_window = topLevelWindow;
                } else {
                    //Console.WriteLine("Focused element: Type: '{0}', Name:'{1}'", elementFocused.Current.LocalizedControlType, elementFocused.Current.Name);
                }
            } catch (ElementNotAvailableException) {
            }
        }

        /*
        private void mouse_edit_input(object _e)
        {
            MouseEventArgs e = (MouseEventArgs)_e;
            JObject element_obj = null;
            element_obj = ui.getEditedText();            
            if (element_obj != null)
            {
                //Console.WriteLine("Ready for Edit!");
                element_obj.Add("window", ui.getWindowInfo(ui.focused_window));
                element_obj.Add("timestamp_ms", get_timestamp_ms());
                op_list.new_event_edit(element_obj);
            }
        }*/

        private void edit_input(object _e)
        {
            KeyEventArgs e = (KeyEventArgs)_e;
            JObject element_obj = null;
            element_obj = ui.getEditedText();            
            if (element_obj != null)
            {
                //Console.WriteLine("Ready for Edit!");
                element_obj.Add("keydata", e.KeyData.ToString());
                element_obj.Add("keys", down_keys);
                element_obj.Add("window", ui.getWindowInfo(ui.focused_window));
                element_obj.Add("timestamp_ms", get_timestamp_ms());
                op_list.new_event_edit(element_obj);
            }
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


        private void OnWindowOpened(object sender, AutomationEventArgs automationEventArgs) {
            long timestamp_ms = get_timestamp_ms();
            try {
                var window = sender as AutomationElement;
                //Console.WriteLine("++++++++++++++++++++++ window opened" + window.GetRuntimeId()[1]);
                if (window != null) {
                    JObject element_info = new JObject();
                    JArray autoids = ui.getAutoIds(window);
                    op_list.window_opened(autoids, timestamp_ms);
                }
            } catch (ElementNotAvailableException) {
            }
        }

        /*
        private void OnWindowClosed(object sender, AutomationEventArgs automationEventArgs)
        {
            try {
                var window = sender as AutomationElement;
                var args = automationEventArgs as WindowClosedEventArgs;
                var runtimeids = args.GetRuntimeId();
                Console.WriteLine("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!closed " + args.GetRuntimeId()[0].ToString());
                for (int i = 0; i < runtimeids.Length; i++) {
                    Console.WriteLine(runtimeids[i]);
                }
                //Console.WriteLine("closed " + window.Cached.Name);
                if (window != null)
                {
                    Console.WriteLine("closed " + window.Cached.Name);
                    //op_list.window_closed(window.Cached.Name);
                    
                }

            }
            catch (ElementNotAvailableException)
            {
            }
        }
        */

        static AutomationElement _lastWindow;
        private void OnFocusChanged(object sender, AutomationFocusChangedEventArgs e) {
            Thread t = new Thread(new ThreadStart(() => window_focus_change(sender, e)));
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }



        //private void OnTextChanged(object sender, AutomationEventArgs automationEventArgs)
        //{
        //    AutomationElement text_edited = sender as AutomationElement;
        //    if (text_edited == null) return;
        //    Console.WriteLine("Edit!");
        //    try
        //    {
        //        Console.WriteLine(text_edited.Current.Name);
        //        if (automationEventArgs.EventId == InvokePattern.InvokedEvent)
        //        {
        //            // TODO Add handling code.
        //        }
        //        else
        //        {
        //            // TODO Handle any other events that have been subscribed to.
        //        }

        //    }
        //    catch (ElementNotAvailableException)
        //    {
        //    }
        //}

        /// <summary>
        /// 初始化Callback事件
        /// </summary>
        private void init_callback() {
            Automation.AddAutomationEventHandler(
                        eventId: WindowPattern.WindowOpenedEvent,
                        element: AutomationElement.RootElement,
                        scope: TreeScope.Children,
                        eventHandler: OnWindowOpened);
            /*
            Automation.AddAutomationEventHandler(
                        eventId: WindowPattern.WindowClosedEvent,
                        element: AutomationElement.RootElement,
                        scope: TreeScope.Subtree,
                        eventHandler: OnWindowClosed);
            */
            
            Automation.AddAutomationFocusChangedEventHandler(OnFocusChanged);
            add_file_watcher();
            callback = true;
        }

        private void remove_callback() {
            remove_file_watcher();
            Automation.RemoveAutomationEventHandler(eventId: WindowPattern.WindowOpenedEvent,
                    element: AutomationElement.RootElement,
                    eventHandler: OnWindowOpened);
            Automation.RemoveAutomationFocusChangedEventHandler(OnFocusChanged);
            callback = false;
        }



        [PermissionSet(SecurityAction.Demand, Name = "FullTrust")]
        private void add_file_watcher() {
            if (fileSystemWatchers.Count == 0) {
                String[] drives = Environment.GetLogicalDrives();
                foreach (string drive_name in drives) {
                    FileSystemWatcher fsWatcher = new FileSystemWatcher();

                    fsWatcher.Path = drive_name;
                    fsWatcher.NotifyFilter = //NotifyFilters.LastAccess |    //上一次打开的日期。 
                                             //NotifyFilters.LastWrite |     //上一次写入内容的日期
                                             NotifyFilters.FileName |      //文件名
                                             NotifyFilters.DirectoryName;  //目录名
                                                                           //NotifyFilters.Size;           //大小
                    //监听子目录
                    fsWatcher.IncludeSubdirectories = true;
                    //监听文件类型
                    //fsWatcher.Filter = "*.txt";
                    //添加事件处理
                    fsWatcher.Renamed += new RenamedEventHandler(op_list.OnRenamed);
                    fsWatcher.EnableRaisingEvents = true;

                    fileSystemWatchers.Add(fsWatcher);
                }
            } else {
                foreach (FileSystemWatcher fsWatcher in fileSystemWatchers) {
                    fsWatcher.EnableRaisingEvents = true;
                }
            }
           
            return;
        }

        private void remove_file_watcher() {
            foreach (FileSystemWatcher fsWatcher in fileSystemWatchers) {
                fsWatcher.EnableRaisingEvents = false;
            }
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

            
            OperationList test_list = new OperationList();
            ///添加测试用的oplist
            JArray o = null;
            string jsonfile = "";//JSON文件路径，更改为待测试oplist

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
            Console.WriteLine(jsonfile);

            using (StreamReader file = File.OpenText(jsonfile)) {
                using (JsonTextReader reader = new JsonTextReader(file)) {
                     o = (JArray)JToken.ReadFrom(reader);
                }
            }
            test_list.op_list = o;
            ///end
           
           JArray fail_list= show.showevent(test_list,ui);
           MessageBox.Show(fail_list.ToString(),"复现完成!以下是复现失败的操作");
           
        }


    }
}
