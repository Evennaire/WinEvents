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
        const int MOUSEEVENTTF_ABSOLUTE = 0x8000;
        

        ///主函数
        ///返回复现失败的操作list
        public JArray showevent(OperationList op_list_, UIElement ui) {
            JArray list = op_list_.op_list;
            string copy_text = "";
            //复现失败的操作list
            JArray fail_list= new JArray();
            bool if_succeed=false;
            foreach(JObject op in list) {
                switch (op["type"].ToString()) {
                    case "Copy":
                        copy_text = op["data"].ToString();
                        break;
                    case "Paste":
                        if_succeed=paste(op, copy_text, ui);
                        if(!if_succeed) fail_list.Add(op);
                        break;
                    case "Click":
                        Console.WriteLine(op);
                        if (op.ContainsKey("element")) {
                            JArray autoids = (JArray)op["element"]["autoids"];
                            if_succeed=click(autoids, ui);
                            if(!if_succeed) fail_list.Add(op);
                        }
                        break;
                    case "WindowFocusChange":
                        JArray autoids_ = (JArray)op["element"]["autoids"];
                        if_succeed=windowFocusChange(autoids_, ui);
                        if(!if_succeed) fail_list.Add(op);
                         break;
                    default:
                        break;
                }
            }
            return fail_list;
        }

        ///复现click
        public bool click(JArray autoids, UIElement ui) {
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_click(x);
                return true;
            }
            return false;
        }

        ///复现click一次
        public void do_click(AutomationElement element)
        {
            int dx = (int)(element.Current.BoundingRectangle.Left+element.Current.BoundingRectangle.Right)/2;
            int dy = (int)(element.Current.BoundingRectangle.Top+element.Current.BoundingRectangle.Bottom)/2;
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Debug.WriteLine(element.Current.Name.ToString(),"click");
            return;
        }

        ///复现click一次
         public void do_click(int dx, int dy)
        {
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Debug.WriteLine("click");
            return;
        }

        ///复现paste
        public bool paste(JObject op, string content, UIElement ui) {
            AutomationElement x = findElementByAutoIds((JArray)op["element"], ui);
            if (x != null) {
                do_click(x);
                SendKeys.SendWait(content);
                return true;
            }
            return false;
        }

        ///查找目标元素，定期刷新
        public AutomationElement findElementByAutoIds(JArray autoids, UIElement ui) {
            Task tryFindElement= Task.Run( () => { tryFindElementByAutoIds(autoids,ui); });
            int count_try=1;
            while (!tryFindElement.Wait(1000) && count_try<=5) //时间参数待修改
            {
                count_try+=1;
                tryFindElement = Task.Run( () => { tryFindElementByAutoIds(autoids,ui); });
            }
            if(count_try<=5)
                return tryFindElementByAutoIds(autoids,ui);
            return null;
        }

        ///查找目标元素
        public AutomationElement tryFindElementByAutoIds(JArray autoids, UIElement ui) {
            AutomationElement x = AutomationElement.RootElement;
            for (int i = autoids.Count()-1; i >= 0; i--) {
                JObject element = (JObject)autoids[i];
                //按name、autoid、classname的优先级进行定位
                if (element["name"].ToString() != "") {
                    var condition = new PropertyCondition(AutomationElement.NameProperty, element["name"].ToString());
                    AutomationElement y = x.FindFirst(TreeScope.Descendants, condition);
                    if (y != null) {
                        x = y;
                        continue;
                    }
                }
                if (element["autoid"].ToString() != "") {
                    var condition = new PropertyCondition(AutomationElement.AutomationIdProperty, element["autoid"].ToString());
                    AutomationElement y = x.FindFirst(TreeScope.Descendants, condition);
                    if (y != null) {
                        x = y;
                        continue;
                    }
                }
                if (element["classname"].ToString() != "") {
                    var condition = new PropertyCondition(AutomationElement.ClassNameProperty, element["classname"].ToString());
                    AutomationElement y = x.FindFirst(TreeScope.Element, condition);
                    if (y == null) y = x.FindFirst(TreeScope.Descendants, condition);
                    if (y != null) {
                        x = y;
                        continue;
                    }
                }
                x = null;
                Debug.WriteLine(i,"element not found");
                break;
            }
            return x;
        }

        ///复现 windowFocusChange
        bool windowFocusChange(JArray autoids, UIElement ui){
            ///todo
            return false;
        }
    }
}
