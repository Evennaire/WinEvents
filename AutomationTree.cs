using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UIAutomationClient;

namespace WinEvents {
    public class AutomationTree {

        static CUIAutomation cui = new CUIAutomation();

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", EntryPoint = "GetParent")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        public static string getText(IUIAutomationElement element) {
            string text = null;
            try {
                if (element != null) {
                    var textPattern = element.GetCachedPattern(UIA_PatternIds.UIA_TextPatternId);
                    var valuePattern = element.GetCachedPattern(UIA_PatternIds.UIA_ValuePatternId);
                    if (textPattern != null) {
                        var textpattern = (IUIAutomationTextPattern)textPattern;
                        text = textpattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
                    } else if (valuePattern != null) {
                        var valuepattern = (IUIAutomationValuePattern)valuePattern;
                        text = valuepattern.CurrentValue;
                    } else {
                        text = ""; //element.CachedName;
                    }
                    return text;
                }
            } catch (COMException) {
            } catch (Exception) {
            }
            return text;
        }

        static public void record_uitree(List<JObject> uitree_arr, int event_idx) {
            Thread.Sleep(100);
            Stopwatch alltime = new Stopwatch();
            alltime.Start();

            string this_frame = UITree.capture_screen(event_idx);

            // get top window
            IntPtr handle = GetForegroundWindow();
            while (true) {
                IntPtr parent = GetParent(handle);
                if (parent != IntPtr.Zero) {
                    handle = parent;
                } else break;
            }
            IUIAutomationElement top_window = null;
            if (handle != null && handle != IntPtr.Zero) {
                try {
                    top_window = cui.ElementFromHandle(handle);
                } catch { }
            }

            // check top window
            if (top_window == null) return;
            Process p = Process.GetProcessById(top_window.CurrentProcessId);
            string process_name = p.ProcessName;
            //string title = p.MainWindowTitle;
            if (process_name == "chrome") return;
            if (top_window == null) return;


            // record
            record_uitree_run(top_window, uitree_arr, event_idx);


            alltime.Stop();
            TimeSpan tt = alltime.Elapsed;
            double at = tt.TotalMilliseconds;
            Console.WriteLine("RECORD total run time: " + at.ToString());
        }

        public static void record_uitree_run(IUIAutomationElement top_window, List<JObject> uitree_arr, int event_idx) {

            IUIAutomationCacheRequest request = cui.CreateCacheRequest();
            request.TreeScope = TreeScope.TreeScope_Element | TreeScope.TreeScope_Descendants;
            request.AddProperty(UIA_PropertyIds.UIA_NamePropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_ClassNamePropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_AutomationIdPropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_ControlTypePropertyId);
            request.AddProperty(UIA_PropertyIds.UIA_BoundingRectanglePropertyId);
            request.AddPattern(UIA_PatternIds.UIA_TextPatternId);
            request.AddPattern(UIA_PatternIds.UIA_ValuePatternId);

            IUIAutomationCondition condition = cui.CreateTrueCondition();

            IUIAutomationElementArray element_arr = top_window.FindAllBuildCache(TreeScope.TreeScope_Element, condition, request);
            //Console.WriteLine("cached element num: " + element_arr.Length);
            if (element_arr.Length == 0) return;

            JObject uitree = new JObject();
            uitree.Add("type", "accessibility");
            Console.WriteLine("RECORD uitree " + element_arr.GetElement(0).CachedName + " RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
            try {
                dump_element_info(element_arr.GetElement(0), ref uitree);
                record_uitree_recursively_cache(element_arr.GetElement(0), 1, ref uitree);
            } catch {
                uitree.RemoveAll();
            }

            JObject uitree_obj = new JObject();
            uitree_obj.Add("event_index", event_idx);
            uitree_obj.Add("uitree", uitree);
            uitree_arr.Add(uitree_obj);
            Console.WriteLine("RECORD uitree end " + Thread.CurrentThread.ManagedThreadId.ToString());
        }

        public static void record_uitree_recursively_cache(IUIAutomationElement node, int level, ref JObject obj) {
            IUIAutomationElementArray children = node.GetCachedChildren();
            if (children == null) return;

            JArray children_array = new JArray();
            for (int i = 0; i < children.Length; i++) {
                IUIAutomationElement child = children.GetElement(i);

                JObject obj_child = new JObject();
                dump_element_info(child, ref obj_child);
                record_uitree_recursively_cache(child, level + 1, ref obj_child);
                children_array.Add(obj_child);
            }
            obj.Add("children", children_array);

        }

        public static void dump_element_info(IUIAutomationElement element, ref JObject obj) {
            if (element != null) {
                obj.Add("name", element.CachedName);
                obj.Add("classname", element.CachedClassName);
                obj.Add("autoid", element.CachedAutomationId);
                obj.Add("control_type", element.CachedControlType);//todo: UIA_ControlTypeIds
                obj.Add("left", element.CachedBoundingRectangle.left);
                obj.Add("right", element.CachedBoundingRectangle.right);
                obj.Add("top", element.CachedBoundingRectangle.top);
                obj.Add("bottom", element.CachedBoundingRectangle.bottom);
                string text = "";
                try {
                    text = getText(element);
                } catch { }
                obj.Add("text", text);
            }
        }
    }
}
