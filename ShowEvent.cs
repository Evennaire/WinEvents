using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;
using System.Threading;


using System.Windows.Automation;
using System.Windows.Forms;
using System.Windows.Automation.Text;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Runtime.InteropServices;
using System.Drawing;

using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.CvEnum;
using Emgu.CV.Features2D;
using Emgu.CV.Util;
using Emgu.CV.Cuda;

namespace WinEvents
{
    public class ShowEvent
    {
        public Dictionary<int,IntPtr> record_window_dic = new Dictionary<int,IntPtr>();

        Form1 mainForm = null;

        [System.Runtime.InteropServices.DllImport("user32")]
        private static extern int mouse_event(int dwFlags, int dx, int dy, int dwData, int dwExtraInfo);
        [DllImport("user32.dll", EntryPoint = "SetCursorPos")]
        private static extern int SetCursorPos(int x, int y);
        const int MOUSEEVENTTF_MOVE = 0x0001;
        const int MOUSEEVENTTF_LEFTDOWN = 0x0002;
        const int MOUSEEVENTTF_LEFTUP = 0x0004;
        const int MOUSEEVENTTF_RIGHTDOWN = 0x0008;
        const int MOUSEEVENTTF_RIGHTUP = 0x0010;
        const int MOUSEEVENTTF_ABSOLUTE = 0x8000;
        const int MOUSEEVENTF_WHEEL = 0x800;

        [DllImport("User32.dll", EntryPoint = "FindWindow")]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindow(IntPtr hWnd);


        [DllImport("user32.dll", SetLastError = true)]
        static extern void SwitchToThisWindow(IntPtr hWnd, bool turnOn);

        [DllImport("shell32.dll", EntryPoint = "ShellExecute")]
        public static extern int ShellExecute(int hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", SetLastError=true)]
        static extern IntPtr GetThreadDesktop(uint dwThreadId);


        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        public static extern IntPtr GetForegroundWindow();



        long still_threshold = 0;
        long last_event_timestamp = 0;
        bool window_opened = true;
        public bool pause = false;
        public bool next = false;
        public bool resume = false;
        bool first_op = true;
        public ShowEvent(Form1 _mainForm) {
            init_listener();
            mainForm = _mainForm;
        }



        public void init_listener() {
            StructureChangedEventHandler eventHandler = new StructureChangedEventHandler(event_callBack);
            Automation.AddStructureChangedEventHandler(AutomationElement.RootElement, TreeScope.Subtree, eventHandler);
            
            Automation.AddAutomationEventHandler(
                eventId: WindowPattern.WindowOpenedEvent,
                element: AutomationElement.RootElement,
                scope: TreeScope.Children,
                eventHandler: OnWindowOpened);
        }


        private void OnWindowOpened(object sender, AutomationEventArgs automationEventArgs) {
            try {
                var element = sender as AutomationElement;
                if (element != null) {
                    Console.WriteLine(Form1.get_timestamp_ms() + " New Window opened: {0}", element.Current.Name);
                    window_opened = true;
                }
            } catch (ElementNotAvailableException) {
            }
        }

        private void event_callBack(object src, EventArgs e) {
            long ts = Form1.get_timestamp_ms();
            //Console.WriteLine(ts + " StructureChangedEvent received");
            last_event_timestamp = ts;
        }

        ///主函数
        ///返回复现失败的操作list
        public JArray showevent(JArray list) {
            //复现失败的操作list
            JArray fail_list= new JArray();
            foreach (JObject op in list) {

                /// 页面达到静态后再继续，still_threshold
                while (Form1.get_timestamp_ms() - last_event_timestamp < still_threshold) {
                    Thread.Sleep(100);
                }
                /// 如果上一个操作是WindowOpen，则等待windowOpen后再运行
                int cnt = 0;
                while (!window_opened && cnt < 100) { // 最多十秒
                    Thread.Sleep(100);
                    cnt++;
                }
                window_opened = true;

                bool if_succeed = false;
                if (op["type"] != null) {
                    Console.WriteLine("replay " + op["type"]);
                    mainForm.set_replay_text("Auto: " + op["type"]);
                    Thread.Sleep(300);
                    if (pause) {
                        while (!resume) {
                            Thread.Sleep(100);
                            Console.WriteLine("!resume");
                            if (next) {
                                break;
                            }
                        }
                        if (next) {
                            next = false;
                            continue;
                        }
                        resume = false;
                        pause = false;
                        first_op = true;
                    }

                    //Console.WriteLine("continue " + op["type"]);
                    Thread.Sleep(10);

                    try {
                        //调出操作前的的topwindow
                        if (first_op && op.ContainsKey("element") && op["element"] != null && op["element"]["path"] != null && op["element"]["path"].ToString() == "Desktop") {
                            //topwindow是桌面，特殊处理
                            windowFocusChange(true, null);
                            first_op = false;
                        } else if (first_op && op.ContainsKey("top_window") && op["top_window"] != null && (JArray)op["top_window"]["autoids"] != null) {
                            //一般情况：topwindow不是桌面时
                            JArray autoids_top = (JArray)op["top_window"]["autoids"];
                            bool topwindow_flag = windowFocusChange(false, autoids_top);
                            first_op = false;
                        }
                    } catch { }
                    ///类型1：生成执行脚本element+explorer类型
                    if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element") && op["param"]["element"] != null
                        && ((JObject)op["param"]["element"]).ContainsKey("type") && op["param"]["element"]["type"].ToString() == "explorer")
                    {
                        string control_type_op = op["param"]["element"]["controltype"].ToString();
                        string suffix_op = op["param"]["element"]["suffix"].ToString();
                        int order_op = (Int32)op["param"]["element"]["order"];
                        switch (op["type"].ToString()){
                            case "Copy":
                                if_succeed = copy(control_type_op, suffix_op, order_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Paste":
                                if_succeed = paste(control_type_op, suffix_op, order_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Click":
                                if_succeed = click(control_type_op, suffix_op, order_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "DoubleClick":
                                if_succeed = double_click(control_type_op, suffix_op, order_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "RightClick":
                                if_succeed = right_click(control_type_op, suffix_op, order_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "WindowOpen":
                                if_succeed = double_click(control_type_op, suffix_op, order_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                else window_opened = false;
                                break;
                             case "TextInput":
                                string current_text = op["data"].ToString();
                                if_succeed = textInput(current_text,control_type_op, suffix_op, order_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "FunctionKey":
                                functionKey(op["keydata"].ToString());
                                break;
                            default:
                                break;
                        }
                    }
                    ///类型2：生成执行脚本element+excel类型
                    else if(op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element") && op["param"]["element"] != null 
                        && ((JObject)op["param"]["element"]).ContainsKey("type") && op["param"]["element"]["type"].ToString() == "excel")
                    {
                        string control_type_op = op["param"]["element"]["controltype"].ToString();
                        string autoid_op = op["param"]["element"]["autoid"].ToString();
                        switch (op["type"].ToString()){
                            case "Copy":
                                if_succeed = copy(control_type_op, autoid_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Paste":
                                if_succeed = paste(control_type_op, autoid_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Click":
                                if_succeed = click(control_type_op, autoid_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "DoubleClick":
                                if_succeed = double_click(control_type_op, autoid_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "RightClick":
                                if_succeed = right_click(control_type_op, autoid_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "WindowOpen":
                                if_succeed = double_click(control_type_op, autoid_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                else window_opened = false;
                                break;
                            case "TextInput":
                                string current_text = op["data"].ToString();
                                if_succeed = textInput(current_text,control_type_op, autoid_op);
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "FunctionKey":
                                functionKey(op["keydata"].ToString());
                                break;
                            default:
                                break;
                        }
                    }
                    ///类型3：生成执行脚本element+图像处理类型
                    else if(op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element") && op["param"]["element"] != null 
                        && ((JObject)op["param"]["element"]).ContainsKey("type") && op["param"]["element"]["type"].ToString() == "image"){
                        string template_path = op["param"]["element"]["image_path"].ToString();
                        int top = (int)op["param"]["element"]["top"];
                        int bottom = (int)op["param"]["element"]["bottom"];
                        int left = (int)op["param"]["element"]["left"];
                        int right = (int)op["param"]["element"]["right"];
                        Rectangle template_rect = Rectangle.FromLTRB(left,top,right,bottom);
                        switch (op["type"].ToString()){
                            case "Click":
                                click(template_path, template_rect);
                                break;
                            case "DoubleClick":
                                double_click(template_path, template_rect);
                                break;
                            case "RightClick":
                                rightClick(template_path, template_rect);
                                break;
                            case "WindowOpen":
                                double_click(template_path, template_rect);
                                break;
                            default:
                                break;
                        }
                    }
                    ///类型4：生成执行脚本window类型
                    else if(op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("window") && op["param"]["window"] is JObject && ((JObject)op["param"]["window"]).ContainsKey("type"))
                    {
                         switch (op["type"].ToString()){
                             case "WindowFocusChange":
                                //autoids类型
                                if(op["param"]["window"]["type"].ToString() == "autoids"){
                                    if((JArray)op["param"]["window"]["autoids"] != null){
                                        JArray autoids_window = (JArray)op["param"]["window"]["autoids"];
                                        if_succeed = windowFocusChange(false, autoids_window);
                                    }
                                }
                                //record类型
                                else if(op["param"]["window"]["type"].ToString() == "record"){
                                    int record_index = (int)op["param"]["window"]["index"];
                                    IntPtr record_window_handle = record_window_dic[record_index];
                                    if (record_window_handle != IntPtr.Zero){
                                        SwitchToThisWindow(record_window_handle, true);
                                        if_succeed = true;
                                    }
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                             default:
                                break;
                         }
                    }
                    ///类型 5 & 6
                    else{
                        ///类型4：生成执行脚本element+autoids类型
                        if(op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element") && op["param"]["element"] != null && ((JObject)op["param"]["element"]).ContainsKey("type") && op["param"]["element"]["type"].ToString() == "autoids"){
                            Debug.WriteLine("生成执行脚本autoids类型");
                        }
                        ///类型5：直接复现oplist
                        else{
                            
                        }
                        //根据操作类型进行复现
                        switch (op["type"].ToString()){
                            case "Copy":
                                if_succeed = copy();
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Paste":
                                if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element_chrome")) {
                                    if_succeed = do_chrome_operation(op["type"].ToString(), (JObject)op["param"]);
                                } else {
                                    if_succeed = paste();
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Cut":
                                if_succeed = cut();
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Save":
                                if_succeed = save();
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Click":
                                if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element")) 
                                {
                                    JObject element = (JObject)op["param"]["element"];
                                    if_succeed = click(element);
                                } else if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element_chrome")) {
                                    if_succeed = do_chrome_operation(op["type"].ToString(), (JObject)op["param"]);
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "DoubleClick":
                                if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element")) 
                                {
                                    JObject element = (JObject)op["param"]["element"];
                                    if_succeed = double_click(element);
                                } else if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element_chrome")) {
                                    if_succeed = do_chrome_operation(op["type"].ToString(), (JObject)op["param"]);
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "WindowOpen":
                                if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element")) 
                                {
                                    JObject element = (JObject)op["param"]["element"];
                                    if_succeed = double_click(element);
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                else window_opened = false; /// 如果windowopen成功则等待窗口打开
                                break;
                            case "WindowClose":  //todo
                                if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element")) 
                                {
                                    JObject element = (JObject)op["param"]["element"];
                                    if_succeed = windowClose(element);
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                             case "RightClick":
                                if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element"))
                                {
                                    JObject element = (JObject)op["param"]["element"];
                                    if_succeed = right_click(element);
                                }
                                //todo:桌面元素？
                                else if (op["data"] != null && op["data"].ToString() != "") 
                                {
                                     string name_ = op["data"].ToString();
                                     if_succeed = rightClick(name_);
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "MultiSelect":
                                if (op.ContainsKey("param")) {
                                    if (((JObject)op["param"]).ContainsKey("from_element") &&
                                        ((JObject)op["param"]).ContainsKey("to_element")) {
                                        JObject from_element = (JObject)op["param"]["from_element"];
                                        JObject to_element = (JObject)op["param"]["to_element"];
                                        if_succeed = multiselect(from_element, to_element);
                                    } else {
                                        // todo
                                    }
                                }
                                if (!if_succeed) fail_list.Add(op);
                                break;
                            case "TextInput":
                                if(op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element") && op["data"].ToString() != null)
                                {
                                    JObject element = (JObject)op["param"]["element"];
                                    string process_name = op["top_window"]["process_name"].ToString();
                                    string current_text = op["data"].ToString();
                                    if_succeed = textInput(current_text, element, process_name);
                                } else if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element_chrome")) {
                                    if_succeed = do_chrome_operation(op["type"].ToString(), (JObject)op["param"]);
                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Enter":
                                if_succeed = enter();
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "FunctionKey":
                                if_succeed = functionKey(op["keydata"].ToString());
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "WindowFocusChange": //todo
                                if (op.ContainsKey("param")) {
                                    if (((JObject)op["param"]).ContainsKey("window")) {
                                        var window = op["param"]["window"];
                                        Console.WriteLine(window["process_name"].ToString());
                                        if (window["process_name"].ToString() == "chrome") {
                                            if_succeed = windowFocusChange(false, null, true);

                                        } else {
                                            var window_autoids = op["param"]["window"]["autoids"];

                                            if (window_autoids is JArray) {
                                                if_succeed = windowFocusChange(false, (JArray)window_autoids);
                                            } else {
                                                if_succeed = windowFocusChange(true, null);
                                            }
                                        }
                                        
                                    }
                                    /*
                                    else if (((JObject)op["param"]).ContainsKey("element") && ((JObject)op["param"]["element"]).ContainsKey("autoids")) {
                                        JArray autoids = (JArray)op["param"]["element"]["autoids"];
                                        if_succeed = click(autoids);
                                    }
                                    */

                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "MiddleClick":
                                if (op.ContainsKey("param")) {
                                    JArray autoids = (JArray)op["param"]["element"]["autoids"];
                                    int delta = (int)op["delta"];
                                    if_succeed = middle_click(autoids, delta);

                                }
                                if (!if_succeed) fail_list.Add(op["type"]);
                                break;
                            case "Drag":
                                if_succeed = drag(op);
                                if (!if_succeed) fail_list.Add(op);
                                break;
                            case "NewTab":
                                if_succeed = do_chrome_operation(op["type"].ToString(), (JObject)op["param"]);
                                if (!if_succeed) fail_list.Add(op);
                                break;
                            case "UpdateTab":
                                if_succeed = do_chrome_operation(op["type"].ToString(), (JObject)op["param"]);
                                if (!if_succeed) fail_list.Add(op);
                                break;
                            case "CloseTab":
                                if_succeed = do_chrome_operation(op["type"].ToString(), (JObject)op["param"]);
                                if (!if_succeed) fail_list.Add(op);
                                break;
                            default:
                                break;
                        }
                    }

                        /// 记录此时(执行完该操作的top_window的handle）
                        if (op.ContainsKey("param") && op["param"] != null &&((JObject)op["param"]).ContainsKey("record_window")){
                            record_window_dic.Add((int)op["param"]["record_window"],GetForegroundWindow());
                        }
                        Thread.Sleep(200);  //todo
                    

                }
                else{
                    fail_list.Add(op["type"]);
                }
            }   
            return fail_list;
        }




        public bool click(JObject element) {
            if (element == null) return false;
            AutomationElement x = null;
            if (element.ContainsKey("parent")) {
                x = findElementByParent(element);
            } else if (element.ContainsKey("autoids")) {
                x = findElementByAutoIds((JArray)element["autoids"]);
            }
            if (x != null) {
                do_click(x);
                return true;
            } else {
                Console.WriteLine("element not found: " + element.ToString());
            }
            return false;
        }

        ///复现click
        ///autoids类型
        public bool click(JArray autoids) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids);
            if (x != null) {
                UIElement.highlight(x);
                do_click(x);
                return true;
            }
            return false;
        }
        ///复现click
        ///image类型
        public bool click(string template_path, Rectangle template_rect) {
            Rectangle rect = findElementByImage(template_path, template_rect);
            //图像匹配方法寻找元素
            if(rect != null){
                do_click((rect.Left+rect.Right)/2, (rect.Top+rect.Bottom)/2);
            }
            //若找不到元素，直接点击原始坐标
            else{
                do_click((template_rect.Left+template_rect.Right)/2, (template_rect.Top+template_rect.Bottom)/2);
            }
            return true;
        }
        ///复现click
        ///explorer类型
        public bool click(string control_type, string suffix, int order) {
            if (control_type == "" || order < 0 ) return false;
            AutomationElement x = findElementByExplorer(control_type,suffix,order);
            if (x != null) {
                do_click(x);
                return true;
            }
            return false;
        }
        ///复现click
        ///excel类型
        public bool click(string control_type, string autoid)
        {
            if (control_type == "" || autoid == "") return false;
            AutomationElement x = findElementByExcel(control_type, autoid);
            if (x != null){
                do_click(x);
                return true;
            }
            return false;
        }


        public bool double_click(JObject element) {
            if (element == null) return false;
            AutomationElement x = null;
            if (element.ContainsKey("parent")) {
                x = findElementByParent(element);
            } else if (element.ContainsKey("autoids")) {
                x = findElementByAutoIds((JArray)element["autoids"]);
            }
            if (x != null) {
                do_double_click(x);
                return true;
            } else {
                Console.WriteLine("element not found: " + element.ToString());
            }
            return false;
        }


        ///复现double click
        ///autoids类型
        public bool double_click(JArray autoids) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids);
            if (x != null) {
                do_double_click(x);
                return true;
            }
            return false;
        }
        ///复现click
        ///image类型
        public bool double_click(string template_path, Rectangle template_rect) {
            Rectangle rect = findElementByImage(template_path, template_rect);
            //图像匹配方法寻找元素
            if(rect != null){
                do_double_click((rect.Left+rect.Right)/2, (rect.Top+rect.Bottom)/2);
            }
            //若找不到元素，直接点击原始坐标
            else{
                do_double_click((template_rect.Left+template_rect.Right)/2, (template_rect.Top+template_rect.Bottom)/2);
            }
            return true;
        }
        ///复现double click
        ///explorer类型
        public bool double_click(string control_type, string suffix, int order)
        {
            if (control_type == "" || order < 0) return false;
            AutomationElement x = findElementByExplorer(control_type, suffix, order);
            if (x != null){
                do_double_click(x);
                return true;
            }
            return false;
        }
        ///复现double click
        ///excel类型
        public bool double_click(string control_type, string autoid)
        {
            if (control_type == "" || autoid == "") return false;
            AutomationElement x = findElementByExcel(control_type, autoid);
            if (x != null){
                do_double_click(x);
                return true;
            }
            return false;
        }


        public bool middle_click(JArray autoids, int delta) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids);
            x = findElementContainsScrollBar(x);
            if (x != null) {
                do_middle_click(x, delta);
                return true;
            }
            return false;
        }


        ///复现click一次
        public void do_click(AutomationElement element) {

            bool setfocus = false;
            //try {
            //    element.SetFocus();
            //    setfocus = true;
            //} catch {
            //}
            
            bool invoke = false;
            //if (!setfocus) {
            //    try {
            //        object invokePattern;
            //        if (element.TryGetCurrentPattern(InvokePattern.Pattern, out invokePattern)) {
            //            ((InvokePattern)invokePattern).Invoke();
            //            invoke = true;
            //        }
            //    } catch {
            //    }
            //}
            

            if (!invoke && !setfocus) {
                int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
                int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
                SetCursorPos(dx, dy);
                SetCursorPos(dx, dy);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            }
            return;
        }
         ///复现click一次：按照坐标
        public void do_click(int dx, int dy) {
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            return;
        }

        public bool multiselect(JObject from_element, JObject to_element) {
            AutomationElement from = null;
            AutomationElement to = null;
            //System.Diagnostics.Debug.WriteLine(from_element.ToString());
            if (from_element.ContainsKey("type") && from_element["type"].ToString() == "excel") {
                from = findElementByExcel(from_element["controltype"].ToString(), from_element["autoid"].ToString());
                to = findElementByExcel(to_element["controltype"].ToString(), to_element["autoid"].ToString());
            } else if (from_element.ContainsKey("type") && from_element["type"].ToString() == "explorer") {
                from = findElementByExplorer(from_element["controltype"].ToString(), from_element["suffix"].ToString(), (Int32)from_element["order"]);
                to = findElementByExplorer(to_element["controltype"].ToString(), to_element["suffix"].ToString(), (Int32)to_element["order"]);
            } else if (from_element.ContainsKey("parent") && to_element.ContainsKey("parent")){
                from = findElementByParent(from_element);
                to = findElementByParent(to_element);
            } else if (from_element.ContainsKey("autoids") || from_element["type"].ToString() == "autoids") {
                from = findElementByAutoIds((JArray)from_element["autoids"]);
                to = findElementByAutoIds((JArray)to_element["autoids"]);
            }
            if (from != null && to != null) {
                do_drag(from, to);
                return true;
            }
            return false;
        }
        
        public bool drag(JObject op) {
            return false;
            try
            {
                if (op["to_element"]["autoids"][1]["autoid"].ToString() == "Grid")
                {
                    //如果为excel表格
                    JArray autoids = (JArray)op["to_element"]["autoids"];
                    JArray from_autoids = (JArray)op["from_element"]["autoids"];
                    string current_text = op["data"].ToString();
                    AutomationElement x = findElementByAutoIds(autoids);
                    AutomationElement from_x = findElementByAutoIds(from_autoids);
                    if (x != null && from_x != null)
                    {
                        do_drag(from_x, x);
                    }
                }
                else
                {
                    int dx = (int)op["from_x"], dy = (int)op["from_y"], to_x = (int)op["to_x"], to_y = (int)op["to_y"];
                    SetCursorPos(dx, dy);
                    mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                    mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_MOVE, to_x, to_y, 0, 0);
                    mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, to_x, to_y, 0, 0);
                }
            }
            catch
            {
                return false;
            }
            return true;
        }

        public void do_drag(AutomationElement element, AutomationElement to)
        {
            UIElement.highlight(element);
            UIElement.highlight(to);
            bool invoke = false;
            if (!invoke) {
                int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
                int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
                int to_dx = (int)(to.Current.BoundingRectangle.Left + to.Current.BoundingRectangle.Right) / 2;
                int to_dy = (int)(to.Current.BoundingRectangle.Top + to.Current.BoundingRectangle.Bottom) / 2;
                SetCursorPos(dx, dy);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                var screenBounds = Screen.PrimaryScreen.Bounds;
                System.Diagnostics.Debug.WriteLine(screenBounds.Width);
                System.Diagnostics.Debug.WriteLine(dx);

                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_MOVE, to_dx * 65535 / screenBounds.Width, to_dy * 65535 / screenBounds.Height, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, to_dx, to_dy, 0, 0);
            }
            return;
        }

        ///复现double click
        public void do_double_click(AutomationElement element) {
            int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
            int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            //Thread.Sleep(50);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            return;
        }

        ///复现double click：按照坐标
        public void do_double_click(int dx, int dy) {
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            //Thread.Sleep(50);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            return;
        }

        ///复现middle click
        public void do_middle_click(AutomationElement element, int delta) {
            int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
            int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);

            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTF_WHEEL, 0, 0, delta, 0);
            return;
        }

        public bool copy() {
            SendKeys.SendWait("^c");
            return true;
        }

        ///复现copy
        ///autoids类型
        public bool copy(JArray autoids) {
            AutomationElement x = findElementByAutoIds(autoids);
            if (x != null) {
                //do_click(x);
                SendKeys.SendWait("^c");
                return true;
            }
            return false;
        }
        ///复现copy
        ///explorer类型
        public bool copy(string control_type, string suffix, int order)
        {
            if (control_type == "" || order < 0) return false;
            AutomationElement x = findElementByExplorer(control_type, suffix, order);
            if (x != null){
                //do_click(x);
                SendKeys.SendWait("^c");
                return true;
            }
            return false;
        }
        ///复现copy
        ///excel类型
        public bool copy(string control_type, string autoid)
        {
            if (control_type == "" || autoid == "") return false;
            AutomationElement x = findElementByExcel(control_type, autoid);
            if (x != null){
                //do_click(x);
                SendKeys.SendWait("^c");
                return true;
            }
            return false;
        }

        public bool paste() {
            SendKeys.SendWait("^v");
            return true;
        }

        ///复现paste
        ///autoids类型
        public bool paste(JArray autoids) {
            AutomationElement x = findElementByAutoIds(autoids);
            if (x != null) {
                //do_click(x);
                SendKeys.SendWait("^v");
                return true;
            }
            return false;
        }
        ///复现paste
        ///explorer类型
        public bool paste(string control_type, string suffix, int order){
            if (control_type == "" || order < 0) return false;
            AutomationElement x = findElementByExplorer(control_type, suffix, order);
            if (x != null){
                //do_click(x);
                SendKeys.SendWait("^v");
                return true;
            }
            return false;
        }
        ///复现paste
        ///excel类型
        public bool paste(string control_type, string autoid){
            if (control_type == "" || autoid == "") return false;
            AutomationElement x = findElementByExcel(control_type, autoid);
            if (x != null){
                //do_click(x);
                SendKeys.SendWait("^v");
                return true;
            }
            return false;
        }

        public bool cut() {
            SendKeys.SendWait("^x");
            return true;
        }


        ///通过autoids查找目标元素，定期刷新
        public AutomationElement findElementByAutoIds(JArray autoids) {
            AutomationElement res = null;
            Task tryFindElement = Task.Run(() => { res = tryFindElementByAutoIds(autoids); });
            int count_try = 0;
            while (res == null && count_try < 5) {
                tryFindElement.Wait();
                count_try += 1;
                Thread.Sleep(500);
                tryFindElement = Task.Run(() => { res = tryFindElementByAutoIds(autoids); });
            }
            if (count_try <= 5)
                return res;
            return null;
        }

        ///通过autoids查找目标元素
        public AutomationElement tryFindElementByAutoIds(JArray autoids) {
            //Console.WriteLine("try find element by autoids " + autoids);
            if (autoids.Count() == 0) return null;

            List<AutomationElement> xs = new List<AutomationElement>();

            /// 如果当前topwindow类型相同，则跳过window步骤
            AutomationElement current_window = FindTopWindow();
            int start_index = autoids.Count() - 1;
            if (current_window != null && autoids[autoids.Count - 1]["classname"].ToString() == current_window.Current.ClassName) {
                start_index = autoids.Count() - 2;
                xs.Add(current_window);
            } else {
                xs.Add(AutomationElement.RootElement);
            }

            int max_len = 5;
            bool is_root = true;
            for (int i = start_index; i >= 0; i--) {
                if (i < autoids.Count() - 1) {
                    max_len = 1;
                    is_root = false;
                }
                JObject element = (JObject)autoids[i];
                //找同时符合name、autoid、classname的
                List<AutomationElement> ys = new List<AutomationElement>();
                foreach (AutomationElement x in xs) {
                    List<AutomationElement> y = null;
                    Task findall = Task.Run(() => {
                        y = FindTreeViewDescendants(x, 1, element["name"].ToString(), element["autoid"].ToString(), element["classname"].ToString(), element["controltype"].ToString(), max_len, is_root);
                    });
                    TimeSpan ts = TimeSpan.FromMilliseconds(3000);
                    if (findall.Wait(ts) == true && y != null) {
                        ys = ys.Union(y).ToList();
                        continue;
                    }
                }

                if (ys.Count > 0) {
                    xs = ys;
                    /*
                    Console.WriteLine("===== loop " + i + "found");
                    foreach (AutomationElement child in xs) {
                        Console.WriteLine(child.Current.Name + " " + child.Current.ClassName + child.Current.BoundingRectangle.Location);
                    }
                    */
                    continue;
                } else {
                    xs.Clear();
                }
                //如果前几级元素没找到，继续找下一级
                //如果最后一级元素没有找到，就视作查找失败
                //v,if(i==0)
                    //x=null;
                break;
            }


            if (xs.Count > 0) {
                //Console.WriteLine("found");
                return xs.First();
            }
            return null;
            
        }

        ///通过image matching方式查找目标元素
        public Rectangle findElementByImage(string template_path, Rectangle template_rect) {
            //进行当前页面的截图操作
            string path1 = UITree.capture_screen();
            Image img1 = Image.FromFile(path1);
            Image img_template_whole = Image.FromFile(template_path);
            Image img_template1 = ImageRecognition.cutImage(img_template_whole, template_rect.Location, template_rect.Width, template_rect.Height);
            Image<Bgr, Byte> img = ((Bitmap)img1).ToImage<Bgr, Byte>();
            Image<Bgr, Byte> img_template = ((Bitmap)img_template1).ToImage<Bgr, Byte>();
            double Threshold = 0.8; //set it to a decimal value between 0 and 1.00, 1.00 meaning that the images must be identical
            Image<Gray, float> Matches = img.MatchTemplate(img_template, TemplateMatchingType.CcoeffNormed);
            for (int y = 0; y < Matches.Data.GetLength(0); y++){
                for (int x = 0; x < Matches.Data.GetLength(1); x++){
                    if (Matches.Data[y, x, 0] >= Threshold) {  //Check if its a valid match
                        //img_template found within img
                        Rectangle key_rect = new Rectangle(x,y,img_template1.Size.Width,img_template1.Size.Height);
                        /*using (var g = Graphics.FromImage(img1)) {   
                            g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), key_rect);    
                            img1.Save(Global.log_dir + "template_matching.jpg");
                        }*/
                        return key_rect;
                    }
                }
            }
            //找不到匹配度高的
            return new Rectangle();
        }

        ///通过explorer方式查找目标元素
        public AutomationElement findElementByExplorer(string control_type, string suffix, int order) {
            AutomationElement x = FindTopWindow();
            //todo:判断窗口为explorer，如果不是的话找到第一个explorer窗口
            if (x != null){
                //找到符合要求的该层元素
                var same_layer_ele = FindTreeViewDescendantsByExplorer(TreeWalker.ControlViewWalker.GetFirstChild(x), control_type, suffix, order);
                //符合要求的该层元素存在时
                if (same_layer_ele != null){
                    //找该层第0个元素(不一定符合要求）
                    var first_ele = same_layer_ele;
                    while (TreeWalker.ControlViewWalker.GetPreviousSibling(first_ele) != null)
                        first_ele = TreeWalker.ControlViewWalker.GetPreviousSibling(first_ele);
                    //找该层第order个符合要求的元素
                    var cur_ele = first_ele;
                    int cur_order = -1;
                    do{
                        bool flag = true;
                        try
                        {
                            if (cur_ele.Current.ControlType.ProgrammaticName != control_type)
                                flag = false;
                            if (suffix != "" && suffix != FileExplorer.get_suffix(cur_ele.Current.Name))
                                flag = false;
                            if (flag)
                                cur_order += 1;
                        }
                        catch { }
                        if (cur_order == order)
                            return cur_ele;
                        cur_ele = TreeWalker.ControlViewWalker.GetNextSibling(cur_ele);
                    } while (cur_ele != null);
                }
            }
            return null;
        }

        /// 对TreeView进行bfs，找到explorer方式目标元素那层的某元素
        /// 通过treeview查找，查找范围包括Descedants
        /// <param name="treeviewOrder">将是符合control_type和suffix的第几个节点</param>
        private AutomationElement FindTreeViewDescendantsByExplorer(AutomationElement elementNode,string target_control_type, string target_suffix, int target_order) {
            if (elementNode == null)
                return null;
             //条件为空时
            if(target_order < 0 || target_control_type=="")
                return null;
            //搜索本层
            while (elementNode != null) {
                //本节点
                bool flag = true;
                try {
                    if (elementNode.Current.ControlType.ProgrammaticName != target_control_type) {
                        flag = false;
                    }
                    if(target_suffix != ""){
                         if (target_suffix != FileExplorer.get_suffix(elementNode.Current.Name)) {
                               flag = false;
                         }
                    }
                    if(flag)
                        return elementNode;

                } catch { }

                var next_elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);
                if(next_elementNode != null){
                    var res = FindTreeViewDescendantsByExplorer(next_elementNode, target_control_type, target_suffix, target_order);
                    if (res != null)
                    {
                        return res;
                    }
                }
                elementNode = TreeWalker.ControlViewWalker.GetFirstChild(elementNode);
            }
            return null;
        }

        ///通过excel方式查找目标元素
        public AutomationElement findElementByExcel(string control_type, string autoid){
            AutomationElement res = null;
            AutomationElement x = FindTopWindow();
            //todo:判断窗口为excel，如果不是的话找到第一个excel窗口
            if (x != null)
                res = FindTreeViewDescendantsByExcel(x, 0, control_type, autoid);
            return res;
        }

        /// 对TreeView进行dfs，找到excel方式目标元素
        /// 通过treeview查找，查找范围包括Descedants
        private AutomationElement FindTreeViewDescendantsByExcel(AutomationElement rootElement, int treeviewIndex, string target_control_type, string target_autoid){
            if (rootElement == null)
                return null;
            //条件为空时
            if (target_control_type == "" || target_autoid == "")
                return null;
            AutomationElement elementNode = TreeWalker.ControlViewWalker.GetFirstChild(rootElement);
            while (elementNode != null)
            {
                try
                {
                    bool flag = true;
                    if (elementNode.Current.ControlType.ProgrammaticName != target_control_type){
                        flag = false;
                    }
                    if (target_autoid != elementNode.Current.AutomationId.ToString()){
                        flag = false;
                    }
                    if (flag)
                        return elementNode;

                }
                catch { }

                var res = FindTreeViewDescendantsByExcel(elementNode, treeviewIndex + 1, target_control_type, target_autoid);
                if (res != null)
                {
                    return res;
                }
                elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);
            }
            return null;
        }


        /// 获得top_window元素
        private AutomationElement FindTopWindow()
        {
            var ui = new UIElement();
            IntPtr target_ptr = GetForegroundWindow();
            foreach (AutomationElement window in ui.getVisibleWindowElements()){
                if (FindWindow(window.Current.ClassName, window.Current.Name) == target_ptr)
                    return window;
            }
            return null;
        }


        ///通过name查找桌面元素
        public AutomationElement tryFindDesktopElement(string name_)
        {
            try {
                var root = AutomationElement.RootElement;
                var condition1 = new PropertyCondition(AutomationElement.NameProperty, "Program Manager");
                var condition2 = new PropertyCondition(AutomationElement.NameProperty,"桌面");
                var condition3 = new PropertyCondition(AutomationElement.NameProperty,name_);
                var program_manager =root.FindFirst(TreeScope.Children,condition1);
                var desktop=program_manager.FindFirst(TreeScope.Children,condition2);
                var ele = desktop.FindFirst(TreeScope.Children,condition3);
                return ele;
            }
            catch (Exception) { }
            return null;
        }

        ///查找目标窗口
        AutomationElement tryFindWindowByAutoIds(JObject autoids)
        {
            UIElement ui = new UIElement();
             //三个属性分别找一遍，直到找到，否则返回空
            if (autoids["name"].ToString() != "")
            {
                foreach (AutomationElement window in ui.getVisibleWindowElements())
                {
                    if (window.Current.Name == autoids["name"].ToString())
                        return window;
                }
            }
            if (autoids["autoid"].ToString() != "")
            {
                foreach (AutomationElement window in ui.getVisibleWindowElements())
                {
                    if (window.Current.AutomationId == autoids["autoid"].ToString())
                        return window;
                }
            }
            if (autoids["classname"].ToString() != "")
            {
                foreach (AutomationElement window in ui.getVisibleWindowElements())
                {
                    if (window.Current.ClassName == autoids["classname"].ToString())
                        return window;
                }
            }
            return null;
        }

        AutomationElement findElementContainsScrollBar(AutomationElement element) {
            if (element == null) return null;
            AutomationElement parent = TreeWalker.ControlViewWalker.GetParent(element);
            try {
                while (parent != null) {
                    // 判断element是否有滚动条

                    AutomationElement child = TreeWalker.ControlViewWalker.GetFirstChild(parent);
                    while (child != null) {
                        if (Equals(child.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty), ControlType.ScrollBar)) {
                            return element;
                        }
                        child = TreeWalker.ControlViewWalker.GetNextSibling(child);
                    }
                    // 取父级
                    parent = TreeWalker.ControlViewWalker.GetParent(parent);
                }

            } catch { }
            return element;
        }

        ///复现 windowFocusChange
        bool windowFocusChange(bool isDesktop, JArray autoids_, bool isChrome=false)
        {
            if(!isDesktop && !isChrome)  //切换到指定窗口
            {
                JObject autoids = null;
                try
                {
                    autoids = (JObject)autoids_[0];
                }
                catch
                {
                    return false;
                }
                //AutomationElement window = tryFindWindowByAutoIds(autoids);

                string name = autoids["name"].ToString();
                string classname = autoids["classname"].ToString();

                if (true)//(window != null)
                {
                    IntPtr handle = IntPtr.Zero;
                    if (name != "")
                    {
                        handle = FindWindow(null, name);
                    }
                    else if (classname != "")
                    {
                        handle = FindWindow(classname, null);
                    }
                    if (handle != IntPtr.Zero && IsWindow(handle))
                    {
                        SwitchToThisWindow(handle, true);
                        return true;
                    }
                }
                return false;
            }
            else if (isDesktop)    //切换到桌面
            {
                 IntPtr handle = GetThreadDesktop(GetCurrentThreadId());
                 SwitchToThisWindow(handle,true);
                 return true;
            }
            else if (isChrome) {
                // switch to window whose title contains "Chrome"
                Console.WriteLine("switch to Chrome");
                EnumWindows(delegate (IntPtr hWnd, int lParam) {
                    StringBuilder sb = new StringBuilder(256);
                    //get window name
                    GetWindowTextW(hWnd, sb, sb.Capacity);
                    string WindowName = sb.ToString();
                    if (WindowName.Length != 0 && IsAltTabWindow(hWnd)) {
                        //Console.WriteLine(WindowName);
                        if (WindowName.Contains("Chrome")) {
                            SwitchToThisWindow(hWnd, true);
                        }
                    }
                    return true;
                }, 0);

                return true;
            }
            return false;
        }
        

        /*///复现 windowOpen
        bool windowOpen(string path)
        {
            int val = ShellExecute((int)IntPtr.Zero, "Open", path, "", "", 1);
            if (val < 32)
                return false;
            return true;
        }*/

        ///复现 windowClose
        bool windowClose(JObject element)
        {
            JObject autoids = null;
            try
            {
                autoids = (JObject)element["autoids"][0];
            }
            catch
            {
                return false;
            }
            AutomationElement window = tryFindWindowByAutoIds(autoids);
            if (window != null)
            {
                IntPtr handle = IntPtr.Zero;
                if (window.Current.Name != "")
                {
                    handle = FindWindow(null, window.Current.Name);
                }
                else if (window.Current.ClassName != "")
                {
                    handle = FindWindow(window.Current.ClassName, null);
                }
                if (handle != IntPtr.Zero)
                {
                    //切换到该窗口
                    SwitchToThisWindow(handle, true);
                    //点击关机按钮
                    var condition1 = new AndCondition(
                                        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button), 
                                        new PropertyCondition(AutomationElement.NameProperty,"关闭"));
                    /*var condition2 = new AndCondition(
                                        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button), 
                                        new PropertyCondition(AutomationElement.NameProperty,"Close"));*/
                    AutomationElement close_button = window.FindFirst(TreeScope.Descendants, condition1);
                    do_click(close_button);
                    return true;
                }
            }
            return false;
        }



        public bool right_click(JObject element) {
            if (element == null) return false;
            AutomationElement x = null;
            if (element.ContainsKey("parent")) {
                x = findElementByParent(element);
            } else if (element.ContainsKey("autoids")) {
                x = findElementByAutoIds((JArray)element["autoids"]);
            }
            if (x != null) {
                do_rightclick(x);
                return true;
            } else {
                Console.WriteLine("element not found: " + element.ToString());
            }
            return false;
        }


        ///复现RightClick
        ///autoids类型
        bool rightClick(JArray autoids)
        {
            AutomationElement x = findElementByAutoIds(autoids);
            if (x != null) {
                do_rightclick(x);
                return true;
            }
            return false;
        }
        ///复现RightClick
        ///autoids类型
        bool rightClick(string name_)
         {

            AutomationElement x = tryFindDesktopElement(name_);
            if (x != null) {
                do_rightclick(x);
                return true;
            }
            return false;
         }
        ///复现click
        ///image类型
        public bool rightClick(string template_path, Rectangle template_rect) {
            Rectangle rect = findElementByImage(template_path, template_rect);
            //图像匹配方法寻找元素
            if(rect != null){
                do_rightclick((rect.Left+rect.Right)/2, (rect.Top+rect.Bottom)/2);
            }
            //若找不到元素，直接点击原始坐标
            else{
                do_rightclick((template_rect.Left+template_rect.Right)/2, (template_rect.Top+template_rect.Bottom)/2);
            }
            return true;
        }
        ///复现RightClick
        ///explorer类型
        bool right_click(string control_type, string suffix, int order){
            if (control_type == "" || order < 0) return false;
            AutomationElement x = findElementByExplorer(control_type, suffix, order);
            if (x != null){
                do_rightclick(x);
                return true;
            }
            return false;
        }
        ///复现RightClick
        ///excel类型
        bool right_click(string control_type, string autoid)
        {
            if (control_type == "" || autoid == "") return false;
            AutomationElement x = findElementByExcel(control_type, autoid);
            if (x != null){
                do_rightclick(x);
                return true;
            }
            return false;
        }


        ///复现rightclick一次
        public void do_rightclick(AutomationElement element)
        {
            int dx = (int)(element.Current.BoundingRectangle.Left+element.Current.BoundingRectangle.Right)/2;
            int dy = (int)(element.Current.BoundingRectangle.Top+element.Current.BoundingRectangle.Bottom)/2;
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTUP, dx, dy, 0, 0);
            return;
        }

        ///复现rightclick一次 : 按照坐标
        public void do_rightclick(int dx, int dy)
        {
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTUP, dx, dy, 0, 0);
            return;
        }

        ///复现TextInput
        ///autoids类型
        public bool textInput(string current_text, JObject element, string process_name)
        {
            if (element == null) return false;
            AutomationElement x = null;
            if (element.ContainsKey("parent")) {
                x = findElementByParent(element);
            } else if (element.ContainsKey("autoids")) {
                x = findElementByAutoIds((JArray)element["autoids"]);
            }
            if (x != null){
                //按照window类型分类讨论
                switch (process_name) { 
                    case "EXCEL":
                        //点击单元格左上角，进入excel覆盖输入模式
                        int dx = (int)x.Current.BoundingRectangle.Right-1;
                        int dy = (int)x.Current.BoundingRectangle.Bottom-1;
                        SetCursorPos(dx, dy);
                        SetCursorPos(dx, dy);
                        mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                        mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
                        //mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                        //mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
                        SendKeys.SendWait(current_text);
                        break;
                    case "explorer":
                        do_click(x);
                        SendKeys.SendWait("{F2}");
                        SendKeys.SendWait("^A");
                        SendKeys.SendWait("{DELETE}");
                        SendKeys.SendWait(current_text);
                        SendKeys.SendWait("{ENTER}");
                        break;
                    default:
                        ///todo
                        object curPattern = null;
                        if (x.TryGetCurrentPattern(TextPattern.Pattern, out curPattern)) {
                            //x.SetFocus();
                            do_click(x);
                            ((TextPattern)curPattern).DocumentRange.Select();
                            SendKeys.SendWait("{BACKSPACE}");
                        }
                        // todo: 剪切板中其它数据格式
                        string backup = Clipboard.GetText();
                        if (backup == null) { backup = ""; }
                        //if(current_text != null)
                            Clipboard.SetText(current_text);
                        SendKeys.SendWait("^v");
                        //if(backup != null)
                            Clipboard.SetText(backup);
                        break;
                }
                return true;

                
            }
            return false;
        }
        ///复现TextInput
        ///explorer类型
        public bool textInput(string current_text, string control_type, string suffix, int order){
            if (control_type == "" || order < 0) return false;
            AutomationElement x = findElementByExplorer(control_type, suffix, order);
            if (x != null){
                //F2
                do_click(x);
                SendKeys.SendWait("{F2}");
                //删除全部
                SendKeys.SendWait("^A");
                SendKeys.SendWait("{DELETE}");
                //输入
                SendKeys.SendWait(current_text);
                SendKeys.SendWait("{ENTER}");
                return true;
            }
            return false;
        }
        ///复现TextInput
        ///excel类型
        public bool textInput(string current_text, string control_type, string autoid){
            if (control_type == "" || autoid == "") return false;
            AutomationElement x = findElementByExcel(control_type, autoid);
            if (x != null){
                //点击单元格左上角，进入excel覆盖输入模式
                int dx = (int)x.Current.BoundingRectangle.Right-1;
                int dy = (int)x.Current.BoundingRectangle.Bottom-1;
                SetCursorPos(dx, dy);
                SetCursorPos(dx, dy);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
                //输入文字
                SendKeys.SendWait(current_text);
                return true;
            }
            return false;
        }


        ///复现Return
        public bool enter() {
            SendKeys.SendWait("{ENTER}");
            return true;
        }

        /// 复现
        public bool save() {
            SendKeys.SendWait("^s");
            return true;
        }

        public bool functionKey(string keydata)
        {
            switch (keydata)
            {
                case "Tab":
                    SendKeys.SendWait("	{TAB}");
                    break;
                case "Capital":
                    SendKeys.SendWait("{CAPSLOCK}");
                    break;
                case "LShiftKey":
                    SendKeys.SendWait("+");
                    break;
                case "LControlKey":
                    SendKeys.SendWait("^");
                    break;
                case "LWin":
                    SendKeys.SendWait("");
                    break;
                case "LMenu":
                    SendKeys.SendWait("%");
                    break;
                case "RMenu":
                    SendKeys.SendWait("%");
                    break;
                case "RControlKey":
                    SendKeys.SendWait("^");
                    break;
                case "RWin":
                    SendKeys.SendWait("");
                    break;
                case "Left":
                    SendKeys.SendWait("{LEFT}");
                    break;
                case "Up":
                    SendKeys.SendWait("{UP}");
                    break;
                case "Down":
                    SendKeys.SendWait("{DOWN}");
                    break;
                case "Right":
                    SendKeys.SendWait("{RIGHT}");
                    break;
                case "RShiftKey":
                    SendKeys.SendWait("+");
                    break;
                case "Back":
                    SendKeys.SendWait("{BACKSPACE}");
                    break;
                case "Delete":
                    SendKeys.SendWait("{DEL}");
                    break;
                case "F1":
                    SendKeys.SendWait("{F1}");
                    break;
                case "F2":
                    SendKeys.SendWait("{F2}");
                    break;
                case "F3":
                    SendKeys.SendWait("{F3}");
                    break;
                case "F4":
                    SendKeys.SendWait("{F4}");
                    break;
                case "F5":
                    SendKeys.SendWait("{F5}");
                    break;
                case "F6":
                    SendKeys.SendWait("{F6}");
                    break;
                case "F7":
                    SendKeys.SendWait("{F7}");
                    break;
                case "F8":
                    SendKeys.SendWait("{F8}");
                    break;
                case "F9":
                    SendKeys.SendWait("{F9}");
                    break;
                case "F10":
                    SendKeys.SendWait("{F10}");
                    break;
                case "F11":
                    SendKeys.SendWait("{F11}");
                    break;
                case "F12":
                    SendKeys.SendWait("{F12}");
                    break;
                default:
                    break;
            }
            return true;
        }

        /// <summary>
        /// 通过treeview查找，查找范围包括Element本身和Descedants
        /// </summary>
        /// <param name="rootElement"></param>
        /// <param name="treeviewIndex"></param>
        /// <param name="condition_id"></param>
        /// <param name="target_string"></param>
        /// <returns></returns>
        private List<AutomationElement> FindTreeViewDescendants(AutomationElement rootElement, int treeviewIndex, string target_name, string target_autoid, string target_classname, string target_controltype, int max_depth, bool is_root = false) {
            //Console.WriteLine("try find " + target_name + " " +target_classname);
            List<AutomationElement> res = new List<AutomationElement>();
            if (rootElement == null)
                return null;
             //三个条件都为空时
            if(target_name=="" && target_autoid=="" && target_classname=="")
                return null;
            //Console.WriteLine("root " + treeviewIndex + " " + rootElement.Current.Name +" " + rootElement.Current.ClassName);
            if (is_root) {
                try {
                    bool flag = true;
                    if(target_name != ""){
                         if (target_name != rootElement.Current.Name) {
                               flag = false;
                         }
                    }
                    if(target_autoid != ""){
                         if (target_autoid != rootElement.Current.AutomationId) {
                               flag = false;
                         }
                    }
                    if(target_classname != ""){
                         if (target_classname != rootElement.Current.ClassName) {
                               flag = false;
                         }
                    }
                    if(flag) {
                        res.Add(rootElement);
                        if (target_controltype == ControlType.Window.ProgrammaticName) {
                            return res;// 对于窗口，找到一个符合的就够了
                        }

                    }
                        

                } catch { }
            }
            

            if (treeviewIndex > max_depth) { // 规定最大查找深度
                //Console.WriteLine("max depth exceeded");
                return null;
            }

            AutomationElement elementNode = TreeWalker.ControlViewWalker.GetFirstChild(rootElement);
            if (elementNode == null) {
                    //Console.WriteLine("no child");
                }

            while (elementNode != null) {
                try {
                    //Console.WriteLine(treeviewIndex + " " + elementNode.Current.Name + " " + elementNode.Current.ClassName + elementNode.Current.BoundingRectangle.Location);
                    bool flag = true;
                    if(target_name != ""){
                         if (target_name != elementNode.Current.Name) {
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
                    if(target_classname != ""){
                         if (target_classname != elementNode.Current.ClassName) {
                               flag = false;
                         }
                    }
                    if(flag) {
                        res.Add(elementNode);
                        if (target_controltype == ControlType.Window.ProgrammaticName) {
                            return res;// 对于窗口，找到一个符合的就够了
                        }

                    }
                   

                } catch { }
                
                var ret = FindTreeViewDescendants(elementNode, treeviewIndex + 1, target_name, target_autoid, target_classname, target_controltype, max_depth);
                if (ret != null) {
                    res = res.Union(ret).ToList();
                }
                elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);

            }


            if (res.Count > 0) {
                return res;
            }
            return null;
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="element_info"></param>
        /// <returns></returns>
        public AutomationElement findElementByParent(JObject element_info) {
            // "index"
            // "autoids"
            // "parent"
            if (!element_info.ContainsKey("autoids") || !element_info.ContainsKey("parent") 
                || !element_info.ContainsKey("index") || !element_info.ContainsKey("path")) return null;
            
            JArray autoids = element_info["autoids"] as JArray;
            JArray parent_autoids = element_info["parent"] as JArray;
            int index = (Int32)element_info["index"];
            JArray path = element_info["path"] as JArray;

            List<AutomationElement> x = new List<AutomationElement> ();

            // 判断窗口是否正确
            AutomationElement current_window = FindTopWindow();
            if (current_window != null && parent_autoids[parent_autoids.Count - 1]["classname"].ToString() == current_window.Current.ClassName) {
                x = FindTreeViewDescendants(current_window, 0, parent_autoids[0]["name"].ToString(), parent_autoids[0]["autoid"].ToString(),
                                            parent_autoids[0]["classname"].ToString(), parent_autoids[0]["controltype"].ToString(), 10, false);
            } else {
                //Console.WriteLine("top window not found " + current_window.Current.Name + " " + parent_autoids[parent_autoids.Count - 1]["classname"].ToString());
            }

            List<AutomationElement> x_filtered = new List<AutomationElement>();

            foreach (AutomationElement element in x) {
                Console.WriteLine("found" + element.Current.Name + " " + element.Current.ClassName);
                if (element.Current.ClassName == parent_autoids[0]["classname"].ToString()) {
                    x_filtered.Add(element);
                }
            }


            if (x_filtered.Count > 0) {
                Console.WriteLine("found " + x_filtered.Count);
                AutomationElement parent = x_filtered[0];
                AutomationElement child = TreeWalker.ControlViewWalker.GetFirstChild(parent);
                while (child != null && index > 0) {
                    child = TreeWalker.ControlViewWalker.GetNextSibling(child);
                    index--;
                }
                if (child != null) {
                    foreach (JObject path_node in path) { /// 根据path往下找
                        int path_node_index = (Int32)path_node["index"];
                        string control_type = path_node["controltype"].ToString();

                        child = TreeWalker.ControlViewWalker.GetFirstChild(child);
                        while (child != null && path_node_index > 0) {
                            child = TreeWalker.ControlViewWalker.GetNextSibling(child);
                            path_node_index--;
                        }
                        if (child.Current.ControlType.ProgrammaticName != control_type) {
                            Console.WriteLine("control type error!");
                            return null;
                        }
                    }
                    return child;
                }
            }
            return null;
        }



        public string todo_type = null;
        public TODO_STATUS todo_status = TODO_STATUS.TODO;
        public enum TODO_STATUS { TODO = 0, SUCCESS = 1, FAIL = 2 }

        public bool do_chrome_operation(string type, JObject param) {
            Console.WriteLine("chrom op " + type);

            todo_type = type;
            todo_status = TODO_STATUS.TODO;

            JObject send_op = new JObject();
            send_op.Add("type", "automate");
            send_op.Add("op", type);
            send_op.Add("param", param);
            mainForm.extension.send(send_op.ToString());

            for (int i = 0; i < 100; i++) {//等待operation完成，同步阻塞，最多等待10s
                if (todo_status == TODO_STATUS.SUCCESS) {
                    return true;
                } else if (todo_status == TODO_STATUS.FAIL) {
                    return false;
                }
                Thread.Sleep(100);

            }

            return false;
        }





        private delegate bool WNDENUMPROC(IntPtr hWnd, int lParam);
        //用来遍历所有窗口 
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(WNDENUMPROC lpEnumFunc, int lParam);

        //获取窗口Text 
        [DllImport("user32.dll")]
        private static extern int GetWindowTextW(IntPtr hWnd, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        static extern IntPtr GetLastActivePopup(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        static extern IntPtr GetAncestor(IntPtr hwnd, GetAncestorFlags flags);

        enum GetAncestorFlags {
            /// <summary>
            /// Retrieves the parent window. This does not include the owner, as it does with the GetParent function.
            /// </summary>
            GetParent = 1,
            /// <summary>
            /// Retrieves the root window by walking the chain of parent windows.
            /// </summary>
            GetRoot = 2,
            /// <summary>
            /// Retrieves the owned root window by walking the chain of parent and owner windows returned by GetParent.
            /// </summary>
            GetRootOwner = 3
        }

        bool IsAltTabWindow(IntPtr hwnd) {
            IntPtr hwndTry, hwndWalk = IntPtr.Zero;

            if (!IsWindowVisible(hwnd))
                return false;

            hwndTry = GetAncestor(hwnd, GetAncestorFlags.GetRootOwner);
            while (hwndTry != hwndWalk) {
                hwndWalk = hwndTry;
                hwndTry = GetLastActivePopup(hwndWalk);
                if (IsWindowVisible(hwndTry))
                    break;
            }
            if (hwndWalk != hwnd)
                return false;

            return true;
        }
    }
}
