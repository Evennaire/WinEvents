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

namespace WinEvents
{
    class ShowEvent
    {
        public bool showevent(OperationList op_list_, UIElement ui)
        {
            Debug.WriteLine("showevent");
            JArray list = op_list_.op_list;
            string copy_text = "";
            foreach(JObject op in list)
            {
                //复制操作
                if (op["type"].ToString() == "Copy")
                {
                    copy_text = op["data"].ToString();
                }
                //复制操作
                if (op["type"].ToString() == "Paste")
                {
                    paste(op, copy_text,ui);
                }
            }
            return true;
        }

        public void paste(JObject op, string content, UIElement ui)
        {
            AutomationElement x = AutomationElement.RootElement;
            JArray element_list = (JArray)op["element"];
            /*var windows = ui.getVisibleWindowElements();
            AutomationElement search=null;
            JArray parents = (JArray)op["parent"];
            string id1 = parents[2]["autoid"].ToString(); string id2 = parents[1]["autoid"].ToString(); string id3 = parents[0]["autoid"].ToString();
            string id4= op["position"].ToString();
            var condition1 = new PropertyCondition(AutomationElement.AutomationIdProperty,id1);
            foreach (AutomationElement window in windows)
            {
                if (window.Current.Name.Contains("xlsx") )
                {
                    search = window;
                    break;
                }
            }
            if (search == null) { Debug.WriteLine("window not found"); return; }
            var condition2 = new PropertyCondition(AutomationElement.AutomationIdProperty, id2);
            search = search.FindFirst(TreeScope.Descendants, condition2);
            var condition3 = new PropertyCondition(AutomationElement.AutomationIdProperty, id3);
            search = search.FindFirst(TreeScope.Descendants, condition3);
            var condition4 = new PropertyCondition(AutomationElement.AutomationIdProperty, id4);
            search = search.FindFirst(TreeScope.Descendants, condition4);
            if (search != null)
            {
                object patternObj;
                if (search.TryGetCurrentPattern(InvokePattern.Pattern, out patternObj))
                {
                    var clickPattern = (InvokePattern)patternObj;
                    clickPattern.Invoke();
                } 
                search.SetFocus();
                Debug.WriteLine("paste to",search.Current.Name);
                SendKeys.SendWait("^{HOME}"); // Move to start of control
                SendKeys.SendWait("{DEL}");  // Delete selection
                SendKeys.SendWait(content);
            }*/
        }
    }
}
