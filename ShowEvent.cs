<<<<<<< HEAD
﻿using System;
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

namespace WinEvents
{
    class ShowEvent
    {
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

        [DllImport("user32.dll", SetLastError = true)]
        static extern void SwitchToThisWindow(IntPtr hWnd, bool turnOn);

        [DllImport("shell32.dll", EntryPoint = "ShellExecute")]
        public static extern int ShellExecute(int hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", SetLastError=true)]
        static extern IntPtr GetThreadDesktop(uint dwThreadId);

        ///主函数
        ///返回复现失败的操作list
        public JArray showevent(JArray list, UIElement ui) {
            //复现失败的操作list
            JArray fail_list= new JArray();
            foreach (JObject op in list) {
                bool if_succeed = false;
                if (op["type"] != null) {
                    Console.WriteLine("replay " + op["type"]);
                    try {
                        //调出操作前的的topwindow
                        if (op.ContainsKey("element") && op["element"] != null && op["element"]["path"] != null && op["element"]["path"].ToString() == "Desktop"){    
                            //topwindow是桌面，特殊处理
                            IntPtr handle = GetThreadDesktop(GetCurrentThreadId());
                            SwitchToThisWindow(handle,true);
                        }
                        else if (op.ContainsKey("top_window") && op["top_window"] != null && (JArray)op["top_window"]["autoids"] != null) { 
                            //一般情况：topwindow不是桌面时
                            JArray autoids_top = (JArray)op["top_window"]["autoids"];
                            bool topwindow_flag = windowFocusChange(autoids_top, ui);
                        }
                    } catch { } 
                    
                    //根据操作类型进行复现
                    switch (op["type"].ToString()){
                        case "Copy":
                            if_succeed = copy(op, ui);
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "Paste":
                            if_succeed = paste(op, op["data"].ToString(), ui);
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "Click":
                            if (op.ContainsKey("element")) {
                                JArray autoids = (JArray)op["element"]["autoids"];
                                if_succeed = click(autoids, ui);
                               
                            }
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "DoubleClick":
                            if (op.ContainsKey("element")) {
                                JArray autoids = (JArray)op["element"]["autoids"];
                                if_succeed = double_click(autoids, ui);
                            }
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "Save":
                            save();
                            break;
                        case "WindowFocusChange":
                            //if ((JArray)op["data"] != null) {
                            //    JArray autoids_ = (JArray)op["data"];
                            //    if_succeed = windowFocusChange(autoids_, ui);
                            //}
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "WindowOpen":
                            string path = op["data"].ToString();
                            if_succeed = windowOpen(path);
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "WindowClose":
                            if ((JObject)op["element"] != null && (JArray)op["element"]["autoids"] != null)
                            {
                                JArray autoids2 = (JArray)op["element"]["autoids"];
                                if_succeed = windowClose(autoids2, ui);

                            }
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                         case "RightClick":
                            if ((JObject)op["element"] != null && (JArray)op["element"]["autoids"] != null)
                            {
                                JArray autoids3 = (JArray)op["element"]["autoids"];
                                if_succeed = rightClick(autoids3, ui);

                            }
                            else if (op["data"] != null && op["data"].ToString() != "")
                            {
                                 string name_ = op["data"].ToString();
                                 if_succeed = rightClick(name_, ui);
                            }
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "TextInput":
                            if((JObject)op["element"] != null && op["data"].ToString() != null && (JArray)op["element"]["autoids"] != null)
                            {
                                JArray autoids4 = (JArray)op["element"]["autoids"];
                                string current_text = op["data"].ToString();
                                if_succeed=textInput(current_text,autoids4,ui);
                            }
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "Enter":
                            enter();
                            break;
                        case "MiddleClick":
                            if (op.ContainsKey("element")) {
                                JArray autoids = (JArray)op["element"]["autoids"];
                                int delta = (int)op["delta"];
                                if_succeed = middle_click(autoids, ui, delta);

                            }
                            if (!if_succeed) fail_list.Add(op["type"]);
                            break;
                        case "FunctionKey":
                            functionKey(op["keydata"].ToString());
                            break;
                        case "MulitSelect":
                            if_succeed = drag(op, ui);
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "Drag":
                            if_succeed = drag(op, ui);
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        default:
                            break;
                    }
                    Thread.Sleep(500);  //todo
                }
                else{
                    fail_list.Add(op);
                }
            }   
            return fail_list;
        }

        ///复现click
        public bool click(JArray autoids, UIElement ui) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_click(x);
                return true;
            }
            return false;
        }

        ///复现double click
        public bool double_click(JArray autoids, UIElement ui) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_double_click(x);
                return true;
            }
            return false;
        }
        
        public bool middle_click(JArray autoids, UIElement ui, int delta) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids, ui);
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
            try {
                element.SetFocus();
                setfocus = true;
            } catch {
            }
            
            bool invoke = false;
            if (!setfocus) {
                try {
                    object invokePattern;
                    if (element.TryGetCurrentPattern(InvokePattern.Pattern, out invokePattern)) {
                        ((InvokePattern)invokePattern).Invoke();
                        invoke = true;
                    }
                } catch {
                }
            }
            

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

                ///复现click一次
=======
﻿using System;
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

namespace WinEvents
{
    class ShowEvent
    {
        [System.Runtime.InteropServices.DllImport("user32")]
        private static extern int mouse_event(int dwFlags, int dx, int dy, int dwData, int dwExtraInfo);
        [DllImport("user32.dll", EntryPoint = "SetCursorPos")]
        private static extern int SetCursorPos(int x, int y);
        const int MOUSEEVENTTF_LEFTDOWN = 0x0002;
        const int MOUSEEVENTTF_LEFTUP = 0x0004;
        const int MOUSEEVENTTF_RIGHTDOWN = 0x0008;
        const int MOUSEEVENTTF_RIGHTUP = 0x0010;
        const int MOUSEEVENTTF_ABSOLUTE = 0x8000;
        const int MOUSEEVENTF_WHEEL = 0x800;

        [DllImport("User32.dll", EntryPoint = "FindWindow")]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        static extern void SwitchToThisWindow(IntPtr hWnd, bool turnOn);

        [DllImport("shell32.dll", EntryPoint = "ShellExecute")]
        public static extern int ShellExecute(int hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();

        [DllImport("user32.dll", SetLastError=true)]
        static extern IntPtr GetThreadDesktop(uint dwThreadId);

        ///主函数
        ///返回复现失败的操作list
        public JArray showevent(JArray list, UIElement ui) {
            //复现失败的操作list
            JArray fail_list= new JArray();
            foreach (JObject op in list) {
                bool if_succeed = false;
                if (op["type"] != null) {
                    Console.WriteLine("replay " + op["type"]);
                    try {
                        //调出操作前的的topwindow
                        if (op.ContainsKey("element") && op["element"] != null && op["element"]["path"] != null && op["element"]["path"].ToString() == "Desktop"){    
                            //topwindow是桌面，特殊处理
                            windowFocusChange(true, null, ui);
                        }
                        else if (op.ContainsKey("top_window") && op["top_window"] != null && (JArray)op["top_window"]["autoids"] != null) { 
                            //一般情况：topwindow不是桌面时
                            JArray autoids_top = (JArray)op["top_window"]["autoids"];
                            bool topwindow_flag = windowFocusChange(false, autoids_top, ui);
                        }
                    } catch { } 
                    
                    //根据操作类型进行复现
                    //TODO 复现MulitSelect
                    switch (op["type"].ToString()){
                        case "Copy":
                            if_succeed = copy(op, ui);
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "Paste":
                            if_succeed = paste(op, op["data"].ToString(), ui);
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "Click":
                            if (op.ContainsKey("element")) {
                                JArray autoids = (JArray)op["element"]["autoids"];
                                if_succeed = click(autoids, ui);
                               
                            }
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "DoubleClick":
                            if (op.ContainsKey("element")) {
                                JArray autoids = (JArray)op["element"]["autoids"];
                                if_succeed = double_click(autoids, ui);
                            }
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "Save":
                            save();
                            break;
                        case "WindowFocusChange":
                            if (op["data"] != null)
                            {
                                if(op["data"] is JArray){
                                    JArray autoids_ = (JArray)op["data"];
                                    if_succeed = windowFocusChange(false,autoids_, ui);
                                }
                                else{
                                     if_succeed = windowFocusChange(true,null, ui);
                                }   
                               
                            }
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "WindowOpen":
                            string path = op["data"].ToString();
                            if_succeed = windowOpen(path);
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "WindowClose":
                            if ((JObject)op["element"] != null && (JArray)op["element"]["autoids"] != null)
                            {
                                JArray autoids2 = (JArray)op["element"]["autoids"];
                                if_succeed = windowClose(autoids2, ui);

                            }
                            if (!if_succeed) fail_list.Add(op);
                            break;
                         case "RightClick":
                            if ((JObject)op["element"] != null && (JArray)op["element"]["autoids"] != null)
                            {
                                JArray autoids3 = (JArray)op["element"]["autoids"];
                                if_succeed = rightClick(autoids3, ui);

                            }
                            else if (op["data"] != null && op["data"].ToString() != "")
                            {
                                 string name_ = op["data"].ToString();
                                 if_succeed = rightClick(name_, ui);
                            }
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "TextInput":
                            if((JObject)op["element"] != null && op["data"].ToString() != null && (JArray)op["element"]["autoids"] != null)
                            {
                                JArray autoids4 = (JArray)op["element"]["autoids"];
                                string current_text = op["data"].ToString();
                                if_succeed=textInput(current_text,autoids4,ui);
                            }
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "Enter":
                            enter();
                            break;
                        case "MiddleClick":
                            if (op.ContainsKey("element")) {
                                JArray autoids = (JArray)op["element"]["autoids"];
                                int delta = (int)op["delta"];
                                if_succeed = middle_click(autoids, ui, delta);

                            }
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "FunctionKey":
                            functionKey(op["keydata"].ToString());
                            break;
                        case "MulitSelect":
                            if_succeed = drag(op, ui);
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        case "Drag":
                            if_succeed = drag(op, ui);
                            if (!if_succeed) fail_list.Add(op);
                            break;
                        default:
                            break;
                    }
                    Thread.Sleep(500);  //todo
                }
                else{
                    fail_list.Add(op);
                }
            }   
            return fail_list;
        }

        ///复现click
        public bool click(JArray autoids, UIElement ui) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_click(x);
                return true;
            }
            return false;
        }

        ///复现double click
        public bool double_click(JArray autoids, UIElement ui) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_double_click(x);
                return true;
            }
            return false;
        }
        
        public bool middle_click(JArray autoids, UIElement ui, int delta) {
            if (autoids == null) return false;
            AutomationElement x = findElementByAutoIds(autoids, ui);
            x = findElementContainsScrollBar(x);
            if (x != null) {
                do_middle_click(x, delta);
                return true;
            }
            return false;
        }


        ///复现click一次
        public void do_click(AutomationElement element) {
            bool invoke = false;
            try {
                object invokePattern;
                if (element.TryGetCurrentPattern(InvokePattern.Pattern, out invokePattern)) {
                    ((InvokePattern)invokePattern).Invoke();
                    invoke = true;
                }
            } catch {
            }

            if (!invoke) {
                int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
                int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
                SetCursorPos(dx, dy);
                SetCursorPos(dx, dy);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            }
            return;
        }

                ///复现click一次
>>>>>>> meiyu
        public bool drag(JObject op, UIElement ui) {
            try
            {
                if (op["to_element"]["autoids"][1]["autoid"].ToString() == "Grid")
                {
                    //如果为excel表格
                    JArray autoids = (JArray)op["to_element"]["autoids"];
                    JArray from_autoids = (JArray)op["from_element"]["autoids"];
                    string current_text = op["data"].ToString();
                    AutomationElement x = findElementByAutoIds(autoids, ui);
                    AutomationElement from_x = findElementByAutoIds(from_autoids, ui);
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
            UIElement ui = new UIElement();
            ui.highlight(element);
            ui.highlight(to);
            Console.WriteLine("element do drag");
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

        ///复现middle click
        public void do_middle_click(AutomationElement element, int delta) {
            int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
            int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);

            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTF_WHEEL, 0, 0, delta, 0);
            return;
        }

        ///复现copy
        public bool copy(JObject op, UIElement ui) {
            AutomationElement x = findElementByAutoIds((JArray)op["element"]["autoids"], ui);
            if (x != null) {
                do_click(x);
                SendKeys.SendWait("^c");
                return true;
            }
            return false;
        }

        ///复现paste
        public bool paste(JObject op, string content, UIElement ui) {
            AutomationElement x = findElementByAutoIds((JArray)op["element"]["autoids"], ui);
            if (x != null) {
                do_click(x);
                SendKeys.SendWait("^v");
                return true;
            }
            return false;
        }

        ///通过autoids查找目标元素，定期刷新
        public AutomationElement findElementByAutoIds(JArray autoids, UIElement ui) {
            AutomationElement res = null;
            Task tryFindElement = Task.Run(() => { res = tryFindElementByAutoIds(autoids, ui); });
            int count_try = 0;
            while (res == null && count_try < 5) {
                tryFindElement.Wait();
                count_try += 1;
                Thread.Sleep(500);
                tryFindElement = Task.Run(() => { res = tryFindElementByAutoIds(autoids, ui); });
            }
            if (count_try <= 5)
                return res;
            return null;
        }

        ///通过autoids查找目标元素
        public AutomationElement tryFindElementByAutoIds(JArray autoids, UIElement ui=null) {
            AutomationElement x = AutomationElement.RootElement;
            int max_len = 5;
            bool is_root = true;
            for (int i = autoids.Count() - 1; i >= 0; i--) {
                if (i < autoids.Count() - 1) {
                    max_len = 1;
                    is_root = false;
                }
                JObject element = (JObject)autoids[i];
                //找同时符合name、autoid、classname的
                AutomationElement y = null;
                Task findall = Task.Run(() =>{
                          y = FindTreeViewDescendants(x, 1, element["name"].ToString(), element["autoid"].ToString(), element["classname"].ToString(), max_len, is_root);                        
                });
                TimeSpan ts = TimeSpan.FromMilliseconds(3000);
                if (findall.Wait(ts)==true &&  y != null) {
                        x = y;
                        continue;
                }  
                //如果前几级元素没找到，继续找下一级
                //如果最后一级元素没有找到，就视作查找失败
                //v,if(i==0)
                    x=null;
                break;
            }
            return x;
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
        AutomationElement tryFindWindowByAutoIds(JObject autoids, UIElement ui)
        {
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
        bool windowFocusChange(JArray autoids_, UIElement ui)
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
            AutomationElement window = tryFindWindowByAutoIds(autoids, ui);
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
                    SwitchToThisWindow(handle, true);
                    return true;
                }
            }
            return false;
        }

        ///复现 windowOpen
        bool windowOpen(string path)
        {
            int val = ShellExecute((int)IntPtr.Zero, "Open", path, "", "", 1);
            if (val < 32)
                return false;
            return true;
        }

        ///复现 windowClose
        bool windowClose(JArray autoids_, UIElement ui)
        {
            JObject autoids = null;
            try
            {
                autoids = (JObject)autoids_[0];
            }
            catch
<<<<<<< HEAD
            {
                return false;
            }
            AutomationElement window = tryFindWindowByAutoIds(autoids, ui);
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

        ///复现RightClick
        bool rightClick(JArray autoids, UIElement ui)
        {
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_rightclick(x);
                return true;
            }
            return false;
        }

         bool rightClick(string name_, UIElement ui)
         {

            AutomationElement x = tryFindDesktopElement(name_);
            if (x != null) {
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

        ///复现TextInput
        public bool textInput(string current_text, JArray autoids, UIElement ui)
        {
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                object textPattern = null;
                if (x.TryGetCurrentPattern(TextPattern.Pattern, out textPattern)) {
                    //x.SetFocus();
                    do_click(x);
                    ((TextPattern)textPattern).DocumentRange.Select();
                    SendKeys.SendWait("{BACKSPACE}");
                } else {
                    do_click(x);
                }
                
                // todo: 剪切板中其它数据格式
                string backup = Clipboard.GetText();
                if (backup == null) { backup = ""; }

                //if(current_text != null)
                    Clipboard.SetText(current_text);
                SendKeys.SendWait("^v");

                //if(backup != null)
                    Clipboard.SetText(backup);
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
        private AutomationElement FindTreeViewDescendants(AutomationElement rootElement, int treeviewIndex, string target_name, string target_autoid, string target_classname, int max_depth, bool is_root = false) { 
            if (rootElement == null)
                return null;
             //三个条件都为空时
            if(target_name=="" && target_autoid=="" && target_classname=="")
                return null;
            //Console.WriteLine(treeviewIndex + " " + rootElement.Current.Name);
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
                    if(flag) 
                        return rootElement;

                } catch { }
            }
            

            if (treeviewIndex > max_depth) { // 规定最大查找深度
                return null;
            }

            AutomationElement elementNode = TreeWalker.ControlViewWalker.GetFirstChild(rootElement);

            while (elementNode != null) {
                try {
                    //Console.WriteLine(treeviewIndex + " " + elementNode.Current.Name);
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
                    if(flag) 
                        return elementNode;

                } catch { }
                
                var res = FindTreeViewDescendants(elementNode, treeviewIndex + 1, target_name, target_autoid, target_classname, max_depth);
                if (res != null) {
                    return res;
                }
                elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);

            }
            return null;
        }
    }
}
=======
            {
            }

            if (!invoke)
            {
                int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
                int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
                int to_dx = (int)(to.Current.BoundingRectangle.Left + to.Current.BoundingRectangle.Right) / 2;
                int to_dy = (int)(to.Current.BoundingRectangle.Top + to.Current.BoundingRectangle.Bottom) / 2;
                SetCursorPos(dx, dy);
                SetCursorPos(dx, dy);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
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

        ///复现middle click
        public void do_middle_click(AutomationElement element, int delta) {
            int dx = (int)(element.Current.BoundingRectangle.Left + element.Current.BoundingRectangle.Right) / 2;
            int dy = (int)(element.Current.BoundingRectangle.Top + element.Current.BoundingRectangle.Bottom) / 2;
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);

            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTF_WHEEL, 0, 0, delta, 0);
            return;
        }

        ///复现copy
        public bool copy(JObject op, UIElement ui) {
            AutomationElement x = findElementByAutoIds((JArray)op["element"]["autoids"], ui);
            if (x != null) {
                do_click(x);
                SendKeys.SendWait("^C");
                return true;
            }
            return false;
        }

        ///复现paste
        public bool paste(JObject op, string content, UIElement ui) {
            AutomationElement x = findElementByAutoIds((JArray)op["element"]["autoids"], ui);
            if (x != null) {
                do_click(x);
                SendKeys.SendWait(content);
                return true;
            }
            return false;
        }

        ///通过autoids查找目标元素，定期刷新
        public AutomationElement findElementByAutoIds(JArray autoids, UIElement ui) {
            AutomationElement res = null;
            Task tryFindElement = Task.Run(() => { res=tryFindElementByAutoIds(autoids, ui); });
            int count_try = 0;
            while (res == null && count_try < 5) {
                tryFindElement.Wait();
                count_try += 1;
                tryFindElement = Task.Run(() => { res = tryFindElementByAutoIds(autoids, ui); });
            }
            if (count_try <= 5)
                return res;
            return null;
        }

        ///通过autoids查找目标元素
        public AutomationElement tryFindElementByAutoIds(JArray autoids, UIElement ui=null) {
            AutomationElement x = AutomationElement.RootElement;
            int max_len = 5;
            bool is_root = true;
            for (int i = autoids.Count() - 1; i >= 0; i--) {
                if (i < autoids.Count() - 1) {
                    max_len = 1;
                    is_root = false;
                }
                JObject element = (JObject)autoids[i];
                //找同时符合name、autoid、classname的
                AutomationElement y = null;
                Task findall = Task.Run(() =>{
                          y = FindTreeViewDescendants(x, 1, element["name"].ToString(), element["autoid"].ToString(), element["classname"].ToString(), max_len, is_root);                        
                });
                TimeSpan ts = TimeSpan.FromMilliseconds(3000);
                if (findall.Wait(ts)==true &&  y != null) {
                        x = y;
                        continue;
                }  
                //如果前几级元素没找到，继续找下一级
                //如果最后一级元素没有找到，就视作查找失败
                //v,if(i==0)
                    x=null;
                break;
            }
            return x;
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
        AutomationElement tryFindWindowByAutoIds(JObject autoids, UIElement ui)
        {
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
        bool windowFocusChange(bool isDesktop, JArray autoids_, UIElement ui)
        {
            if(!isDesktop)  //切换到指定窗口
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
                AutomationElement window = tryFindWindowByAutoIds(autoids, ui);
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
                        SwitchToThisWindow(handle, true);
                        return true;
                    }
                }
                return false;
            }
            else    //切换到桌面
            {
                 IntPtr handle = GetThreadDesktop(GetCurrentThreadId());
                 SwitchToThisWindow(handle,true);
                 return true;
            }
        }

        ///复现 windowOpen
        bool windowOpen(string path)
        {
            int val = ShellExecute((int)IntPtr.Zero, "Open", path, "", "", 1);
            if (val < 32)
                return false;
            return true;
        }

        ///复现 windowClose
        bool windowClose(JArray autoids_, UIElement ui)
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
            AutomationElement window = tryFindWindowByAutoIds(autoids, ui);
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

        ///复现RightClick
        bool rightClick(JArray autoids, UIElement ui)
        {
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_rightclick(x);
                return true;
            }
            return false;
        }

         bool rightClick(string name_, UIElement ui)
         {

            AutomationElement x = tryFindDesktopElement(name_);
            if (x != null) {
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

        ///复现TextInput
        public bool textInput(string current_text, JArray autoids, UIElement ui)
        {
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                object textPattern = null;
                if (x.TryGetCurrentPattern(TextPattern.Pattern, out textPattern)) {
                    //x.SetFocus();
                    do_click(x);
                    ((TextPattern)textPattern).DocumentRange.Select();
                    SendKeys.SendWait("{BACKSPACE}");
                } else {
                    do_click(x);
                }
                
                // todo: 剪切板中其它数据格式
                string backup = Clipboard.GetText();
                if (backup == null) { backup = ""; }

                //if(current_text != null)
                    Clipboard.SetText(current_text);
                SendKeys.SendWait("^v");

                //if(backup != null)
                    Clipboard.SetText(backup);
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
        private AutomationElement FindTreeViewDescendants(AutomationElement rootElement, int treeviewIndex, string target_name, string target_autoid, string target_classname, int max_depth, bool is_root = false) { 
            if (rootElement == null)
                return null;
             //三个条件都为空时
            if(target_name=="" && target_autoid=="" && target_classname=="")
                return null;
            //Console.WriteLine(treeviewIndex + " " + rootElement.Current.Name);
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
                    if(flag) 
                        return rootElement;

                } catch { }
            }
            

            if (treeviewIndex > max_depth) { // 规定最大查找深度
                return null;
            }

            AutomationElement elementNode = TreeWalker.ControlViewWalker.GetFirstChild(rootElement);

            while (elementNode != null) {
                try {
                    //Console.WriteLine(treeviewIndex + " " + elementNode.Current.Name);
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
                    if(flag) 
                        return elementNode;

                } catch { }
                
                var res = FindTreeViewDescendants(elementNode, treeviewIndex + 1, target_name, target_autoid, target_classname, max_depth);
                if (res != null) {
                    return res;
                }
                elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);

            }
            return null;
        }
    }
}
>>>>>>> meiyu
