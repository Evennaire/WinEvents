using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
//using System.Windows.Automation;
using UIAutomationClient;

namespace WinEvents {
    public class AutomationTree {

        static CUIAutomation cui = new CUIAutomation();

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", EntryPoint = "GetParent")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("User32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("User32.dll")]
        public static extern void ReleaseDC(IntPtr hwnd, IntPtr dc);

        public struct CursorPoint {
            public int X;
            public int Y;

            public CursorPoint(int x, int y) {
                X = x; Y = y;
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool GetPhysicalCursorPos(ref CursorPoint lpPoint);


        public static bool check_empty(IUIAutomationElement element) {
            string autoid = element.CurrentAutomationId;
            string name = element.CurrentName;
            string classname = element.CurrentClassName;
            return autoid == "" && name == "" && classname == "";
        }


        public static string getText(IUIAutomationElement element) {
            string text = null;
            try {
                if (element != null) {
                    var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                    var valuePattern = element.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId);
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
                text = "";
            } catch (Exception) {
                text = "";
            }
            return text;
        }



        public static string getTextCached(IUIAutomationElement element) {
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
                text = "";
            } catch (Exception) {
                text = "";
            }
            return text;
        }

        /*
        public static string getPath(AutomationElement element) {
            string path = "ERROR!";
            try {
                var window = GetParentWindow(element);
                TreeWalker walker = TreeWalker.ControlViewWalker;
                AutomationElement elementParent = walker.GetParent(element);
                //桌面文件
                if (elementParent != null && (elementParent.Current.Name == "桌面" || elementParent.Current.Name == "Desktop" || elementParent.Current.Name == "desktop")) {
                    return "Desktop";
                }
                if (window == null || window.Current.ClassName != "CabinetWClass") {
                    return null;
                }
                //文件夹中的文件
                var listItem = TreeWalker.ControlViewWalker.GetParent(element);
                if (listItem == null) { return path; }
                string name = listItem.Current.Name;

                var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ProgressBar);
                var progressBar = window.FindFirst(TreeScope.Descendants, condition);
                if (progressBar != null) {
                    condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Pane);
                    var pane = progressBar.FindFirst(TreeScope.Children, condition);
                    if (pane != null) {
                        condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ToolBar);
                        var toolBar = pane.FindFirst(TreeScope.Children, condition);
                        if (toolBar != null) {
                            path = toolBar.Current.Name;
                            path = path.Split(new char[] { ' ' })[1];
                            if (listItem != null) {
                                path = path + "\\" + listItem.Current.Name;
                            }
                            Console.WriteLine(path);
                        }
                    }
                }
                return path;
            } catch {
                return path;
            }
        }

        */

        public static JArray getAutoIds(IUIAutomationElement element) {
            //TryGetCurrentProperty; while? if-break
            JArray autoids = new JArray();
            try {
                string autoid = element.CurrentAutomationId;
                string name = element.CurrentName;
                string classname = element.CurrentClassName;
                string controltype = getControlTypeStringbyId(element.CurrentControlType);

                while (autoid != "" || name != "" || classname != "" || controltype != "") {
                    //if (autoid == null && name == null) break;
                    JObject temp = new JObject();
                    temp.Add("autoid", autoid);
                    temp.Add("name", name);
                    temp.Add("classname", classname);
                    temp.Add("control_type", controltype);
                    //temp.Add("text", getText(element));
                    temp.Add("left", element.CurrentBoundingRectangle.left);
                    temp.Add("right", element.CurrentBoundingRectangle.right);
                    temp.Add("top", element.CurrentBoundingRectangle.top);
                    temp.Add("bottom", element.CurrentBoundingRectangle.bottom);
                    //Console.WriteLine("{0}, {1}",temp["autoid"].ToString(), temp["name"].ToString());
                    autoids.Add(temp);

                    // 如果是window下的，则只记录到window层
                    if (controltype == getControlTypeStringbyId(UIA_ControlTypeIds.UIA_WindowControlTypeId)) {
                        break;
                    }

                    IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                    element = walker.GetParentElement(element);
                    if (element != null) {
                        autoid = element.CurrentAutomationId;
                        name = element.CurrentName;
                        classname = element.CurrentClassName;
                        controltype = getControlTypeStringbyId(element.CurrentControlType);
                    } else {
                        break;
                    }
                }
            } catch (Exception e){ 
                Console.WriteLine(e);
                return new JArray(); 
            }
            return autoids;
        }


        public static IUIAutomationElement getElementFromCursor(int x, int y) {
            CursorPoint cp = new CursorPoint(x, y);
            GetPhysicalCursorPos(ref cp);
            System.Windows.Point point = new System.Windows.Point(cp.X, cp.Y);
            IUIAutomationElement element = null;

            tagPOINT p = new tagPOINT();
            p.x = (int)point.X;
            p.y = (int)point.Y;
            try {
                element = cui.ElementFromPoint(p);
            } catch (COMException) {
                return null;
            } catch (TimeoutException) {
            } catch (Exception) {
            }


            //UIElement.highlight(element);
            return element;
        }

        public static IUIAutomationElement getFocusedElement() {
            IUIAutomationElement element = null;
            try {
                element = cui.GetFocusedElement();
            } catch (COMException) {
                //return null;
                Task.Factory.StartNew(() => { element = cui.GetFocusedElement(); }).Wait();
            } catch (ArgumentException) { } catch (Exception) { }


            return element;
        }


        public static IUIAutomationElement getElementInfoFromCursor(int x, int y, JObject element_obj, bool thread = false) {
            IUIAutomationElement element = getElementFromCursor(x, y);
            if (element == null) {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return null;
            }

            while (check_empty(element)) {
                IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                element = walker.GetParentElement(element);
            }


            

            element_obj.RemoveAll();
            element_obj.Add("text", getText(element));
            if (element_obj["text"].ToString() == "ERROR!") {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return null;
            }
            string path = null;//getPath(element);
            if (path != null) element_obj.Add("path", path);
            else element_obj.Add("path", "");
            //element_obj.Add("type", getType(element));
            element_obj.Add("autoids", getAutoIds(element));




            // 针对word特殊处理：获取点击了哪一段textRange，对每一段textrange进行排查
            if (element_obj["autoids"].Count() > 0
                && element_obj["autoids"][0]["autoid"].ToString() == "Body"
                && element_obj["autoids"][0]["control_type"].ToString() == "Edit") {
                
                var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                if (textPattern != null) {
                    IUIAutomationTextPattern textpattern = (IUIAutomationTextPattern)textPattern;
                    CursorPoint cp = new CursorPoint(x, y);
                    GetPhysicalCursorPos(ref cp);
                    System.Windows.Point point = new System.Windows.Point(cp.X, cp.Y);
                    tagPOINT p = new tagPOINT();
                    p.x = (int)point.X;
                    p.y = (int)point.Y;

                        
                    IUIAutomationTextRange range = textpattern.RangeFromPoint(p);
                    if (range != null) {
                        JObject range_obj = new JObject();
                        //range.Compare
                        dump_textrange_info(range, ref range_obj, 0);
                        p.x = (int)range_obj["left"];
                        p.y = (int)range_obj["top"];

                    }
                    
                    IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();
                    for (int i = 0; i < array.Length; i++) {
                        IUIAutomationTextRange range_i = array.GetElement(i);
                        
                        JObject range_obj = new JObject();
                        dump_textrange_info(range_i, ref range_obj, i);
                        //Console.WriteLine("comparing " + p.y + " to " + range_obj);
                        if (p.y+1 >= (int)range_obj["top"]
                            && p.y-1 <= (int)range_obj["bottom"]
                            && p.x+1 >= (int)range_obj["left"]
                            && p.x-1 <= (int)range_obj["right"]) {
                            //highlight(range_obj);
                            // 当前range作为element
                            element_obj["text"] = range_obj["text"];
                            ((JArray)element_obj["autoids"]).AddFirst(range_obj);

                            break;
                        }
                    }

                       



                }

            }




            if (element_obj["autoids"].Count() > 0 && (element_obj["autoids"][0]["autoid"].ToString() == "ThreadWaitDialogWindow" ||
                                                       element_obj["autoids"][0]["autoid"].ToString() == "ThreadedWaitDialogWindow")) {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return null;
            }

            //Console.WriteLine(element_obj.ToString());
            //highlight(element);

            //UIElement.get_cursor_type();

            if (thread) {
                element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
            }

            return element;
        }

        public static bool getElementInfo(IUIAutomationElement element, JObject element_obj) {
            if (element == null) {
                return false;
            }

            while (check_empty(element)) {
                IUIAutomationTreeWalker walker = cui.ControlViewWalker;
                element = walker.GetParentElement(element);
            }

            element_obj.RemoveAll();
            element_obj.Add("text", getText(element));

            string path = null;//getPath(element);
            if (path != null) element_obj.Add("path", path);
            else element_obj.Add("path", "");

            element_obj.Add("autoids", getAutoIds(element));

            return true;
        }

        JObject current_focused_element_info = new JObject();
        public static IUIAutomationElement getFocusedElementInfo(JObject element_obj, bool thread = false) {
            Stopwatch alltime = new Stopwatch();
            alltime.Start();

            IUIAutomationElement element = getFocusedElement();
            if (element == null) {

                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return null;

            }


            alltime.Stop();
            TimeSpan tt = alltime.Elapsed;
            double at = tt.TotalMilliseconds;
            Console.WriteLine("get focused element split run time: " + at.ToString());
            alltime.Restart();

            element_obj.Add("text", getText(element));
            //element_obj.Add("path", getPath(element));
            //element_obj.Add("type", getType(element));
            element_obj.Add("autoids", getAutoIds(element));
            //current_focused_element_info = element_obj;


            // 针对word特殊处理：获取当前焦点在哪一段textRange，对每一段【直属】textrange进行排查并补充autoid信息
            if (element_obj["autoids"].Count() > 0) {
                bool is_edit = false;
                int document_depth = -1;
                for (int parent_depth = 0; parent_depth < element_obj["autoids"].Count(); parent_depth++) {
                    if (element_obj["autoids"][parent_depth]["classname"].ToString() == "_WwG"
                        && element_obj["autoids"][parent_depth]["control_type"].ToString() == "Document"
                        && element_obj["autoids"].Count() > parent_depth
                        && element_obj["autoids"][parent_depth+1]["control_type"].ToString() == "Pane") {
                        is_edit = true;
                        document_depth = parent_depth;
                    }
                }
                if (is_edit) {
                    var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                    if (textPattern != null) {
                        IUIAutomationTextPattern textpattern = (IUIAutomationTextPattern)textPattern;
                        
                        IUIAutomationTextRangeArray range_arr = textpattern.GetSelection();
                        if (range_arr != null && range_arr.Length > 0) {
                            IUIAutomationTextRange range = range_arr.GetElement(0);
                            JObject selected_range_obj = new JObject();
                            dump_textrange_info(range, ref selected_range_obj, 0);
                            int x = (int)selected_range_obj["left"];
                            int y = (int)selected_range_obj["top"];

                            element = range.GetEnclosingElement();
                            IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();
                            for (int i = 0; i < array.Length; i++) {
                                IUIAutomationTextRange range_i = array.GetElement(i);
                                IUIAutomationElement element_enclosure = range_i.GetEnclosingElement();
                                string enclosing_autoid = null;
                                try {
                                    enclosing_autoid = element_enclosure.CurrentAutomationId;
                                } catch (ArgumentException) {
                                }
                                JObject range_obj = new JObject();
                                dump_textrange_info(range_i, ref range_obj, i);
                                if (y+1 >= (int)range_obj["top"]
                                    && y-1 <= (int)range_obj["bottom"]
                                    && x+1 >= (int)range_obj["left"]
                                    && x-1 <= (int)range_obj["right"]) {
                                    //highlight(range_obj);

                                    if (enclosing_autoid != null && enclosing_autoid == "Body") {
                                        // 当前range作为element
                                        element_obj["text"] = range_obj["text"];
                                        element_obj["autoids"] = getAutoIds(element_enclosure);
                                        ((JArray)element_obj["autoids"]).AddFirst(range_obj);
                                    } else {
                                        // 把enclosing element作为焦点element
                                        //highlight(element_enclosure);
                                        element_obj["text"] = getText(element_enclosure);
                                        element_obj["autoids"] = getAutoIds(element_enclosure);
                                    }



                                    break;
                                }
                            }
                        }
                        
                    }


                }

            } 
            
            
           

            if (thread) {
                element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
            }


            alltime.Stop();
            tt = alltime.Elapsed;
            at = tt.TotalMilliseconds;
            Console.WriteLine("get focused element total run time: " + at.ToString());

            return element;
        }


        public static JObject getEditedText(IUIAutomationElement element) {
            if (element != null) {
                string text = getText(element);
                if (text != null) {
                    JObject element_obj = new JObject();

                    element_obj.Add("text", text);
                    //element_obj.Add("original_text", current_focused_element_info["text"]);
                    element_obj.Add("autoids", getAutoIds(element));


                    // 对于excel特别判断
                    if (element.CurrentClassName.ToString() == "EXCEL6") {
                        element_obj.Add("is_excel_edit", true);
                    } else {
                        element_obj.Add("is_excel_edit", false);
                    }

                    // 判断输入法
                    //Console.WriteLine(InputLanguage.CurrentInputLanguage.LayoutName + " " + InputLanguage.CurrentInputLanguage.Culture.Name
                    //    + " " + InputLanguage.CurrentInputLanguage.Handle + " " + InputLanguage.CurrentInputLanguage.Culture.DisplayName);
                    //element_obj.Add("input_lang", InputLanguage.CurrentInputLanguage.Culture.Name);

                    return element_obj;
                }

            }
            return null;
        }


        public static void highlight(IUIAutomationElement element, string color = "red") {
            try {
                Color c = Color.Red;
                if (color == "red") {
                    c = Color.Red;
                } else if (color == "blue") {
                    c = Color.Blue;
                }

                IntPtr desktopPtr = GetDC(IntPtr.Zero);
                Graphics g = Graphics.FromHdc(desktopPtr);
                Pen b = new Pen(c, 2);
                g.DrawRectangle(b, new Rectangle((int)element.CurrentBoundingRectangle.left, 
                                                 (int)element.CurrentBoundingRectangle.top, 
                                                 (int)element.CurrentBoundingRectangle.right - element.CurrentBoundingRectangle.left, 
                                                 (int)element.CurrentBoundingRectangle.bottom - element.CurrentBoundingRectangle.top));

                g.Dispose();
                ReleaseDC(IntPtr.Zero, desktopPtr);
            } catch { }
        }

        public static void highlight(JObject element_obj, string color = "red") {
            try {
                Color c = Color.Red;
                if (color == "red") {
                    c = Color.Red;
                } else if (color == "blue") {
                    c = Color.Blue;
                }

                IntPtr desktopPtr = GetDC(IntPtr.Zero);
                Graphics g = Graphics.FromHdc(desktopPtr);
                Pen b = new Pen(c, 2);
                g.DrawRectangle(b, new Rectangle((int)element_obj["left"], 
                                                 (int)element_obj["top"], 
                                                 (int)element_obj["right"] - (int)element_obj["left"], 
                                                 (int)element_obj["bottom"] - (int)element_obj["top"]));

                g.Dispose();
                ReleaseDC(IntPtr.Zero, desktopPtr);
            } catch { }
        }

























        static public void thread_run(List<JObject> ui_list, int event_index, string task_token, Form1 form) {
            Thread.Sleep(200);

            Thread t = null;
            Task task = Task.Run(() => {
                t = Thread.CurrentThread;

                try {
                    Stopwatch alltime = new Stopwatch();
                    alltime.Start();

                    var element_arr = AutomationTree.cache_uitree(event_index, task_token, form);
                    AutomationTree.record_uitree_run(element_arr, ui_list, event_index);

                    alltime.Stop();
                    TimeSpan tt = alltime.Elapsed;
                    double at = tt.TotalMilliseconds;
                    Console.WriteLine("RECORD total run time: " + at.ToString());
                } catch (AccessViolationException) {
                    Console.WriteLine("RECORD canceled");
                }
                

            });
            if (!task.Wait(TimeSpan.FromMilliseconds(500))) {
                Console.WriteLine("RECORD thread timeout");
                //if (t != null) {
                    //t.Abort();
                    //Console.WriteLine("RECORD aborted");
                //}
            }
            
            
        }

        static public IUIAutomationElementArray cache_uitree(int event_idx, string task_token, Form1 form) {
            string this_frame = UITree.capture_screen(task_token, event_idx);
            List<string> disabled_process = new List<string> { 
                "WeChat", 
                "Notion", 
                "Code",  
                "Typora",
                "MATLAB",
            };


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

                form.update_app(process_name);
 
                if (process_name == "chrome" || title == "PCHelper") return null;

                // 去掉无法记录的窗口
                //Console.WriteLine(process_name);
                //Console.WriteLine(title);
                if (disabled_process.Contains(process_name)) {
                    return null;
                }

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
            //request.TreeFilter = cui.ContentViewCondition;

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

            JObject uitree = new JObject();
            uitree.Add("type", "accessibility");
            
            try {
                //Console.WriteLine("RECORD uitree " + element_arr.GetElement(0).CachedName + " RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
                dump_element_info(element_arr.GetElement(0), ref uitree);
                record_uitree_recursively_cache(element_arr.GetElement(0), 1, ref uitree);
            } catch {
                Console.WriteLine("record failed");
                uitree.RemoveAll();
            }

            JObject uitree_obj = new JObject();
            uitree_obj.Add("event_index", event_idx);
            uitree_obj.Add("uitree", uitree);
            uitree_arr.Add(uitree_obj);
            //Console.WriteLine("RECORD uitree end " + Thread.CurrentThread.ManagedThreadId.ToString());
        }

        public static void record_uitree_recursively_cache(IUIAutomationElement node, int level, ref JObject obj) {
            
            // 针对word中的段落
            if (obj["autoid"].ToString() == "Body" && obj["control_type"].ToString() == "Edit") {
                // 把TextRange作为段落，
                // todo:【不属于除Edit外任何Elemen的纯文本】即如果enclosingelement不是Edit，就不记录
                // 目前会出现argument exception，问题是cache的时候没有把enclosure cache到
                var textPattern = node.GetCachedPattern(UIA_PatternIds.UIA_TextPatternId);
                if (textPattern != null) {
                    JArray visible_children_array = new JArray();

                    var textpattern = (IUIAutomationTextPattern)textPattern;
                    IUIAutomationTextRangeArray array = textpattern.GetVisibleRanges();

                    for (int i = 0; i < array.Length; i++) {
                        IUIAutomationTextRange range = array.GetElement(i);
                        JObject obj_child = new JObject();
                        dump_textrange_info(range, ref obj_child, i);

                        visible_children_array.Add(obj_child);
                    }
                    obj.Add("children", visible_children_array);
                }
            }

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
            if (obj.ContainsKey("children")) {
                obj["children"] = new JArray(obj["children"].Concat(children_array));
            } else {
                obj.Add("children", children_array);
            }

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
                    text = getTextCached(element);
                } catch { }
                obj.Add("text", text);
            }
        }


        public static void dump_textrange_info(IUIAutomationTextRange range, ref JObject obj, int visible_index) {
            string type = "TextRange"; // 自定义类型
            string name = "";
            string classname = "";
            string autoid = visible_index.ToString(); // 记录是parentelement的第几个visible text range
            string text = range.GetText(-1).TrimEnd('\r');
            Array bbox = range.GetBoundingRectangles(); // [x, y, width, height]*n

            List<int> lefts = new List<int>();
            List<int> rights = new List<int>();
            List<int> tops = new List<int>();
            List<int> bottoms = new List<int>();
            for (int i = 0; i < bbox.Length / 4; i++) {
                lefts.Add((int)(double)bbox.GetValue(i * 4 + 0));
                rights.Add((int)((double)bbox.GetValue(i * 4 + 0) + (double)bbox.GetValue(i * 4 + 2)));
                tops.Add((int)(double)bbox.GetValue(i * 4 + 1));
                bottoms.Add((int)((double)bbox.GetValue(i * 4 + 1) + (double)bbox.GetValue(i * 4 + 3)));
            }

            obj.Add("control_type", type);
            obj.Add("name", name);
            obj.Add("classname", classname);
            obj.Add("autoid", autoid);

            if (lefts.Count > 0) {
                obj.Add("left", lefts.Min());
                obj.Add("right", rights.Max());
                obj.Add("top", tops.Min());
                obj.Add("bottom", bottoms.Max());
            } else {
                obj.Add("left", 0);
                obj.Add("right", 0);
                obj.Add("top", 0);
                obj.Add("bottom", 0);
            }
            

            obj.Add("text", text);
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
