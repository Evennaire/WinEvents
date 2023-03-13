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

        static public void thread_run(List<JObject> ui_list, int event_index) {
            Thread.Sleep(200);
            Task task = Task.Run(() => {
                var element_arr = AutomationTree.cache_uitree(event_index);
                AutomationTree.record_uitree_run(element_arr, ui_list, event_index);
            });
            if (!task.Wait(TimeSpan.FromMilliseconds(2000))) {
                Console.WriteLine("RECORD thread timeout");
            }
            
        }

        static public IUIAutomationElementArray cache_uitree(int event_idx) {
            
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
            if (top_window == null) return null;
            try {
                Process p = Process.GetProcessById(top_window.CurrentProcessId);
                string process_name = p.ProcessName;
                string title = p.MainWindowTitle;
                if (process_name == "chrome" || title == "PCHelper") return null;
                if (top_window == null) return null;
            } catch { return null; }
            


            // cache top window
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

            IUIAutomationElementArray element_arr = null;
            try {
                element_arr = top_window.FindAllBuildCache(TreeScope.TreeScope_Element, condition, request);
            } catch (Exception e) { Console.WriteLine(e.Message); }
            
            if (element_arr == null || element_arr.Length == 0) return null;



            return element_arr;
            // record
            //record_uitree_run(element_arr, uitree_arr, event_idx);


            
        }

        public static void record_uitree_run(IUIAutomationElementArray element_arr, List<JObject> uitree_arr, int event_idx) {
            if (element_arr == null) return;
            Stopwatch alltime = new Stopwatch();
            alltime.Start();

            JObject uitree = new JObject();
            uitree.Add("type", "accessibility");
            
            try {
                Console.WriteLine("RECORD uitree " + element_arr.GetElement(0).CachedName + " RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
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

            alltime.Stop();
            TimeSpan tt = alltime.Elapsed;
            double at = tt.TotalMilliseconds;
            Console.WriteLine("RECORD total run time: " + at.ToString());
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
                obj.Add("control_type", getControlTypeStringbyId(element.CachedControlType));// ref: UIA_ControlTypeIds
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

        public static string getControlTypeStringbyId(int id) {
            string type = "";
            switch (id) {
                case 50000:
                    type = "Button";
                    break;
                case 50001:
                    type = "Calendar";
                    break;
                case 50002:
                    type = "CheckBox";
                    break;
                case 50003:
                    type = "ComboBox";
                    break;
                case 50004:
                    type = "Edit";
                    break;
                case 50005:
                    type = "Hyperlink";
                    break;
                case 50006:
                    type = "Image";
                    break;
                case 50007:
                    type = "ListItem";
                    break;
                case 50008:
                    type = "List";
                    break;
                case 50009:
                    type = "Menu";
                    break;
                case 50010:
                    type = "MenuBar";
                    break;
                case 50011:
                    type = "MenuItem";
                    break;
                case 50012:
                    type = "ProgressBar";
                    break;
                case 50013:
                    type = "RadioButton";
                    break;
                case 50014:
                    type = "ScrollBar";
                    break;
                case 50015:
                    type = "Slider";
                    break;
                case 50016:
                    type = "Spinner";
                    break;
                case 50017:
                    type = "StatusBar";
                    break;
                case 50018:
                    type = "TabControl";
                    break;
                case 50019:
                    type = "TabItem";
                    break;
                case 50020:
                    type = "Text";
                    break;
                case 50021:
                    type = "ToolBar";
                    break;
                case 50022:
                    type = "ToolTip";
                    break;
                case 50023:
                    type = "Tree";
                    break;
                case 50024:
                    type = "TreeItem";
                    break;
                case 50025:
                    type = "Custom";
                    break;
                case 50026:
                    type = "Group";
                    break;
                case 50027:
                    type = "Thumb";
                    break;
                case 50028:
                    type = "DataGrid";
                    break;
                case 50029:
                    type = "DataItem";
                    break;
                case 50030:
                    type = "Document";
                    break;
                case 50031:
                    type = "SplitButton";
                    break;
                case 50032:
                    type = "Window";
                    break;
                case 50033:
                    type = "Pane";
                    break;
                case 50034:
                    type = "Header";
                    break;
                case 50035:
                    type = "HeaderItem";
                    break;
                case 50036:
                    type = "Table";
                    break;
                case 50037:
                    type = "TitleBar";
                    break;
                case 50038:
                    type = "Separator";
                    break;
                case 50039:
                    type = "SemanticZoom";
                    break;
                case 50040:
                    type = "AppBar";
                    break;
                default:
                    type = "Unknown";
                    break;
            }
            return type;
        }
    }
}
