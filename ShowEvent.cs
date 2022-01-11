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


        public bool showevent(OperationList op_list_, UIElement ui) {
            JArray list = op_list_.op_list;
            string copy_text = "";
            foreach(JObject op in list) {
                //复制操作
                switch (op["type"].ToString()) {
                    case "Copy":
                        copy_text = op["data"].ToString();
                        break;
                    case "Paste":
                        paste(op, copy_text, ui);
                        break;
                    case "Click":
                        Console.WriteLine(op);
                        if (op.ContainsKey("element")) {
                            JArray autoids = (JArray)op["element"]["autoids"];
                            click(autoids, ui);
                        }
                        break;
                    default:
                        break;
                }
            }
            return true;
        }

        public void click(JArray autoids, UIElement ui) {
            AutomationElement x = findElementByAutoIds(autoids, ui);
            if (x != null) {
                do_click(x);
            }
        }

        public void do_click(AutomationElement element)
        {
            int dx = (int)(element.Current.BoundingRectangle.Left+element.Current.BoundingRectangle.Right)/2;
            int dy = (int)(element.Current.BoundingRectangle.Top+element.Current.BoundingRectangle.Bottom)/2;
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            return;
        }

         public void do_click(int dx, int dy)
        {
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            return;
        }


        public void paste(JObject op, string content, UIElement ui) {
            Debug.WriteLine("paste");
            AutomationElement x = findElementByAutoIds((JArray)op["element"], ui);
            if (x != null) {
                do_click(x);
                SendKeys.SendWait(content);
            }
        }

        public AutomationElement findElementByAutoIds(JArray autoids, UIElement ui) {
            AutomationElement x = AutomationElement.RootElement;
            for (int i = autoids.Count()-1; i >= 0; i--) {
                JObject element = (JObject)autoids[i];
                //按autoid、name、classname的优先级进行定位
                if (element["name"].ToString() != "") {
                    Debug.WriteLine("find name");
                    var condition = new PropertyCondition(AutomationElement.NameProperty, element["name"].ToString());
                    AutomationElement y = x.FindFirst(TreeScope.Descendants, condition);
                    if (y != null) {
                        x = y;
                        Debug.WriteLine("find element(n):", x.Current.Name.ToString());
                        continue;
                    }
                }
                if (element["autoid"].ToString() != "") {
                    Debug.WriteLine("find autoid");
                    var condition = new PropertyCondition(AutomationElement.AutomationIdProperty, element["autoid"].ToString());
                    AutomationElement y = x.FindFirst(TreeScope.Descendants, condition);
                    if (y != null) {
                        x = y;
                        Debug.WriteLine("find element(a):", x.Current.AutomationId.ToString());
                        continue;
                    }
                }
                if (element["classname"].ToString() != "") {
                    Debug.WriteLine("find class");
                    var condition = new PropertyCondition(AutomationElement.ClassNameProperty, element["classname"].ToString());
                    AutomationElement y = x.FindFirst(TreeScope.Element, condition);
                    if (y == null) y = x.FindFirst(TreeScope.Descendants, condition);
                    if (y != null) {
                        x = y;
                        Debug.WriteLine("find element(c):", x.Current.ClassName.ToString());
                        continue;
                    }
                }
                x = null;
                Debug.WriteLine("element not found:");
                Debug.WriteLine(i);
                break;
            }
            return x;
        }
    }
}
