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
            Console.WriteLine("showevent");
            JArray list = op_list_.op_list;
            string copy_text = "";
            foreach(JObject op in list)
            {
                //复制操作
                if (op["type"].ToString() == "Copy")
                {
                    copy_text = op["data"].ToString();
                    Console.WriteLine("Copy");
                    continue;
                }
                //复制操作
                if (op["type"].ToString() == "Paste")
                {
                    Console.WriteLine("Paste");
                    paste(op, copy_text,ui);
                    continue;
                }
            }
            return true;
        }

        public void paste(JObject op, string content, UIElement ui)
        {
            var windows = ui.getVisibleWindowElements();
            AutomationElement search=null;
            JArray parents = (JArray)op["parent"];
            string id1 = parents[2]["autoid"].ToString(); string id2 = parents[1]["autoid"].ToString(); string id3 = parents[0]["autoid"].ToString();
            string id4= op["position"].ToString();
            //debug
            Console.WriteLine("id1"); Console.WriteLine(id1);
            Console.WriteLine("id2"); Console.WriteLine(id2);
            Console.WriteLine("id3"); Console.WriteLine(id3);
            Console.WriteLine("id4"); Console.WriteLine(id4);

            foreach (AutomationElement window in windows)
            {
                if (window.Current.Name.Contains("xlsx") /*&& window.Current.AutomationId.Equals(id1)*/)
                {
                    search = window;
                    break;
                }
            }
            if (search == null) { Console.WriteLine("404"); return; }
            var condition2 = new PropertyCondition(AutomationElement.AutomationIdProperty, id2);
            search = search.FindFirst(TreeScope.Children, condition2);
            var condition3 = new PropertyCondition(AutomationElement.AutomationIdProperty, id3);
            search = search.FindFirst(TreeScope.Children, condition3);
            var condition4 = new PropertyCondition(AutomationElement.AutomationIdProperty, id4);
            search = search.FindFirst(TreeScope.Children, condition4);
            object patternObj;
            if (search != null)
            {
                if (search.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                {
                    var currentPattern = (ValuePattern)patternObj;
                    currentPattern.SetValue(content);
                }
            }
        }
    }
}
