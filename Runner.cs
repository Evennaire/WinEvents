using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;
using System.Threading;


using System.Windows.Forms;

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
using System.Buffers;
using UIAutomationClient;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Tab;
using CefSharp.Structs;

namespace WinEvents {
    public class Runner {
        public Dictionary<int, IntPtr> record_window_dic = new Dictionary<int, IntPtr>();

        Form1_Main mainForm = null;

        long still_threshold = 0;
        static long last_event_timestamp = 0;
        static bool window_opened = true;
        public bool pause = false;
        public bool next = false;
        public bool resume = false;
        bool first_op = true;
        public Runner(Form1_Main _mainForm) {
            init_listener();
            mainForm = _mainForm;
        }


        /*
        // 检查参数输入
        public void check_slot(JArray operations) {
            foreach(JObject op in operations) {
                if (op["param_type"].ToString() == "slot") {
                    // 选择参数
                    JObject param = op["param"] as JObject;
                    if (param.ContainsKey("text")) {// 参数是Text

                    } else { // 参数是Element

                    }
                }
            }
        }
        */

        class MyStructureChangedEventHandler : IUIAutomationStructureChangedEventHandler {
            public void HandleStructureChangedEvent(IUIAutomationElement element, StructureChangeType type, Array array) {
                long ts = Form1_Main.get_timestamp_ms();
                //Console.WriteLine(ts + " StructureChangedEvent received");
                last_event_timestamp = ts;
            }
        }

        class MyEventHandler : IUIAutomationEventHandler {
            public void HandleAutomationEvent(IUIAutomationElement element, int _) {
                try {
                    if (element != null) {
                        Console.WriteLine(Form1_Main.get_timestamp_ms() + " New Window opened: {0}", element.CurrentName);
                        window_opened = true;
                    }
                } catch (Exception e) {
                }
            }
        }


        /// 监听事件
        public void init_listener() {
            MyStructureChangedEventHandler structureChangedeventHandler = new MyStructureChangedEventHandler();
            UIController.cui.AddStructureChangedEventHandler(
                UIController.getRootElement(), 
                TreeScope.TreeScope_Subtree,
                null,
                structureChangedeventHandler);

            MyEventHandler onWindowOpened = new MyEventHandler();
            UIController.cui.AddAutomationEventHandler(
                eventId: UIA_EventIds.UIA_Window_WindowOpenedEventId,
                element: UIController.getRootElement(),
                scope: TreeScope.TreeScope_Children,
                cacheRequest: null,
                handler: onWindowOpened);
        }


        public async Task<JArray> run(string graph_filename) {
            JObject graph = Utils.read_json(graph_filename) as JObject;
            string task_type = graph.Value<string>("type");
            JArray operations = graph.Value<JArray>("operations");
            JArray dependencies = null;

            //check_slot(operations);

            Console.WriteLine($"Runner start, task type: {task_type}");
            if (task_type == "iter") { 
                dependencies = graph.Value<JArray>("dependencies_iterable");
                // 找出循环次数
                int iter_time = TaskGraph.get_iter_time(operations);
                Console.WriteLine($"iter time: {iter_time}");
                for (int i = 0; i < iter_time; i++) {
                    int iteration_number = i + 2; // 用户已做是第一遍，自动执行从第二遍开始
                    Console.WriteLine($"====== iter number: {iteration_number}");
                    for (var op_index = 0; op_index < operations.Count; op_index++) {
                        JObject new_op = get_param(operations, op_index, dependencies, iteration_number);
                        bool res = RunSTAOperation(new_op);
                        if (!res) { // 执行失败
                            Console.WriteLine("failed");
                            //break;
                        }
                    }
                }

                Console.WriteLine("runner done");

            } else if (task_type == "normal") {
                dependencies = graph.Value<JArray>("dependencies");

                for (var op_index = 0; op_index < operations.Count; op_index++) {
                    JObject new_op = get_param(operations, op_index, dependencies);
                    bool res = RunSTAOperation(new_op);
                    if (!res) { // 执行失败
                        Console.WriteLine("failed");
                        //break;
                    }
                }
                Console.WriteLine("runner done");
            }



            JArray fail_list = new JArray();


            return fail_list;
        }

        // op_index:从0开始计数
        /*
            {
                "param_type": "normal"/"slot"/"iter", // normal:普通操作,slot:需要用户输入参数的操作,iter:迭代点
                "iterable": "true"/"false", //参数是否可迭代，根据list是否含有内容来判断
                "src": "win"/"chrome",
                "type": <OperationType>,
                "top_window": {
                    "process_name": <string>,
                    "title": <string>
                },
                "param": {
                    "element"?: List<ElementData>,
                    "text"?: <string>,
                    "url"?: <string>,
                    "keydata"?: <string>
                },
                "slot_value"?: { // 和param格式相同，不属于Graph里的内容，只是为了即时运行
                }
            }
         */
        public JObject get_param(JArray operations, int op_index, JArray dependencies, int iteration_number=0) {
            JObject op = operations[op_index] as JObject;

            JObject new_op = new JObject() {
                { "src", op.Value<string>("src") },
                { "type", op.Value<string>("type") },
                { "top_window", op["top_window"] },
            };

            // 确定新的param
            string param_type = op.Value<string>("param_type");
            if (param_type == "normal") {
                // 1.固定或依赖

                // 查找依赖关系
                IEnumerable<JObject> result = dependencies.OfType<JObject>()
                                              .Where(jobj => (int)jobj["output"] == op_index + 1);
                JObject dependency = null;
                if (result.Count() == 1) {
                    dependency = result.First();
                }

                if (dependency != null) { // 有依赖关系，调用
                    JObject param = param_from_dependency(operations, dependency, iteration_number);
                    new_op["param"] = param;
                } else { // 固定
                    new_op["param"] = op["param"];
                }
            
            } else if (param_type == "slot") {
                // 2.输入参数
                if (op.ContainsKey("slot_value")) {
                    new_op["param"] = op["slot_value"];
                } else {
                    Console.WriteLine("执行错误：输入参数未确定");
                    return null;
                }

            } else if (param_type == "iter") {
                // 3.元素迭代，目前只支持即时accessibility列表
                JArray elements_new = new JArray();
                

                if (!((JObject)op["param"]).ContainsKey("element")
                    || ((JArray)op["param"]["element"]).Count == 0) {
                    Console.WriteLine("执行错误：循环操作不含元素参数");
                    return null;
                }

                JArray elements = op["param"]["element"] as JArray;
                // 对每个element检查迭代
                foreach (JObject element in elements) {
                    JObject list = element["list"] as JObject;
                    if (list.ContainsKey("direction") && list["direction"].ToString() != "none") {
                        string direction = list["direction"].ToString();
                        if (list.ContainsKey(direction) && list[direction].HasValues) {
                            JArray siblings = list[direction]["siblings"] as JArray;
                            int iter_sibling_cnt = 0;
                            JObject element_new = null;
                            foreach (JObject sibling in siblings) {
                                if (sibling["selected"].ToString() == "true") {
                                    iter_sibling_cnt += 1;
                                    if (iter_sibling_cnt == iteration_number - 1) {
                                        element_new = sibling["element"] as JObject;
                                        break;
                                    }
                                }
                            }
                            if (element_new != null) {
                                elements_new.Add(element_new);
                            } else {
                                Console.WriteLine("执行错误：循环元素不再列表");
                                return null;
                            }
                           

                        } else {
                            Console.WriteLine("执行错误：某个元素循环方向数据缺失");
                            return null;
                        }
                    } else {
                        // 不迭代，不变
                        elements_new.Add(element);
                    }
                }

                new_op["param"] = new JObject() { { "element", elements_new } };

            } else {
                Console.WriteLine("执行错误：param_type不存在");
                return null;
            }

            return new_op;
        }


        // 根据依赖确定参数
        // {
        //  "output": <int>,
        //  "type": "Text"/"Element"/"Structure",
        //  "class": "relate",
        //  "additional": <string>,
        //  "inputs": List<int> // 允许多个输入
        // }
        public JObject param_from_dependency(JArray operations, JObject dependency, int iteration_number=0) {
            JObject param = new JObject();

            List<int> inputs = ((JArray)dependency["inputs"]).Select(jv => (int)jv).ToList();
            int output = dependency.Value<int>("output");
            string type = dependency.Value<string>("type");
            string dep_class = dependency.Value<string>("class");
            string additional = dependency.Value<string>("additional");

            JObject output_op = operations[output-1] as JObject;


            // 如果param有text就是text类型，否则为element类型
            /*
               "param": {
                    "text"?: <string>,
                    "element"?: List<ElementData>,
                    "url"?: <string>,
                    "keydata"?: <string>
                },
            */
            List<JObject> inputs_param = new List<JObject>();

            foreach (int input in inputs) {
                if (input > 0) {
                    JObject input_op = operations[input - 1] as JObject;
                    inputs_param.Add(input_op["param"] as JObject);
                } else {
                    inputs_param.Add(new JObject() { { "iteration_number", iteration_number } });
                }
            }


            if (type == "Text") {

            } else if (type == "Element") {

            } else if (type == "Structure") {

            }
            return output_op["param"] as JObject;
            return param;
        }



        bool RunSTAOperation(JObject new_op) {
            // 创建一个TaskCompletionSource用于获取异步方法的结果
            var tcs = new TaskCompletionSource<bool>();

            // 创建并配置一个新的STAThread
            Thread thread = new Thread(() =>
            {
                run_operation(new_op).ContinueWith(t =>
                {
                    if (t.IsFaulted) {
                        tcs.TrySetException(t.Exception);
                    } else if (t.IsCanceled) {
                        tcs.TrySetCanceled();
                    } else {
                        tcs.TrySetResult(t.Result);
                    }
                });

                // 开始消息循环，这是必要的，因为STAThread通常被用于UI线程，它需要一个消息循环
                System.Windows.Threading.Dispatcher.Run();
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();

            // 等待异步方法完成并获取结果
            bool result = tcs.Task.Result;
            return result;

        }

        /* op:
        {
            "src": "win"/"chrome",
            "type": <OperationType>,
            "top_window": {
                "process_name": <string>,
                "title": <string>
            },
            "param": {
                "element"?: List<ElementData>,
                "text"?: <string>,
                "url"?: <string>,
                "keydata"?: <string>
            }
        }
        */
        // 执行单个操作
        public async Task<bool> run_operation(JObject op) {
            if (op == null) return false;
            string type = op.Value<string>("type");
            string src = op.Value<string>("src");
            JObject top_window = op["top_window"] as JObject;
            JObject param = op["param"] as JObject;


            /// 页面达到静态后再继续，still_threshold
            while (Form1_Main.get_timestamp_ms() - last_event_timestamp < still_threshold) {
                Thread.Sleep(100);
            }
            /// 如果上一个操作是WindowOpen，则等待windowOpen后再运行
            int cnt = 0;
            while (!window_opened && cnt < 100) { // 最多十秒
                Thread.Sleep(100);
                cnt++;
            }
            window_opened = true;

            bool succeeded = false;

            Console.WriteLine("--- replay " + type);
            //Console.WriteLine(op);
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
                    return true;
                }
                resume = false;
                pause = false;
                first_op = true;
            }

            //Console.WriteLine("continue " + op["type"]);
            //Thread.Sleep(10);

            // 切换窗口，先判断是否为桌面
            bool is_desktop = false;
            if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                JArray elements = param["element"] as JArray;
                foreach (JObject element in elements) {
                    if (element["src"].ToString() == "win" 
                        && element.ContainsKey("origin_info")
                        && ((JObject)element["origin_info"]).ContainsKey("autoids")
                        && ((JArray)element["origin_info"]["autoids"]).Count > 0) {
                        JArray autoids = element["origin_info"]["autoids"] as JArray;
                        if (autoids[autoids.Count - 1]["classname"].ToString() == "#32769") {
                            is_desktop = true;
                            break;
                        }
                    }
                }
            }
            if (is_desktop) {
                UIController.windowFocusChange(true, null);
            } else {
                UIController.windowFocusChange(false, top_window);
            }

            List<string> chrome_ops = new List<string>() {
                Operation.Click.ToString(),
                //Operation.DoubleClick.ToString(),
                Operation.TextInput.ToString(),
                Operation.Paste.ToString(),
                Operation.SelectText.ToString(),

                Operation.NewTab.ToString(),
                Operation.UpdateTab.ToString(),
                //Operation.SwitchTab.ToString(),
                Operation.CloseTab.ToString(),
                Operation.SelectText.ToString(),
            };

            if (src == "chrome" && chrome_ops.Contains(type)) {
                succeeded = await do_chrome_operation(type, param);
                if (succeeded == false) {
                    if (type == Operation.Paste.ToString()) {
                        succeeded = paste();
                    }
                }
            } else {
                switch (type) {
                    case "Copy":
                        succeeded = copy();
                        break;
                    case "Paste":
                        succeeded = paste();
                        break;
                    case "Cut":
                        succeeded = cut();
                        break;
                    case "Save":
                        succeeded = save();
                        break;
                    case "TextInput":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0 && param.ContainsKey("text")) {
                            JObject element = param["element"].First() as JObject;
                            string process_name = top_window.Value<string>("process_name");
                            string current_text = param.Value<string>("text");
                            succeeded = textInput(current_text, element, process_name);
                        }
                        break;
                    case "Click":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = click(element);
                        }
                        break;
                    case "DoubleClick":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = double_click(element);
                        }
                        break;
                    case "WindowOpen":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = double_click(element);
                        }
                        if (succeeded) window_opened = false; /// 如果windowopen成功则等待窗口打开
                        break;
                    case "WindowClose":  //todo
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = windowClose(element);
                        }
                        break;
                    case "RightClick":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = right_click(element);
                        }
                        break;
                    case "MultiSelect":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 1) {
                            JObject element_from = param["element"].First() as JObject;
                            JObject element_to = param["element"].First.Next as JObject;
                            succeeded = drag(element_from, element_to);
                        }
                        break;
                    case "Move":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 1) {
                            JObject element_from = param["element"].First() as JObject;
                            JObject element_to = param["element"].First.Next as JObject;
                            succeeded = move(element_from, element_to);
                        }
                        break;
                    case "Drag":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 1) {
                            // 两个element
                            JObject element_from = param["element"].First() as JObject;
                            JObject element_to = param["element"].First.Next as JObject;
                            succeeded = drag(element_from, element_to);
                        } else if (param.ContainsKey("element") && ((JArray)param["element"]).Count == 1) {
                            // 一个element
                            if (param.ContainsKey("from_x") && param.ContainsKey("from_y") 
                                && param.ContainsKey("to_x") && param.ContainsKey("to_y")) {
                                // 根据坐标拖拽
                                JObject element = param["element"].First() as JObject;
                                succeeded = do_drag((int)param["from_x"], (int)param["from_y"],
                                                 (int)param["to_x"], (int)param["to_y"]);
                            } else {
                                // 退化为点击
                                JObject element = param["element"].First() as JObject;
                                succeeded = click(element);
                            }
                            
                        }
                        break;
                    case "Enter":
                        succeeded = enter();
                        break;
                    case "FunctionKey":
                        if (param.ContainsKey("keydata")) {
                            succeeded = functionKey(param["keydata"].ToString());
                        }
                        break;
                    case "WindowFocusChange":
                        succeeded = true;
                        break;
                    default:
                        break;
                }

            }


            /* todo2：改到找元素那里
            /// 类型1：根据图像
            if (op.ContainsKey("param") && ((JObject)op["param"]).ContainsKey("element") && op["param"]["element"] != null
                && ((JObject)op["param"]["element"]).ContainsKey("type") && op["param"]["element"]["type"].ToString() == "image") {
                string template_path = op["param"]["element"]["image_path"].ToString();
                int top = (int)op["param"]["element"]["top"];
                int bottom = (int)op["param"]["element"]["bottom"];
                int left = (int)op["param"]["element"]["left"];
                int right = (int)op["param"]["element"]["right"];
                Rectangle template_rect = Rectangle.FromLTRB(left, top, right, bottom);
                switch (op["type"].ToString()) {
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
            */


            return succeeded;
        }









        public bool copy() {
            SendKeys.SendWait("^c");
            return true;
        }
        public bool paste() {
            SendKeys.SendWait("^v");
            return true;
        }
        public bool cut() {
            SendKeys.SendWait("^x");
            return true;
        }
        public bool save() {
            SendKeys.SendWait("^s");
            return true;
        }


        /*
        public IUIAutomationElement find_element(JObject element_obj) {
            Console.WriteLine("element not found: " + element_obj.ToString());
            return null;
        }
        */

        // click
        public bool click(JObject element) {
            //Console.WriteLine("click" + element);
            if (element == null) return false;
            bool succeeded = false;

            string src = element.Value<string>("src");
            if (src == "win") {
                IUIAutomationElement x = UIController.findElementByAutoIds((JArray)element["origin_info"]["autoids"]);
                if (x != null) {
                    //UIController.highlight(x);
                    do_click(x);
                    succeeded = true;
                } else {
                    Console.WriteLine("element not found: " + element.ToString());
                }

            } else if (src == "list") {
                //IUIAutomationElement x = findElementByParent(element);
            } else if (src == "image") {
                

            } 

            
            return succeeded;
        }

        public bool click(string template_path, Rectangle template_rect) {
            Rectangle rect = findElementByImage(template_path, template_rect);
            //图像匹配方法寻找元素
            if (rect != null) {
                do_click((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
            }
            //若找不到元素，直接点击原始坐标
            else {
                do_click((template_rect.Left + template_rect.Right) / 2, (template_rect.Top + template_rect.Bottom) / 2);
            }
            return true;
        }

        public void do_click(IUIAutomationElement element) {

            bool setfocus = false;
            //try {
            //    element.SetFocus();
            //    setfocus = true;
            //} catch {
            //}

            bool invoke = false;
            /*
            if (!setfocus) {
                try {
                    var invokePattern = element.GetCurrentPattern(UIA_PatternIds.UIA_InvokePatternId);
                    if (invokePattern != null) {
                        var invokepattern = (IUIAutomationInvokePattern)invokePattern;
                        invokepattern.Invoke();
                        invoke = true;
                    }
                } catch { }
            }
            */


            if (!invoke && !setfocus) {
                int dx = (int)(element.CurrentBoundingRectangle.left + element.CurrentBoundingRectangle.right) / 2;
                int dy = (int)(element.CurrentBoundingRectangle.top + element.CurrentBoundingRectangle.bottom) / 2;
                SetCursorPos(dx, dy);
                SetCursorPos(dx, dy);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            }
            return;
        }

        public void do_click(int dx, int dy) {
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            return;
        }


        // right click
        public bool right_click(JObject element) {
            if (element == null) return false;
            bool succeeded = false;

            string src = element.Value<string>("src");
            if (src == "win") {
                IUIAutomationElement x = UIController.findElementByAutoIds((JArray)element["origin_info"]["autoids"]);
                if (x != null) {
                    //UIController.highlight(x);
                    do_rightclick(x);
                    succeeded = true;
                }

            } else if (src == "list") {
                //IUIAutomationElement x = findElementByParent(element);
            } else if (src == "image") {


            }


            return succeeded;
        }

        public bool rightClick(string template_path, Rectangle template_rect) {
            Rectangle rect = findElementByImage(template_path, template_rect);
            //图像匹配方法寻找元素
            if (rect != null) {
                do_rightclick((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
            }
            //若找不到元素，直接点击原始坐标
            else {
                do_rightclick((template_rect.Left + template_rect.Right) / 2, (template_rect.Top + template_rect.Bottom) / 2);
            }
            return true;
        }

        public void do_rightclick(IUIAutomationElement element) {
            int dx = (int)(element.CurrentBoundingRectangle.left + element.CurrentBoundingRectangle.right) / 2;
            int dy = (int)(element.CurrentBoundingRectangle.top + element.CurrentBoundingRectangle.bottom) / 2;
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTUP, dx, dy, 0, 0);
            return;
        }

        public void do_rightclick(int dx, int dy) {
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTUP, dx, dy, 0, 0);
            return;
        }


        // double click
        public bool double_click(JObject element) {
            if (element == null) return false;
            bool succeeded = false;

            string src = element.Value<string>("src");
            if (src == "win") {
                IUIAutomationElement x = UIController.findElementByAutoIds((JArray)element["origin_info"]["autoids"]);
                if (x != null) {
                    //UIController.highlight(x);
                    do_double_click(x);
                    succeeded = true;
                }

            } else if (src == "list") {
                //IUIAutomationElement x = findElementByParent(element);
            } else if (src == "image") {


            }


            return succeeded;
        }

        public bool double_click(string template_path, Rectangle template_rect) {
            Rectangle rect = findElementByImage(template_path, template_rect);
            //图像匹配方法寻找元素
            if (rect != null) {
                do_double_click((rect.Left + rect.Right) / 2, (rect.Top + rect.Bottom) / 2);
            }
            //若找不到元素，直接点击原始坐标
            else {
                do_double_click((template_rect.Left + template_rect.Right) / 2, (template_rect.Top + template_rect.Bottom) / 2);
            }
            return true;
        }

        public void do_double_click(IUIAutomationElement element) {
            int dx = (int)(element.CurrentBoundingRectangle.left + element.CurrentBoundingRectangle.right) / 2;
            int dy = (int)(element.CurrentBoundingRectangle.top + element.CurrentBoundingRectangle.bottom) / 2;
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            //Thread.Sleep(50);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            return;
        }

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

        public void do_triple_click(IUIAutomationElement element) {
            int dx = (int)(element.CurrentBoundingRectangle.left + element.CurrentBoundingRectangle.right) / 2;
            int dy = (int)(element.CurrentBoundingRectangle.top + element.CurrentBoundingRectangle.bottom) / 2;
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Thread.Sleep(10);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Thread.Sleep(10);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Thread.Sleep(10);
            return;
        }

        public void do_triple_click(int dx, int dy) {
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Thread.Sleep(10);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Thread.Sleep(10);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
            Thread.Sleep(10);
            return;
        }


        public bool drag(JObject from_element, JObject to_element) {
            if (from_element == null || to_element == null) return false;
            bool succeeded = false;

            string src = from_element.Value<string>("src");
            if (src == "win") {
                IUIAutomationElement from = UIController.findElementByAutoIds((JArray)from_element["origin_info"]["autoids"]);
                IUIAutomationElement to = UIController.findElementByAutoIds((JArray)to_element["origin_info"]["autoids"]);
                if (from != null && to != null) {
                    //UIController.highlight(from);
                    //UIController.highlight(to);
                    do_drag(from, to);
                    succeeded = true;
                }

            } else if (src == "list") {
                //IUIAutomationElement x = findElementByParent(element);
            } else if (src == "image") {


            }


            return succeeded;
        }

        public void do_drag(IUIAutomationElement from_element, IUIAutomationElement to_element) {
            int from_x = (int)(from_element.CurrentBoundingRectangle.left + from_element.CurrentBoundingRectangle.right) / 2;
            int from_y = (int)(from_element.CurrentBoundingRectangle.top + from_element.CurrentBoundingRectangle.bottom) / 2;
            int to_x = (int)(to_element.CurrentBoundingRectangle.left + to_element.CurrentBoundingRectangle.right) / 2;
            int to_y = (int)(to_element.CurrentBoundingRectangle.top + to_element.CurrentBoundingRectangle.bottom) / 2;
            var screenBounds = Screen.PrimaryScreen.Bounds;
            SetCursorPos(from_x, from_y); 
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, from_x, from_y, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_MOVE, to_x * 65535 / screenBounds.Width, to_y * 65535 / screenBounds.Height, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, to_x, to_y, 0, 0);
            return;
        }

        public bool do_drag(int from_x, int from_y, int to_x, int to_y) {
            try {
                SetCursorPos(from_x, from_y);
                var screenBounds = Screen.PrimaryScreen.Bounds;
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, from_x, from_y, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_MOVE, to_x * 65535 / screenBounds.Width, to_y * 65535 / screenBounds.Height, 0, 0);
                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, to_x, to_y, 0, 0);
            } catch {
                return false;
            }
            return true;
        }

        public bool move(JObject from_element, JObject to_element) {
            if (from_element == null || to_element == null) return false;
            bool succeeded = false;

            string src = from_element.Value<string>("src");
            if (src == "win") {
                IUIAutomationElement from = UIController.findElementByAutoIds((JArray)from_element["origin_info"]["autoids"]);
                IUIAutomationElement to = UIController.findElementByAutoIds((JArray)to_element["origin_info"]["autoids"]);
                if (from != null && to != null) {
                    //UIController.highlight(from);
                    //UIController.highlight(to);
                    do_move(from, to);
                    succeeded = true;
                }

            } else if (src == "list") {
                //IUIAutomationElement x = findElementByParent(element);
            } else if (src == "image") {


            }


            return succeeded;
        }

        public bool do_move(IUIAutomationElement from_element, IUIAutomationElement to_element) {
            int from_x = (int)(from_element.CurrentBoundingRectangle.left + from_element.CurrentBoundingRectangle.right) / 2;
            int from_y = (int)(from_element.CurrentBoundingRectangle.top + from_element.CurrentBoundingRectangle.bottom) / 2;
            int to_x = (int)(to_element.CurrentBoundingRectangle.left + to_element.CurrentBoundingRectangle.right) / 2;
            int to_y = (int)(to_element.CurrentBoundingRectangle.top + to_element.CurrentBoundingRectangle.bottom) / 2;
            var screenBounds = Screen.PrimaryScreen.Bounds;
            SetCursorPos(from_x, from_y);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, from_x, from_y, 0, 0);
            mouse_event(MOUSEEVENTTF_MOVE, -10, 0, 0, 0);
            Thread.Sleep(10);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_MOVE, to_x * 65535 / screenBounds.Width, to_y * 65535 / screenBounds.Height, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, to_x, to_y, 0, 0);
            return true;
        }


        //关闭当前窗口
        bool windowClose(JObject element) {
            IUIAutomationElement window = UIController.get_top_window_element();
            if (window != null) {
                IntPtr handle = IntPtr.Zero;
                if (window.CurrentName != "") {
                    Console.WriteLine(window.CurrentName);
                    handle = FindWindow(null, window.CurrentName);
                } else if (window.CurrentClassName != "") {
                    Console.WriteLine(window.CurrentClassName);
                    handle = FindWindow(window.CurrentClassName, null);
                }
                if (handle != IntPtr.Zero) {
                    //切换到该窗口
                    SwitchToThisWindow(handle, true);
                    //点击关闭按钮
                    IUIAutomationCondition condition1 = UIController.cui.CreateAndCondition(
                        UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_ButtonControlTypeId),
                        UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_NamePropertyId, "关闭")
                        );
                    IUIAutomationCondition condition2 = UIController.cui.CreateAndCondition(
                        UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_ButtonControlTypeId),
                        UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_NamePropertyId, "Close")
                        );
                    IUIAutomationCondition condition = UIController.cui.CreateOrCondition(
                        condition1,
                        condition2);
                    IUIAutomationElement close_button = window.FindFirst(TreeScope.TreeScope_Descendants, condition);
                    do_click(close_button);
                    return true;
                }
            }
            return false;
        }

        public bool textInput(string current_text, JObject element, string process_name) {
            if (element == null) return false;
            if (current_text == null) return false;
            if (current_text == "") return true;

            bool succeeded = false;

            string src = element.Value<string>("src");
            if (src == "win") {
                IUIAutomationElement x = UIController.findElementByAutoIds((JArray)element["origin_info"]["autoids"]);

                if (x != null) {
                    //UIController.highlight(x);
                    //按照window类型分类讨论
                    switch (process_name) {
                        case "EXCEL":
                            //点击单元格左上角，进入excel覆盖输入模式
                            int dx = (int)x.CurrentBoundingRectangle.right - 1;
                            int dy = (int)x.CurrentBoundingRectangle.bottom - 1;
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
                            //Console.WriteLine("element found and default textinput!!!!!!!!!!!");
                            //Console.WriteLine(current_text);
                            do_textinput(x, current_text, process_name);
                            break;
                    }
                    succeeded = true;


                } else {
                    Console.WriteLine("element not found: " + element.ToString());

                    IUIAutomationElement current_element = UIController.getFocusedElement();
                    succeeded = do_textinput(current_element, current_text, process_name);
                }

            } else if (src == "list") {
                //IUIAutomationElement x = findElementByParent(element);
            } else if (src == "image") {


            }


            return succeeded;
        }

        public bool do_textinput(IUIAutomationElement element, string text, string process_name) {
            if (element == null) return false;

            var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
            if (textPattern != null) {
                var textpattern = (IUIAutomationTextPattern)textPattern;
                string origin_text = textpattern.DocumentRange.GetText(-1).TrimEnd('\r');
                if (text.StartsWith(origin_text)) {
                    text = text.Substring(origin_text.Length);
                } else if (origin_text != "") {
                    // 清除已有数据，PPT会失败
                    if (process_name == "POWERPNT" && UIController.getControlTypeStringbyId(element.CurrentControlType) == "Image") { // 判断是PPT里的文本框
                        var invokePattern = element.GetCurrentPattern(UIA_PatternIds.UIA_InvokePatternId);
                        if (invokePattern != null) {
                            var invokepattern = (IUIAutomationInvokePattern)invokePattern;
                            invokepattern.Invoke();
                            Thread.Sleep(500);
                        } else {
                            do_click(element);
                            Thread.Sleep(500);
                        }

                        Array bbox = textpattern.DocumentRange.GetBoundingRectangles();
                        if (bbox.Length > 4) {
                            int left = (int)(double)bbox.GetValue(0);
                            int right = (int)((double)bbox.GetValue(0) + (double)bbox.GetValue(2));
                            int top = (int)(double)bbox.GetValue(1);
                            int bottom = (int)((double)bbox.GetValue(1) + (double)bbox.GetValue(3));
                            do_triple_click((left+right)/2, (top+bottom)/2);
                        } else {
                            do_triple_click(element);
                        }

                        Thread.Sleep(500);
                    } else {
                        //x.SetFocus();
                        do_click(element);
                        textpattern.DocumentRange.Select();
                    }
                    SendKeys.SendWait("{BACKSPACE}");
                    Thread.Sleep(1000);
                }
            }
            // todo: 剪切板中其它数据格式；剪切板总是失效
            string backup = Clipboard.GetText();
            Clipboard.SetText(text);
            SendKeys.SendWait("^v");
            if (backup != null && backup != "") {
                Clipboard.SetText(backup);
            }
            return true;
        }


        public bool enter() {
            SendKeys.SendWait("{ENTER}");
            return true;
        }

        public bool functionKey(string keydata) {
            string[] keys = keydata.Split(' ');
            Dictionary<string, string> keyMap = new Dictionary<string, string>
            {
                { "Tab", "{TAB}" },
                { "Capital", "{CAPSLOCK}" },
                { "LShiftKey", "+" },
                { "LControlKey", "^" },
                { "LWin", "{LWIN}" },
                { "LMenu", "%" },
                { "RMenu", "%" },
                { "RControlKey", "^" },
                { "RWin", "{RWIN}" },
                { "Left", "{LEFT}" },
                { "Up", "{UP}" },
                { "Down", "{DOWN}" },
                { "Right", "{RIGHT}" },
                { "RShiftKey", "+" },
                { "Back", "{BACKSPACE}" },
                { "Delete", "{DEL}" },
                { "F1", "{F1}" },
                { "F2", "{F2}" },
                { "F3", "{F3}" },
                { "F4", "{F4}" },
                { "F5", "{F5}" },
                { "F6", "{F6}" },
                { "F7", "{F7}" },
                { "F8", "{F8}" },
                { "F9", "{F9}" },
                { "F10", "{F10}" },
                { "F11", "{F11}" },
                { "F12", "{F12}" },
                // Add more keys as needed
            };

            StringBuilder sb = new StringBuilder();

            foreach (string key in keys) {
                if (keyMap.TryGetValue(key, out string keyRepresentation)) {
                    sb.Append(keyRepresentation);
                } else {
                    // If the key is not found in the map, assume it's a character that
                    // can be directly appended. You may need to add additional logic here
                    // if you have more complex requirements.
                    sb.Append(key.ToLower());
                }
            }

            string finalKeySequence = sb.ToString();
            try {
                SendKeys.SendWait(finalKeySequence);
            } catch (Exception e) {
                return false;
            }
            

            return true;
        }




        // todo: middle click
        public bool middle_click(JObject element, int delta) {
            if (element == null) return false;
            bool succeeded = false;

            string src = element.Value<string>("src");
            if (src == "win") {
                IUIAutomationElement x = UIController.findElementByAutoIds((JArray)element["origin_info"]["autoids"]);
                if (x != null) {
                    //UIController.highlight(x);
                    do_middle_click(x, delta);
                    succeeded = true;
                }

            } else if (src == "list") {
                //IUIAutomationElement x = findElementByParent(element);
            } else if (src == "image") {


            }


            return succeeded;
        }

        public void do_middle_click(IUIAutomationElement element, int delta) {
            int dx = (int)(element.CurrentBoundingRectangle.left + element.CurrentBoundingRectangle.right) / 2;
            int dy = (int)(element.CurrentBoundingRectangle.top + element.CurrentBoundingRectangle.bottom) / 2;
            SetCursorPos(dx, dy);
            SetCursorPos(dx, dy);

            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTF_WHEEL, 0, 0, delta, 0);
            return;
        }
















        ///通过image matching方式查找目标元素
        public Rectangle findElementByImage(string template_path, Rectangle template_rect) {
            string path1 = UITree.capture_screen("tmp");
            Image img1 = Image.FromFile(path1);
            Image img_template_whole = Image.FromFile(template_path);
            Image img_template1 = ImageRecognition.cutImage(img_template_whole, template_rect.Location, template_rect.Width, template_rect.Height);
            Image<Bgr, Byte> img = ((Bitmap)img1).ToImage<Bgr, Byte>();
            Image<Bgr, Byte> img_template = ((Bitmap)img_template1).ToImage<Bgr, Byte>();
            double Threshold = 0.8; //set it to a decimal value between 0 and 1.00, 1.00 meaning that the images must be identical
            Image<Gray, float> Matches = img.MatchTemplate(img_template, TemplateMatchingType.CcoeffNormed);
            for (int y = 0; y < Matches.Data.GetLength(0); y++) {
                for (int x = 0; x < Matches.Data.GetLength(1); x++) {
                    if (Matches.Data[y, x, 0] >= Threshold) {  //Check if its a valid match
                        //img_template found within img
                        Rectangle key_rect = new Rectangle(x, y, img_template1.Size.Width, img_template1.Size.Height);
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


        


        ///通过name查找桌面元素
        public IUIAutomationElement tryFindDesktopElement(string name_) {
            try {
                var root = UIController.getRootElement();
                var condition1 = UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_NamePropertyId, "Program Manager");
                var condition2 = UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_NamePropertyId, "桌面");
                var condition3 = UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_NamePropertyId, name_);
                var program_manager = root.FindFirst(TreeScope.TreeScope_Children, condition1);
                var desktop = program_manager.FindFirst(TreeScope.TreeScope_Children, condition2);
                var ele = desktop.FindFirst(TreeScope.TreeScope_Children, condition3);
                return ele;
            } catch (Exception) { }
            return null;
        }

        ///查找目标窗口
        IUIAutomationElement tryFindWindowByAutoIds(JObject autoids) {
            Console.WriteLine("try find window by autoids");
            //三个属性分别找一遍，直到找到，否则返回空
            if (autoids["name"].ToString() != "") {
                foreach (IUIAutomationElement window in getVisibleWindowElements()) {
                    if (window.CurrentName == autoids["name"].ToString())
                        return window;
                }
            }
            if (autoids["autoid"].ToString() != "") {
                foreach (IUIAutomationElement window in getVisibleWindowElements()) {
                    if (window.CurrentAutomationId == autoids["autoid"].ToString())
                        return window;
                }
            }
            if (autoids["classname"].ToString() != "") {
                foreach (IUIAutomationElement window in getVisibleWindowElements()) {
                    if (window.CurrentClassName == autoids["classname"].ToString())
                        return window;
                }
            }
            return null;
        }

        IUIAutomationElement findElementContainsScrollBar(IUIAutomationElement element) {
            if (element == null) return null;
            IUIAutomationTreeWalker walker = UIController.cui.ControlViewWalker;
            IUIAutomationElement parent = walker.GetParentElement(element);
            try {
                while (parent != null) {
                    // 判断element是否有滚动条

                    IUIAutomationElement child = walker.GetFirstChildElement(parent);
                    while (child != null) {
                        if (Equals(child.GetCurrentPropertyValue(UIA_PropertyIds.UIA_ControlTypePropertyId), UIA_ControlTypeIds.UIA_ScrollBarControlTypeId)) {
                            return element;
                        }
                        child = walker.GetNextSiblingElement(child);
                    }
                    // 取父级
                    parent = walker.GetParentElement(parent);
                }

            } catch { }
            return element;
        }


        


        /// <summary>
        /// 
        /// </summary>
        /// <param name="element_info"></param>
        /// <returns></returns>
        public IUIAutomationElement findElementByParent(JObject element_info) {
            // "index"
            // "autoids"
            // "parent"
            if (!element_info.ContainsKey("autoids") || !element_info.ContainsKey("parent")
                || !element_info.ContainsKey("index") || !element_info.ContainsKey("path")) return null;

            JArray autoids = element_info["autoids"] as JArray;
            JArray parent_autoids = element_info["parent"] as JArray;
            int index = (Int32)element_info["index"];
            JArray path = element_info["path"] as JArray;

            List<IUIAutomationElement> x = new List<IUIAutomationElement>();

            // 判断窗口是否正确
            IUIAutomationElement current_window = UIController.get_top_window_element();
            if (current_window != null && parent_autoids[parent_autoids.Count - 1]["classname"].ToString() == current_window.CurrentClassName) {
                x = UIController.FindTreeViewDescendants(current_window, 0, parent_autoids[0]["name"].ToString(), parent_autoids[0]["autoid"].ToString(),
                                            parent_autoids[0]["classname"].ToString(), parent_autoids[0]["control_type"].ToString(), 10, false);
            } else {
                //Console.WriteLine("top window not found " + current_window.Current.Name + " " + parent_autoids[parent_autoids.Count - 1]["classname"].ToString());
            }

            List<IUIAutomationElement> x_filtered = new List<IUIAutomationElement>();

            foreach (IUIAutomationElement element in x) {
                Console.WriteLine("found" + element.CurrentName + " " + element.CurrentClassName);
                if (element.CurrentClassName == parent_autoids[0]["classname"].ToString()) {
                    x_filtered.Add(element);
                }
            }


            if (x_filtered.Count > 0) {
                Console.WriteLine("found " + x_filtered.Count);
                IUIAutomationElement parent = x_filtered[0];

                /// 根据name和classname找
                List<IUIAutomationElement> childs = UIController.FindTreeViewDescendants(parent, 0, autoids[0]["name"].ToString(), autoids[0]["autoid"].ToString(),
                                            autoids[0]["classname"].ToString(), autoids[0]["control_type"].ToString(), 10, false);
                IUIAutomationElement child = null;
                if (childs != null && childs.Count > 0) {
                    child = childs[0];
                }

                /*
                /// 根据index找
                IUIAutomationElement child = TreeWalker.ControlViewWalker.GetFirstChild(parent);
                while (child != null && index > 0) {
                    child = TreeWalker.ControlViewWalker.GetNextSibling(child);
                    index--;
                }
                */

                if (child != null) {
                    foreach (JObject path_node in path) { /// 根据path往下找
                        int path_node_index = (Int32)path_node["index"];
                        string control_type = path_node["control_type"].ToString();

                        IUIAutomationTreeWalker walker = UIController.cui.ControlViewWalker;
                        child = walker.GetFirstChildElement(child);
                        while (child != null && path_node_index > 0) {
                            child = walker.GetNextSiblingElement(child);
                            path_node_index--;
                        }
                        if (UIController.getControlTypeStringbyId(child.CurrentControlType) != control_type) {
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

        // todo3: chrome runner
        public async Task<bool> do_chrome_operation(string type, JObject param) {
            Console.WriteLine("do_chrome_operation");

            todo_type = type;
            todo_status = TODO_STATUS.TODO;

            JObject send_op = new JObject {
                { "type", "automate" },
                { "op", type },
                { "param", param }
            };
            mainForm.extension.send(send_op.ToString(formatting:Formatting.None));

            // 信号量阻塞
            await Utils.semaphore.WaitAsync();

            /*
            for (int i = 0; i < 100; i++) {//等待operation完成，同步阻塞，最多等待10s
                if (todo_status == TODO_STATUS.SUCCESS) {
                    return true;
                } else if (todo_status == TODO_STATUS.FAIL) {
                    return false;
                }
                Thread.Sleep(100);

            }
            */
            //Console.WriteLine(todo_status.ToString());
            if (todo_status == TODO_STATUS.SUCCESS) {
                return true;
            } else if (todo_status == TODO_STATUS.FAIL) {
                return false;
            }

            return false;
        }

        /// 获取桌面上所有可见窗口（可能会包含某些不可见窗口）
        public List<IUIAutomationElement> getVisibleWindowElements() {
            /// 找到所有可见窗口
            var desktop = UIController.getRootElement();
            var condition = UIController.cui.CreateAndCondition(
                UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_IsOffscreenPropertyId, false),
                UIController.cui.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_WindowControlTypeId)
                );
            var elementCollection = desktop.FindAll(TreeScope.TreeScope_Children, condition);

            /// 过滤已经最小化的窗口
            var windows = new List<IUIAutomationElement>();
            for (int i = 0; i < elementCollection.Length; i++) {
                IUIAutomationElement window = elementCollection.GetElement(i);
                var windowPattern = window.GetCurrentPattern(UIA_PatternIds.UIA_WindowPatternId);
                if (windowPattern != null) {
                    IUIAutomationWindowPattern windowpattern = (IUIAutomationWindowPattern)windowPattern;
                    if (windowpattern.CurrentWindowVisualState != WindowVisualState.WindowVisualState_Minimized)
                        windows.Add(window);
                }
            }
            return windows;
        }













        // ===================== dll =====================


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

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr GetThreadDesktop(uint dwThreadId);


        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        public static extern IntPtr GetForegroundWindow();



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
