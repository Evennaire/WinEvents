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
using System.Text.RegularExpressions;
using System.Collections;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;
using Emgu.CV.Stitching;
using SharpToken;
using System.Xml.Linq;
using Sunny.UI;

namespace WinEvents {
    public class Runner {
        public Dictionary<int, IntPtr> record_window_dic = new Dictionary<int, IntPtr>();

        Form1_Main mainForm = null;

        long still_threshold = 0;
        static long last_event_timestamp = 0;
        static bool window_opened = true;
        public bool not_chrome_yet = true;
        public bool same_window = false;// 当前op是否有same window依赖
        public bool pause = false;
        public bool next = false;
        public bool resume = false;

        public JObject uitree = null;
        public string selected_text_chrome = "";



        int iter_time = 0;
        private Dictionary<int, JObject> new_ops = new Dictionary<int, JObject>();
        private JArray all_ops = new JArray();
        // D1: 第几步; D2: 第几个iter
        // 从已有data迭代展开得到的迭代点参数列表,iter从1开始
        private Dictionary<int, Dictionary<int, JObject>> iter_param_list = new Dictionary<int, Dictionary<int, JObject>>();
        // 根据依赖推断得到的涉及iteration number的参数列表
        private Dictionary<int, Dictionary<int, JObject>> iter_params_inferred = new Dictionary<int, Dictionary<int, JObject>>();

        public void set_2d_dict_value(Dictionary<int, Dictionary<int, JObject>> dict, int d1_key, int d2_key, JObject value) {
            if (!dict.ContainsKey(d1_key)) {
                dict.Add(d1_key, new Dictionary<int, JObject>());
            }
            if (!dict[d1_key].ContainsKey(d2_key)) {
                dict[d1_key].Add(d2_key, value);
            } else {
                dict[d1_key][d2_key] = value;
            }
        }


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
                        Console.Out.Flush();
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



        public string get_windows(JArray windows) {
            //{
            //    "process_name": < string >,
            //    "title" ?: < string >,
            //    "top_tab" ?: { // proccess_name == "Chrome"时才有
            //        "tab_id": < long >,
            //        "tab_url": < string >,
            //        "tab_title": < string >
            //    }
            //}
            string ret = "";
            int id = 0;
            foreach (JToken token in windows) {
                JObject window = token as JObject;
                ret += $"[id={id}, {DependencyExtractor.Window2Text(window)}]\n";
                id++;
            }
            return ret;
        }

        public async Task<Tuple<List<TreeNode>, string>> get_elements(JObject top_window) {

            if (top_window != null && top_window.ContainsKey("process_name")) {
                string process_name = top_window["process_name"].ToString();
                // 切换
                UIController.windowFocusChange(false, top_window);
                JObject uitree_item = null;
                JObject target_top_window = null;
                if (top_window.ContainsKey("title"))
                    target_top_window = top_window;

                if (process_name == "Chrome") {
                    Thread.Sleep(2500);
                    JObject send_op = new JObject {
                            { "type", "uitree" },
                            { "op", "" },
                            { "param", "" }
                        };
                    this.uitree = null;
                    if (Utils.automating) {
                        Utils.getting_uitree = true;
                        Utils.extension.send(send_op.ToString(formatting: Formatting.None));

                        // 信号量阻塞
                        Utils.waiting_cnt += 1;
                        await Utils.semaphore.WaitAsync();
                    }

                    if (this.uitree != null) {
                        uitree_item = this.uitree["uitree"] as JObject;
                    }


                } else {
                    // 获取element列表
                    Thread.Sleep(2500);
                    Stopwatch alltime = new Stopwatch();
                    alltime.Start();

                    var element_arr = UIController.cache_uitree(target_top_window: target_top_window);
                    uitree_item = UIController.record_uitree_run(element_arr);
                    if (uitree_item == null) {
                        uitree_item = uitree_item["uitree"] as JObject;
                    }

                    alltime.Stop();
                    TimeSpan tt = alltime.Elapsed;
                    double at = tt.TotalMilliseconds;
                    Console.WriteLine("RECORD total run time: " + at.ToString());
                    Console.Out.Flush();
                }



                if (uitree_item != null) {

                    ElementTree element_tree = UIExtractor.ui2tree(uitree_item, process_name);
                    List<TreeNode> elements_textonly = new List<TreeNode>();
                    //element_tree.print();
                    /// 过滤
                    for (int i = 0; i < element_tree.elements.Count; i++) {
                        // 对于excel，过滤掉text为空且（description没有column_header）的
                        if (process_name == "EXCEL") {
                            if (element_tree.elements[i].text == "") {
                                if (!(element_tree.elements[i].description.ContainsKey("column_header")
                                     //&& element_tree.elements[i].description.ContainsKey("other_properties")
                                     ) && element_tree.elements[i].type == "DataItem") {
                                    continue;
                                }
                            }
                            //if (no_column_header && element_tree.elements_textonly[i].description.ContainsKey("column_header")) {
                            //    continue;
                            //}
                        }

                        if (process_name == "Chrome" && element_tree.elements[i].text == "" && element_tree.elements[i].name == "" && element_tree.elements[i].description.IsNullOrEmpty() && element_tree.elements[i].type != "INPUT" && element_tree.elements[i].type != "TEXTAREA") {
                            continue;
                        }

                        if (process_name == "Chrome" && element_tree.elements[i].left == 0 && element_tree.elements[i].right == 0 && element_tree.elements[i].top == 0 && element_tree.elements[i].bottom == 0) {
                            continue;
                        }

                        //List<List<string>> type_group = new List<List<string>>() {
                        //        { new List<string>() { "MAIN", "P", "DIV", "BLOCKQUOTE", "A", "H1", "H2", "H3", "H4", "H5", "H6", "B", "TD", "SPAN" } },
                        //        { new List<string>() { "INPUT", "TEXTAREA" } },
                        //    };

                        //List<string> this_type_group = null;
                        //if (!(op_type == "Click" && old_y_type == "A")) {
                        //    foreach (List<string> tmp in type_group) {
                        //        if (tmp.Contains(old_y_type)) {
                        //            this_type_group = tmp;
                        //            break;
                        //        }
                        //    }
                        //}

                        //// 试验：只选择和旧的y一样类型/一组的element作为备选
                        //if ((this_type_group == null && element_tree.elements_textonly[i].type != old_y_type)
                        //    || this_type_group != null && !this_type_group.Contains(element_tree.elements_textonly[i].type)) {
                        //    continue;
                        //}

                        elements_textonly.Add(element_tree.elements[i]);
                    }





                    // 增加context menu
                    List<JObject> context_menu_items = UIController.get_contextmenu_elements(process_name);
                    foreach (JObject item in context_menu_items) {
                        //Console.WriteLine(item);
                        elements_textonly.Add(UIExtractor.element_info_without_uitree(item));
                    }


                    /// 根据text长度对元素进行排序，取前200个，但保持顺序不变
                    /// （todo：可以改成别的规则或语义匹配度）
                    var indexedElements = elements_textonly.Select((node, index) => new { node, index }).ToList();
                    var top200ByLength = indexedElements
                        //.OrderByDescending(x => x.node.text.Length)
                        .Take(400)
                        .ToList();
                    List<TreeNode> orderedTop200 = top200ByLength.OrderBy(x => x.index).Select(x => x.node).ToList();

                    /// 打id标签
                    string elements_str = "";
                    int char_cnt = 0;
                    for (int i = 0; i < orderedTop200.Count; i++) {
                        orderedTop200[i].id = i.ToString();
                        string element_str = $"{orderedTop200[i].get_string()}\n";
                        elements_str += element_str;

                        char_cnt += element_str.Length;// Utils.GPT.get_token_num(element_str);
                        if (char_cnt > 200000) break;// 7000
                    }

                    return new Tuple<List<TreeNode>, string>(orderedTop200, elements_str);


                } else {
                    Console.Error.WriteLine("Element依赖推断错误：当前UI Tree记录失败");
                    Console.Out.Flush();
                     return null;
                }

            } else {
                Console.Error.WriteLine("Element依赖推断错误: top_window缺失");
                Console.Out.Flush();
                return null;
            }

        }


        public async Task<string> run_gpt(string data_file_path, string graph_filename, string task_goal, string log_file_path) {
            string ret_str = "已为您执行完毕！";
            mainForm.update_app("正在准备执行(GPT)...");
            Console.WriteLine($"Runner start, {data_file_path}");
            Console.Out.Flush();

            // 演示序列
            JArray demonstrated_operations = Utils.read_json(data_file_path) as JArray;
            string demonstrated_operations_str = DependencyExtractor.IndexedInputs(demonstrated_operations);
            demonstrated_operations_str += $"{demonstrated_operations.Count + 1}. End.";

            Console.WriteLine(demonstrated_operations_str);
            Console.Out.Flush();

            // 用演示序列中出现过的窗口作为可选窗口
            JArray available_windows = new JArray();
            foreach (JToken op in demonstrated_operations) {
                if (String.IsNullOrEmpty(op["top_window"]["process_name"].ToString())) {
                    continue;
                }
                if (available_windows.Count == 0) {
                    available_windows.Add(op["top_window"]);
                } else {
                    bool has_window = false;
                    foreach (JToken window in available_windows) {
                        if (UIExtractor.compare_window(window as JObject, op["top_window"] as JObject)) {
                            has_window = true;
                            break;
                        }
                    }
                    if (!has_window) {
                        available_windows.Add(op["top_window"]);
                    }
                }
            }

            // 用演示序列的第一个窗口作为初始窗口
            JObject top_window = demonstrated_operations[0]["top_window"] as JObject;

            // 初始化当前序列
            JArray completed_ops = new JArray();
            JArray all_ops = new JArray();

            //string goal = task_goal;

            // 补充循环任务信息
            JObject graph = Utils.read_json(graph_filename) as JObject;
            string task_type = graph.Value<string>("type");

            if (task_type == "iter") {
                task_goal += Prompt.iterative_goal + "\n";
            }

            JArray operations = graph.Value<JArray>("operations");
            Dictionary<int, JObject> indexed_operations = new Dictionary<int, JObject>();
            foreach (JObject operation in operations) {
                indexed_operations.Add(operations.IndexOf(operation) + 1, operation);
            }
            iter_time = TaskGraph.get_iter_time(operations);
            fill_iter_param_list(indexed_operations);


            List<int> iter_op_indices = new List<int>();
            List<List<string>> iter_elements_str = new List<List<string>>();
            int max_iter_time = 0;

            for (int i = 0; i < indexed_operations.Count; i++) {
                JObject operation = operations[i] as JObject;
                if (operation["param_type"].ToString() == "iter") {
                    iter_op_indices.Add(i+1);
                    List<string> iter_elements_for_op = new List<string>();

                    Dictionary<int, JObject> iter_list = iter_param_list[i+1];

                    foreach (KeyValuePair<int, JObject> kvp in iter_list) {
                        int key = kvp.Key;
                        JObject obj = kvp.Value;

                        if (key == 1) continue;
                        iter_elements_for_op.Add(DependencyExtractor.Element2Text(obj["element"][0] as JObject));
                    }
                    iter_elements_str.Add(iter_elements_for_op);
                    //goal += String.Format("Operation {0}'s parameters is: {1}", iter_index, iter_list_str);

                    max_iter_time = iter_elements_for_op.Count;
                }
            }
            


            int step_idx = 0;
            while (true) {
                // 接收停止信号
                mainForm.down_keys_script_control.Clear();
                if (Utils.automating == false) {
                    Utils.logWriter.Flush();
                    Thread.Sleep(1000);
                    return "自动执行已终止";
                }
                Console.WriteLine($"------------------------- next action ---------------------------");
                Console.Out.Flush();

                step_idx += 1;


                string goal = task_goal;
                // 循环说明
                if (task_type == "iter") {
                    int iter_time = (step_idx - 1) / demonstrated_operations.Count;

                    if (iter_time < max_iter_time) {
                        goal += $"This is the {iter_time+2} st/nd/th iteration. At this iteration";

                        for (int i = 0; i < iter_op_indices.Count; i++) {
                            goal += String.Format(", operation {0}'s parameters is: {1}", iter_op_indices[i], iter_elements_str[i][iter_time]);
                        }

                        goal += "\n";
                    } else {
                        goal += "You have completed all the iterations.";
                        Console.WriteLine("You have completed all the iterations.");
                        Console.WriteLine("===============All Completed ops=================");
                        Console.WriteLine(DependencyExtractor.IndexedInputs(all_ops));
                        break;
                    }
                    
                    
                }


                if ((step_idx - 1)% demonstrated_operations.Count == 0 && task_type == "iter") {
                    completed_ops.Clear();
                }

                // 预测下一个op
                string completed_ops_str = DependencyExtractor.IndexedInputs(completed_ops);
                if (completed_ops.Count == 0) {
                    completed_ops_str = "This is the beginning of the task. No completed operations yet.";
                }

                string refer_type = demonstrated_operations[(step_idx - 1) % demonstrated_operations.Count]["type"].ToString();
                if (step_idx > demonstrated_operations.Count && task_type == "normal") {
                    refer_type = "End";
                }
                //((step_idx - 1) % demonstrated_operations.Count + 1).ToString() + ". " +

                JObject new_op = await get_next_action(demonstrated_operations_str, completed_ops, completed_ops_str, top_window, available_windows, goal, refer_type);

                // op预处理
                if (new_op == null) {
                    Console.WriteLine("===============All Completed ops=================");
                    Console.WriteLine(DependencyExtractor.IndexedInputs(all_ops));
                    break;
                }

                bool update_element = false;


                // 运行
                JObject res = RunSTAOperation(new_op, update_element, op_index: 0);
                

                // 运行结果处理
                if (res == null) {
                    Console.WriteLine("操作执行失败，退出");
                    Console.WriteLine("===============All Completed ops=================");
                    Console.WriteLine(DependencyExtractor.IndexedInputs(all_ops));
                    break;
                }
                //Console.WriteLine(res);

                Utils.append_file(log_file_path, $"{step_idx}. {DependencyExtractor.Input2Text(new_op)}");

                top_window = res["top_window"] as JObject;

                completed_ops.Add(res);
                all_ops.Add(res);
                Console.WriteLine("===============All Completed ops=================");
                Console.WriteLine(DependencyExtractor.IndexedInputs(all_ops));
            }
           

            Utils.logWriter.Flush();
            Thread.Sleep(1000);
            return ret_str;
        }

        public async Task<JObject> get_next_action(string demonstrated_operations_str, JArray completed_ops, string completed_ops_str, JObject top_window, JArray available_windows, string task_goal, string refer_type) {
            Console.WriteLine("start get next action");
            Console.Out.Flush();
            Console.WriteLine(top_window);
            var elements_tuple = await get_elements(top_window);
            List<TreeNode> candidate_elements = elements_tuple.Item1;
            string elements_str = elements_tuple.Item2;

            string windows_str = get_windows(available_windows);


            JObject new_op = new JObject() {
                { "src",  "" },
                { "type", "" },
                { "top_window", top_window }, // 默认延续上一个窗口
                { "param", new JObject() },
            };


            // 查找并完成窗口依赖
            // same_window???

            JArray prompt_messages = Prompt.gpt_next_action.DeepClone() as JArray;
            prompt_messages[1]["content"] = String.Format(prompt_messages[1]["content"].ToString(), demonstrated_operations_str, completed_ops_str, elements_str, windows_str, task_goal, refer_type);
            
            Console.WriteLine("next action prompt:");
            //Console.WriteLine(prompt_messages[0]["content"]);
            string content = prompt_messages[1]["content"].ToString();
            //Console.WriteLine(content.Substring(Math.Max(0, content.Length - 3000)));
            Console.WriteLine(content);

            string ret = Utils.GPT.call_gpt_azure(prompt_messages, temperature: 0.1, top_p: 0.1, model: "gpt-4o");
            Console.WriteLine(ret);

            var regex = new Regex(@"Type:\s*(?<Type>[^,]+)(?:,\s*(?:Element:\s*id\s*=\s*(?<ElementId>[^\]]+\])|Window:\s*id\s*=\s*(?<WindowId>.+)|Url:\s*""(?<Url>[^""]+)""|Key:\s*""(?<Key>[^""]+)""|Text:\s*""(?<Text>[^""]*)""))*");
            //var regex = new Regex(@"
            //    Element:\s*id\s*=\s*(?<ElementId>.+)|
            //    Window:\s*id\s*=\s*(?<WindowId>.+)|
            //    Url:\s*""(?<Url>.+)""|
            //    Key:\s*""(?<Key>.+)""|
            //    Text:\s*""(?<Text>.*)""
            //", RegexOptions.IgnorePatternWhitespace);
            //new Regex(@"Type:\s*(?<Type>[^,]+)(?:,\s*(?:Element:\s*id\s*=\s*(?<ElementId>.+)|Window:\s*id\s*=\s*(?<WindowId>.+)|Url:\s*""(?<Url>.+)""|Key:\s*""(?<Key>.+)""|Text:\s*""(?<Text>.*)""))*");

            try {

                var match = regex.Match(ret);

                if (match.Success) {
                    string type_infer = match.Groups["Type"].Value.Trim('.');
                    string type = refer_type;
                    //if (type_infer == "End") {
                    //    type = type_infer;
                    //}
                    if (refer_type == "End") {
                        type = type_infer;
                    }
                    string elementIdStr = match.Groups["ElementId"].Success ? match.Groups["ElementId"].Value : null;
                    string text = match.Groups["Text"].Success ? match.Groups["Text"].Value : null;
                    string url = match.Groups["Url"].Success ? match.Groups["Url"].Value : null;
                    string key = match.Groups["Key"].Success ? match.Groups["Key"].Value : null;
                    int WindowId = match.Groups["WindowId"].Success ? int.Parse(match.Groups["WindowId"].Value.Trim('[').Trim(']')) : -1;

                    if (String.IsNullOrEmpty(text) && type == "TextInput") {
                        text = "";
                    }

                    new_op["type"] = type;

                    if (type == "End") return null;

                    if (text != null) {
                        new_op["param"]["text"] = text;
                    }

                    if (url != null) {
                        new_op["param"]["url"] = url;
                    }

                    if (key != null) {
                        new_op["param"]["keydata"] = key;
                    }

                    if (elementIdStr != null) {
                        string trimmedStr = elementIdStr.Trim('[', ']');
                        Console.WriteLine("ElementIdStr: " + trimmedStr);
                        int[] elementIds = trimmedStr
                            .Split(',')
                            .Select(int.Parse)
                            .ToArray();

                        JArray elements = new JArray();
                        foreach (var elementId in elementIds) {
                            elements.Add(candidate_elements[elementId].json_object_without_list());
                        }
                        new_op["param"]["element"] = elements;
                    }

                    if (WindowId != -1) {
                        new_op["top_window"] = available_windows[WindowId];
                        new_op["param"]["window"] = available_windows[WindowId];
                    }

                    if (new_op["top_window"]["process_name"].ToString() == "Chrome" || type == "NewTab") {
                        new_op["src"] = "chrome";
                    }




                    //// 补丁：chrome paste操作补充参数为上一个click的元素 ???

                    if (new_op["src"].ToString() == "chrome"
                        && new_op["type"].ToString() == Operation.Paste.ToString()
                        && completed_ops.Count > 0
                        && completed_ops.Last()["src"].ToString() == "chrome"
                        && completed_ops.Last()["type"].ToString() == Operation.Click.ToString()
                        && ((JArray)completed_ops.Last()["param"]["element"]).Count > 0) {
                        new_op["param"]["element"] = completed_ops.Last()["param"]["element"];
                    }




                    Console.WriteLine(new_op);






                    return new_op;

                } else {
                    Console.WriteLine($"next action from gpt解析失败：{ret}");
                    new_op["type"] = "None";
                    return new_op;
                    //return null;
                }
            } catch (Exception e) {
                Console.WriteLine($"解析失败，跳过");
                new_op["type"] = "None";
                return new_op;
                //return null;
            }
        }


        public async Task<string> run(string graph_filename, string log_file_path) {
            string ret_str = "已为您执行完毕！";
            mainForm.update_app("正在准备执行...");
            JObject graph = Utils.read_json(graph_filename) as JObject;
            string task_type = graph.Value<string>("type");
            JArray operations = graph.Value<JArray>("operations");
            
            // from operations to indexed operations
            Dictionary<int, JObject> indexed_operations = new Dictionary<int, JObject>();
            foreach (JObject operation in operations) {
                if (operation.ContainsKey("index")) {
                    indexed_operations.Add(int.Parse(operation["index"].ToString()), operation);
                } else {
                    indexed_operations.Add(operations.IndexOf(operation) + 1, operation);
                }
            }

            JArray dependencies = null;

            //check_slot(operations);

            Console.WriteLine($"Runner start, task type: {task_type}");
            Console.Out.Flush();
            all_ops.Clear();
            int step_idx = 0;
            if (task_type == "iter") { 
                dependencies = graph.Value<JArray>("dependencies_iterable");
                // 找出循环次数
                iter_time = TaskGraph.get_iter_time(operations);
                Console.WriteLine($"iter time: {iter_time}");
                Console.Out.Flush();

                // 先找出迭代点的参数列表
                fill_iter_param_list(indexed_operations);
                mainForm.update_app("正在执行...");
                for (int i = 0; i < iter_time; i++) {
                    int iteration_number = i + 2; // 用户已做是第一遍，自动执行从第二遍开始
                    Console.WriteLine($"====== iter number: {iteration_number}");
                    Console.Out.Flush();
                    bool success = true;
                    new_ops.Clear();
                    not_chrome_yet = true;
                    foreach (int op_index in indexed_operations.Keys) {
                        mainForm.down_keys_script_control.Clear();
                        if (Utils.automating == false) {
                            Utils.logWriter.Flush();
                            Thread.Sleep(1000);
                            return "自动执行已终止";
                        }
                        Console.WriteLine($"--------- start relay op {op_index} {indexed_operations[op_index]["type"]}");
                        Console.Out.Flush();
                        step_idx += 1;

                        JObject new_op = await get_param(indexed_operations, op_index, dependencies, iteration_number);
                        if (new_op == null || Utils.automating == false) {
                            //Console.WriteLine($"!!!!!--- get param failed");
                            success = false;
                            ret_str = $"执行中止，错误步骤：{op_index} {indexed_operations[op_index]["type"]} 无法确定参数";
                            break;
                        }
                        
                        //JObject print_param = new JObject(new_op["param"] as JObject);
                        //if (print_param.ContainsKey("element")) {
                        //    foreach (JObject element in print_param["element"] as JArray) {
                        //        element.Remove("list");
                        //    }
                        //}
                        //Console.WriteLine(print_param);
                        //Console.Out.Flush();

                        bool update_element = dependencies.Where(dependency => (dependency["type"].Value<string>() != "Structure" || dependency["additional"].Value<string>() != "same window"))
                                              .Any(dependency => dependency["inputs"] is JArray inputsArray &&
                                                   inputsArray.Any(input => input.Value<int>() == op_index));
                        //Console.WriteLine("!!!Update element:" + update_element);
                        JObject res = RunSTAOperation(new_op, update_element, op_index);
                        Utils.append_file(log_file_path, $"{step_idx}. {DependencyExtractor.Input2Text(new_op)}");
                        //Console.WriteLine("!!!Update element res:" + op_index + " " + res);
                        if (res == null || Utils.automating == false) { // 执行失败
                            Console.WriteLine($"--------- replay op {op_index} {indexed_operations[op_index]["type"]} failed!!");
                            Console.Out.Flush();
                            new_ops.Add(op_index, new_op);
                            all_ops.Add(new_op);
                            success = false;
                            //ret_str = $"执行中止，错误步骤：{op_index} {indexed_operations[op_index]["type"]}";
                            //break;
                        } else {
                            new_ops.Add(op_index, res);
                            all_ops.Add(res);
                            Console.WriteLine($"--------- replay op {op_index} {indexed_operations[op_index]["type"]} done");
                            Console.Out.Flush();
                        }

                        Console.WriteLine(DependencyExtractor.IndexedInputs(all_ops));
                        Console.Out.Flush();
                    }
                    //if (!success) break;
                    Thread.Sleep(Utils.Config.wait_seconds_between_iter * 1000);
                }

                Console.WriteLine("runner done");
                Console.Out.Flush();

            } else if (task_type == "normal") {
                dependencies = graph.Value<JArray>("dependencies");

                new_ops.Clear();
                not_chrome_yet = true;
                foreach (int op_index in indexed_operations.Keys) {
                    mainForm.down_keys_script_control.Clear();
                    if (Utils.automating == false) {
                        Utils.logWriter.Flush();
                        Thread.Sleep(1000);
                        return "自动执行已终止";
                    }
                    Console.WriteLine($"--------- start relay op {op_index} {indexed_operations[op_index]["type"]}");
                    Console.Out.Flush();

                    step_idx += 1;

                    JObject new_op = await get_param(indexed_operations, op_index, dependencies);
                    
                    //if (new_op != null) {
                    //    JObject print_param = new JObject(new_op["param"] as JObject);
                    //    if (print_param.ContainsKey("element")) {
                    //        foreach (JObject element in print_param["element"] as JArray) {
                    //            element.Remove("list");
                    //        }
                    //    }
                    //    Console.WriteLine(print_param);
                    //    Console.Out.Flush();
                    //}
                    
                    bool update_element = dependencies.Where(dependency => (dependency["type"].Value<string>() != "Structure" || dependency["additional"].Value<string>() != "same window"))
                                          .Any(dependency => dependency["inputs"] is JArray inputsArray &&
                                               inputsArray.Any(input => input.Value<int>() == op_index));

                    JObject res = RunSTAOperation(new_op, update_element, op_index);

                    Utils.append_file(log_file_path, $"{step_idx}. {DependencyExtractor.Input2Text(new_op)}");

                    if (res == null || Utils.automating == false) { // 执行失败
                        new_ops.Add(op_index, new_op);
                        all_ops.Add(new_op);
                        Console.WriteLine($"--------- replay op {op_index} {indexed_operations[op_index]["type"]} failed!!");
                        Console.Out.Flush();
                        //ret_str = $"执行中止，错误步骤：{op_index} {indexed_operations[op_index]["type"]}";
                        //break;
                    } else {
                        new_ops.Add(op_index, res);
                        all_ops.Add(res);
                        Console.WriteLine($"--------- replay op {op_index} {indexed_operations[op_index]["type"]} done");
                        Console.Out.Flush();
                    }

                    Console.WriteLine(DependencyExtractor.IndexedInputs(all_ops));
                    Console.Out.Flush();
                }
                Console.WriteLine("runner done");
                Console.Out.Flush();
            }

            Utils.logWriter.Flush();
            Thread.Sleep(1000);
            return ret_str;
        }


        // 获取迭代点的参数列表iter_param_list
        // 目前只支持即时accessibility列表

        public void fill_iter_param_list(Dictionary<int, JObject> indexed_operations) {
            foreach (int op_index in indexed_operations.Keys) {

                JObject op = indexed_operations[op_index] as JObject;
                string param_type = op.Value<string>("param_type");
                //Console.WriteLine($"fill iter param for op {op_index}");
                if (param_type == "iter") {
                    // 对每个type为iter（即迭代点）的步骤

                    // 第一步原始数据
                    set_2d_dict_value(iter_param_list, op_index, 1, op["param"] as JObject);

                    List<List<JObject>> new_elements_list = new List<List<JObject>>();

                    if (!((JObject)op["param"]).ContainsKey("element")
                            || ((JArray)op["param"]["element"]).Count == 0) {
                        Console.Error.WriteLine("fill_iter_param_list: 执行错误：循环操作不含元素参数");
                        Console.Out.Flush();
                        continue;
                    }

                    // 迭代推断
                    JArray elements = op["param"]["element"] as JArray;
                    foreach (JObject element in elements) {
                        List<JObject> new_element_all_iter = new List<JObject> { };

                        JObject list = element["list"] as JObject;
                        if (list.ContainsKey("direction") && list["direction"].ToString() != "none") {
                            string direction = list["direction"].ToString();
                            if (list.ContainsKey(direction) && list[direction].HasValues) {
                                JArray siblings = list[direction]["siblings"] as JArray;
                                int new_index = -1;
                                foreach (JObject sibling in siblings) {
                                    //Console.WriteLine($"check siblings {sibling["index"]}");
                                    if (sibling["selected"].ToString() == "true") {
                                        JObject new_element = new JObject(sibling["element"] as JObject);
                                        // 重设列表信息
                                        new_index = int.Parse(sibling["index"].ToString());
                                        JObject new_list = new JObject(list);
                                        if (new_list.ContainsKey("horizontal")) {
                                            new_list["horizontal"]["index"] = new_index;
                                        }
                                        if (new_list.ContainsKey("vertical")) {
                                            new_list["vertical"]["index"] = new_index;
                                        }
                                        new_element["list"] = new_list;


                                        new_element_all_iter.Add(new_element);
                                    }
                                }

                            } else {
                                Console.Error.WriteLine("fill_iter_param_list: 执行错误：某个元素循环方向数据缺失");
                                Console.Out.Flush();
                                continue;
                            }
                        } else {
                            // 不迭代，不变
                            for (int i = 0; i < iter_time; i++) {
                                new_element_all_iter.Add(element);
                            }
                        }

                        if (new_element_all_iter.Count != iter_time) {
                            Console.Error.WriteLine($"fill_iter_param_list: 执行错误：未找到足够的可循环元素 op {op_index}");
                            Console.Out.Flush();
                            continue;
                        }

                        new_elements_list.Add(new_element_all_iter);
                    }

                    for (int iter = 0; iter < iter_time; iter++) {
                        int iteration_number = iter + 2;
                        //Console.WriteLine($"build iter elements {iter + 1} / {iter_time}");
                        JArray new_elements = new JArray();
                        for (int element_index = 0; element_index < new_elements_list.Count; element_index++) {
                            new_elements.Add(new_elements_list[element_index][iter]);
                        }

                        JObject new_param = new JObject() { { "element", new_elements } };
                        set_2d_dict_value(iter_param_list, op_index, iteration_number, new_param);
                    }



                } // end if
            } // end each op

        }


        // op_index:从0开始计数
        // 随取随用
        public async Task<JObject> get_param(Dictionary<int, JObject> indexed_operations, int op_index, JArray dependencies, int iteration_number=0) {
            Console.WriteLine("start get param");
            Console.Out.Flush();
            JObject op = indexed_operations[op_index] as JObject;

            JObject new_op = new JObject() {
                { "src", op.Value<string>("src") },
                { "type", op.Value<string>("type") },
                { "top_window", op["top_window"] },
                { "param", op["param"] },
            };


            // 查找并完成窗口依赖
            IEnumerable<JObject> window_dependencies = dependencies.OfType<JObject>()
                                          .Where(jobj => ((int)jobj["output"] == op_index
                                                          && jobj["type"].ToString() == "Structure"
                                                          && jobj["additional"].ToString() == "same window"));
            new_op = param_infer_from_dependency_structure(indexed_operations, window_dependencies, new_op);
            if (window_dependencies.Count() > 0) {
                same_window = true;
            } else {
                same_window = false;
            }


            // 确定新的param
            string param_type = op.Value<string>("param_type");
            if (param_type == "normal") {
                // 1.固定或依赖

                // 查找Text/Element依赖关系，仅有一个
                IEnumerable<JObject> result = dependencies.OfType<JObject>()
                                              .Where(jobj => ((int)jobj["output"] == op_index 
                                                              && jobj["type"].ToString() != "Structure"));
                JObject dependency = null;
                if (result.Count() == 1) {
                    dependency = result.First();
                }

                if (dependency != null) { // 有依赖关系，调用
                    new_op = await param_infer_from_dependency(indexed_operations, dependency, new_op, iteration_number);
                    if (new_op == null) return null;                
                } else { // 固定
                    new_op["param"] = op["param"];
                }
            
            } else if (param_type == "slot") {
                // 2.输入参数

                if (op.ContainsKey("slot_value")) {
                    JObject slot_value = op["slot_value"] as JObject;
                    if (slot_value.ContainsKey("text")) {
                        new_op["param"]["text"] = op["slot_value"]["text"];
                    }
                    if (slot_value.ContainsKey("element")) {
                        Console.WriteLine("get slot element" + op["slot_value"]["element"]);
                        new_op["param"]["element"] = op["slot_value"]["element"];
                    }
                    if (slot_value.ContainsKey("top_window")) {
                        new_op["top_window"] = slot_value["top_window"];
                    }
                    
                } else {
                    Console.WriteLine("执行错误：输入参数未确定");
                    Console.Out.Flush();
                    return null;
                }

            } else if (param_type == "iter") {
                // 3.元素迭代
                new_op["param"] = iter_param_list[op_index][iteration_number];

            } else {
                Console.WriteLine("执行错误：param_type不存在");
                Console.Out.Flush();
                return null;
            }

            // 查找并完成结构依赖，可能有多个
            IEnumerable<JObject> structure_dependencies = dependencies.OfType<JObject>()
                                          .Where(jobj => ((int)jobj["output"] == op_index
                                                          && jobj["type"].ToString() == "Structure"
                                                          && jobj["additional"].ToString() != "same window"));
            new_op = param_infer_from_dependency_structure(indexed_operations, structure_dependencies, new_op);


            // 补丁：chrome paste操作补充参数为上一个click的元素
            if (op["src"].ToString() == "chrome" && op["type"].ToString() == Operation.Paste.ToString() 
                && op_index > 0
                && indexed_operations[op_index - 1]["src"].ToString() == "chrome"
                && indexed_operations[op_index - 1]["type"].ToString() == Operation.Click.ToString()) {
                JObject new_last_param = new_ops[op_index - 1]["param"] as JObject;
                if (new_last_param.ContainsKey("element") && ((JArray)new_last_param["element"]).Count > 0) {
                    JObject new_element = new_last_param["element"][0] as JObject;

                    if (!((JObject)new_op["param"]).ContainsKey("element")) {
                        ((JObject)new_op["param"]).Add("element", new JArray());
                    }
                    if (((JArray)new_op["param"]["element"]).Count == 0) {
                        ((JArray)new_op["param"]["element"]).Add(new_element);
                    } else {
                        new_op["param"]["element"][0] = new_element;
                    }
                }
                
            }

            Console.WriteLine("get param done");
            Console.Out.Flush();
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
        public async Task<JObject> param_infer_from_dependency(Dictionary<int, JObject> indexed_operations, JObject dependency, JObject new_op, int iteration_number=0) {
            List<int> inputs = ((JArray)dependency["inputs"]).Select(jv => (int)jv).ToList();
            int output = dependency.Value<int>("output");
            string type = dependency.Value<string>("type");
            string dep_class = dependency.Value<string>("class");
            string additional = dependency.Value<string>("additional");

            JObject output_op = indexed_operations[output];
            JObject top_window = new_op["top_window"] as JObject;

            /*
            if (Utils.call_gpt == false) {
                new_op["param"] = output_op["param"];
                return new_op;
            }
            */


            // 如果param有text就是text类型，否则为element类型
            /*
               "param": {
                    "text"?: <string>,
                    "element"?: List<ElementData>,
                    "url"?: <string>,
                    "keydata"?: <string>
                },
            */
            bool is_iter = false;
            List<JObject> inputs_param = new List<JObject>();

            foreach (int input in inputs) {
                if (input > 0) {
                    JObject input_op = indexed_operations[input];
                    inputs_param.Add(input_op["param"] as JObject);
                } else {
                    is_iter = true;
                    inputs_param.Add(new JObject() { { "iteration_number", iteration_number } });
                }
            }

            List<JObject> new_inputs_param = new List<JObject>();
            foreach (int input in inputs) {
                if (input > 0 && new_ops.ContainsKey(input)) {
                    new_inputs_param.Add(new_ops[input]["param"] as JObject);
                } else if (input == 0) {
                    new_inputs_param.Add(new JObject() { { "iteration_number", iteration_number } });
                }
            }
            


            if (type == "Text") {
                if (!is_iter) {
                    // 1. Text依赖普通版
                    Console.WriteLine("Semantic Dependency: Text Normal");
                    Console.Out.Flush();
                    string prompt_text_infer_path = Path.Combine(Utils.res_dir, "prompt-text-infer.txt");
                    string prompt_text_infer = File.ReadAllText(prompt_text_infer_path);
                    // relation
                    string xs = inputs.Count == 1 ? "x" : "x1";
                    for (int i = 1; i < inputs.Count; i++) {
                        xs += $", x{i + 1}";
                    }
                    string relation = $"y={dep_class}<{additional}>({xs})"; // y={dep_class}<{additional}>({xs})

                    // inputs & output example
                    string inputs_str = inputs.Count == 1 ? $"x: {get_param_string_infer(inputs_param[0])}"
                                                        : $"x1: {get_param_string_infer(inputs_param[0])}";
                    for (int i = 1; i < inputs_param.Count; i++) {
                        inputs_str += "\n";
                        inputs_str += $"x{i + 1}: {get_param_string_infer(inputs_param[i])}";
                    }

                    string output_str = $"y: {get_param_string_infer(output_op["param"] as JObject, text_only: true)}";

                    // new inputs
                    string new_inputs = "";
                    if (new_inputs_param.Count > 0) {
                        new_inputs = new_inputs_param.Count == 1 ? $"new x: {get_param_string_infer(new_inputs_param[0])}"
                                                                        : $"new x1: {get_param_string_infer(new_inputs_param[0])}";
                    }
                    
                    for (int i = 1; i < new_inputs_param.Count; i++) {
                        new_inputs += "\n";
                        new_inputs += $"new x{i + 1}: {get_param_string_infer(new_inputs_param[i])}";
                    }

                    prompt_text_infer = prompt_text_infer.Replace("/*RELATION*/", relation);
                    prompt_text_infer = prompt_text_infer.Replace("/*INPUTS*/", inputs_str);
                    prompt_text_infer = prompt_text_infer.Replace("/*OUTPUT*/", output_str);
                    prompt_text_infer = prompt_text_infer.Replace("/*NEW_INPUTS*/", new_inputs);

                    //prompt_text_infer = prompt_text_infer.Replace("\"", "\\\"").Replace(Environment.NewLine, "\\n");

                    Console.WriteLine(prompt_text_infer);
                    Console.Out.Flush();
                    if (Utils.call_gpt == false) {
                        new_op["param"] = output_op["param"];
                        return new_op;
                    }
                    string res = Utils.GPT.call_gpt_azure(Utils.GPT.construct_message("", prompt_text_infer), 0.5, 0.5, "gpt-4o");
                    Console.WriteLine(res);
                    Console.Out.Flush();
                    Match match = Regex.Match(res, @"Text:\s*""([\s\S]+)""");

                    if (match.Success) {
                        new_op["param"]["text"] = match.Groups[1].Value.Replace("\\\"", "\"");
                        return new_op;

                    } else {
                        Console.Error.WriteLine("Text依赖推断格式错误");
                        Console.Out.Flush();
                    }
                } else {
                    // 2. Text依赖迭代版
                    Console.WriteLine("Semantic Dependency: Text Iterative");
                    Console.Out.Flush();
                    // 如果没有则初始化
                    if (!iter_params_inferred.ContainsKey(output) 
                        || !iter_params_inferred[output].ContainsKey(iteration_number)) {
                        string prompt_text_infer_path = Path.Combine(Utils.res_dir, "prompt-text-infer-iter.txt");
                        string prompt_text_infer = File.ReadAllText(prompt_text_infer_path);
                        // relation
                        string xs = inputs.Count == 1 ? "" : "x, ";
                        xs += "iteration number";

                        string relation = $"y={dep_class}<{additional}>({xs})";

                        set_2d_dict_value(iter_params_inferred, output, 1, output_op["param"] as JObject);


                        // inputs for all iters
                        string inputs_iters_intro = "Here are parameter x in each iteration.";

                        Dictionary<int, string> inputs_iters = new Dictionary<int, string>();
                        // 从第一次循环开始都加进去
                        for (int iter = 1; iter < iter_time + 2; iter++) {

                            List<JObject> inputs_iter_param = new List<JObject>();
                            foreach (int input in inputs) {
                                if (input > 0) {
                                    JObject input_iter_param = iter_param_list[input][iter];
                                    inputs_iter_param.Add(input_iter_param);
                                }
                            }

                            // inputs
                            string inputs_iter = "";
                            if (inputs_iter_param.Count > 0) {
                                inputs_iter += get_param_string_infer(inputs_iter_param[0]);
                            }
                            for (int i = 1; i < inputs_iter_param.Count; i++) {
                                inputs_iter += $" {get_param_string_infer(inputs_iter_param[i])}";
                            }

                            inputs_iters[iter] = inputs_iter;

                            inputs_iters_intro += $"\nx{iter}: {inputs_iter}";
                        }

                        // 已经推断出的列表
                        string to_infer = $"relation: {relation}\n"; //iteration number: {iter}\\n //

                        for (int iter = 1; iter <= iteration_number; iter++) {
                            if (iter < iteration_number) {
                                string output_str = get_param_string_infer(iter_params_inferred[output][iter], text_only: true);
                                to_infer += $"x{iter}: {inputs_iters[iter]}\ny{iter}: {output_str}\n";
                            } else {
                                to_infer += $"x{iter}: {inputs_iters[iter]}\ny{iter}: ";
                            }

                        }


                        prompt_text_infer = prompt_text_infer.Replace("/*RELATION*/", relation);
                        prompt_text_infer = prompt_text_infer.Replace("/*INPUTS_ITERS*/", inputs_iters_intro);
                        prompt_text_infer = prompt_text_infer.Replace("/*TO_INFER*/", to_infer);

                        //prompt_text_infer = prompt_text_infer.Replace("\"", "\\\"").Replace(Environment.NewLine, "\\n");

                        Console.WriteLine(prompt_text_infer);
                        Console.Out.Flush();

                        string res = Utils.GPT.call_gpt_azure(Utils.GPT.construct_message("", prompt_text_infer), 0.5, 0.5, "gpt-4o");
                        Console.WriteLine(res);
                        Console.Out.Flush();
                        // 匹配y{iteration_number}
                        Match match_y_iteration_number = Regex.Match(res, @"Text:\s*""([^""]+)""");

                        if (match_y_iteration_number.Success) {
                            string infer_text = match_y_iteration_number.Groups[1].Value.Replace("\\\"", "\""); ;
                            Console.WriteLine(infer_text);
                            Console.Out.Flush();
                            set_2d_dict_value(iter_params_inferred, output, iteration_number, new JObject() { { "text", infer_text } });

                        } else {
                            Console.Error.WriteLine("Text依赖推断格式错误");
                            Console.Out.Flush();
                            // return null;
                            // 失败则返回原参数
                            new_op["param"] = output_op["param"];
                            return new_op;
                        }

                        // 匹配y{iteration_number+1}, y{iteration_number+2}, ...
                        MatchCollection matches = Regex.Matches(res, @"y(\d+): Text:\s*""([^""]+)""");

                        foreach (Match match in matches) {
                            int infer_iter = int.Parse(match.Groups[1].Value);
                            string infer_text = match.Groups[2].Value.Replace("\\\"", "\""); ;
                            Console.WriteLine(infer_text);
                            Console.Out.Flush();
                            set_2d_dict_value(iter_params_inferred, output, infer_iter, new JObject() { { "text", infer_text } });
                        }
                    }

                    new_op["param"]["text"] = iter_params_inferred[output][iteration_number]["text"];
                    //Console.WriteLine(new_op);
                    return new_op;

                }
            } else if (type == "Element") {
                // 3. Element依赖
                Console.WriteLine("Semantic Dependency: Element");
                Console.Out.Flush();
                // relation
                string xs = inputs.Count == 1 ? "x" : "x1";
                for (int i = 1; i < inputs.Count; i++) {
                    xs += $", x{i + 1}";
                }
                string relation = $"y={dep_class}<{additional}>({xs})";

                // inputs & output example
                string inputs_str = inputs.Count == 1 ? $"x: {get_param_string_infer(inputs_param[0])}"
                                                    : $"x1: {get_param_string_infer(inputs_param[0])}";
                for (int i = 1; i < inputs_param.Count; i++) {
                    inputs_str += "\n";
                    inputs_str += $"x{i + 1}: {get_param_string_infer(inputs_param[i])}";
                }

                string output_str = $"y: {get_param_string_infer(output_op["param"] as JObject, element_only: true)}";
                string old_y_type = output_op["param"]["element"][0]["type"].ToString();
                string op_type = output_op["type"].ToString();
                bool no_column_header = !((JObject)output_op["param"]["element"][0]["description"]).ContainsKey("column_header");

                // new inputs
                string new_inputs = "";
                if (new_inputs_param.Count > 0) {
                    new_inputs = new_inputs_param.Count == 1 ? $"new x: {get_param_string_infer(new_inputs_param[0])}"
                                                                    : $"new x1: {get_param_string_infer(new_inputs_param[0])}";
                    for (int i = 1; i < new_inputs_param.Count; i++) {
                        new_inputs += "\n";
                        new_inputs += $"new x{i + 1}: {get_param_string_infer(new_inputs_param[i])}";
                    }
                }

                // elements on screen
                string elements_str = "";
                if (top_window != null && top_window.ContainsKey("process_name")) {
                    string process_name = top_window["process_name"].ToString();
                    // 切换
                    UIController.windowFocusChange(false, top_window);
                    JObject uitree_item = null;
                    JObject target_top_window = null;
                    if (top_window.ContainsKey("title"))
                        target_top_window = top_window;

                    if (process_name == "Chrome") {
                        Thread.Sleep(2500);
                        JObject send_op = new JObject {
                            { "type", "uitree" },
                            { "op", type },
                            { "param", "" }
                        };
                        this.uitree = null;
                        if (Utils.automating) {
                            Utils.getting_uitree = true;
                            Utils.extension.send(send_op.ToString(formatting: Formatting.None));

                            // 信号量阻塞
                            Utils.waiting_cnt += 1;
                            await Utils.semaphore.WaitAsync();
                        }

                        if (this.uitree != null) {
                            uitree_item = this.uitree["uitree"] as JObject;
                        }
                        
                        
                    } else {
                        // 获取element列表
                        Thread.Sleep(2500);
                        Stopwatch alltime = new Stopwatch();
                        alltime.Start();

                        var element_arr = UIController.cache_uitree(target_top_window: target_top_window);
                        uitree_item = UIController.record_uitree_run(element_arr);
                        if (uitree_item != null) {
                            uitree_item = uitree_item["uitree"] as JObject;
                        }

                        alltime.Stop();
                        TimeSpan tt = alltime.Elapsed;
                        double at = tt.TotalMilliseconds;
                        Console.WriteLine("RECORD total run time: " + at.ToString());
                        Console.Out.Flush();
                    }
                    
                    

                    if (uitree_item != null) {
                        ElementTree element_tree = UIExtractor.ui2tree(uitree_item, process_name);
                        List<TreeNode> elements_textonly = new List<TreeNode>();
                        //element_tree.print();
                        /// 过滤
                        for (int i = 0; i < element_tree.elements.Count; i++) {
                            // 对于excel，过滤掉text为空且（description没有column_header）的
                            if (process_name == "EXCEL") {
                                if (element_tree.elements[i].text == "") {
                                    if (!(element_tree.elements[i].description.ContainsKey("column_header")
                                         //&& element_tree.elements[i].description.ContainsKey("other_properties")
                                         ) && element_tree.elements[i].type == "DataItem") {
                                        continue;
                                    }
                                }
                                //if (no_column_header && element_tree.elements_textonly[i].description.ContainsKey("column_header")) {
                                //    continue;
                                //}
                            }

                            if (process_name == "Chrome" && element_tree.elements[i].text.Length < 10 && element_tree.elements[i].name == "" 
                                // && element_tree.elements[i].description.IsNullOrEmpty() 
                                && element_tree.elements[i].type != "INPUT" && element_tree.elements[i].type != "TEXTAREA") {
                                continue;
                            }

                            if (process_name == "Chrome" && element_tree.elements[i].left == 0 && element_tree.elements[i].right == 0 && element_tree.elements[i].top == 0 && element_tree.elements[i].bottom == 0) {
                                continue;
                            }

                            //List<List<string>> type_group = new List<List<string>>() {
                            //    { new List<string>() { "MAIN", "P", "DIV", "BLOCKQUOTE", "A", "H1", "H2", "H3", "H4", "H5", "H6", "B", "TD", "SPAN" } },
                            //    { new List<string>() { "INPUT", "TEXTAREA" } },
                            //};

                            //List<string> this_type_group = null;
                            //if (!(op_type == "Click" && old_y_type == "A")) {
                            //    foreach (List<string> tmp in type_group) {
                            //        if (tmp.Contains(old_y_type)) {
                            //            this_type_group = tmp;
                            //            break;
                            //        }
                            //    }
                            //}

                            //// 试验：只选择和旧的y一样类型/一组的element作为备选
                            //if ((this_type_group == null && element_tree.elements_textonly[i].type != old_y_type)
                            //    || this_type_group != null && !this_type_group.Contains(element_tree.elements_textonly[i].type)) {
                            //    continue;
                            //}

                            elements_textonly.Add(element_tree.elements[i]);
                        }

                        /// 根据text长度对元素进行排序，取前200个，但保持顺序不变
                        /// （todo：可以改成别的规则或语义匹配度）
                        var indexedElements = elements_textonly.Select((node, index) => new { node, index }).ToList();
                        var top200ByLength = indexedElements
                            .OrderByDescending(x => x.node.text.Length)
                            .Take(300)
                            .ToList();
                        var orderedTop200 = top200ByLength.OrderBy(x => x.index).Select(x => x.node).ToList();

                        /// 打id标签
                        int char_cnt = 0;
                        for (int i = 0; i < orderedTop200.Count; i++) {
                            orderedTop200[i].id = i.ToString();
                            string element_str = $"{orderedTop200[i].get_string(info: false)}\n";
                            elements_str += element_str;

                            char_cnt += element_str.Length;// Utils.GPT.get_token_num(element_str);
                            if (char_cnt > 200000) break;// 7000
                        }

                 

                        JArray prompt_messages = new JArray() {
                            new JObject() {
                                { "role", "system" },
                                { "content",  "You are an intelligent agent, and you need to choose the most possible element(s) y that should be click or select from the available elements on the current screen, based on the instruction (relate), and print out the element id in the list format id=[\"<the chosen id>\", ..]. There might be multiple elements. You should filter out those irrelevant and meaningless elements, and choose the most suitable element(s). 你应该选择最符合要求的、信息最全的一个element。" }
                            },
                            new JObject() {
                                { "role", "user" },
                                { "content",  String.Format(Prompt.element_infer, elements_str, relation, inputs_str, output_str, new_inputs) }
                            },
                        };



                        Console.WriteLine(prompt_messages);


                        Console.WriteLine(prompt_messages[0]["content"]);

                        Thread.Sleep(500);
                        string res = Utils.GPT.call_gpt_azure(
                            prompt_messages,
                            0,
                            0.1,
                            model: "gpt-4o"
                        );
                        Console.WriteLine(res);
                        Console.Out.Flush();


                        Match match = Regex.Match(res, @"id=\[(.*)\]");

                        if (match.Success) {
                            Console.WriteLine(match.Groups[1].Value);
                            string[] ids_str = match.Groups[1].Value.Split(',');
                            JArray elements = new JArray();
                            foreach (string id_str in ids_str) {
                                string id_str_num = id_str.Trim().Trim('\"');
                                try {
                                    int element_id = int.Parse(id_str_num);
                                    TreeNode element = orderedTop200[element_id];
                                    // 对选中的元素补充列表信息
                                    element.list = UIExtractor.extend_param_element_node(element, 100);
                                    elements.Add(element.json_object());
                                    if (new_op["type"].ToString() == "SelectText") {
                                        new_op["param"]["text"] = element.text;
                                    }
                                    
                                } catch (Exception ex) {
                                    Console.Error.WriteLine($"Element依赖推断:数字格式错误: {id_str}");
                                    Console.Out.Flush();
                                    // return null;
                                    // 失败则返回原参数
                                    new_op["param"] = output_op["param"];
                                    return new_op;
                                }
                                

                            }

                            new_op["param"]["element"] = elements;
                            //Console.WriteLine(new_op);
                            return new_op;


                        } else {
                            Console.Error.WriteLine($"Element依赖推断：格式错误， {res}");
                            Console.Out.Flush();
                            // return null;
                            // 失败则返回原参数
                            new_op["param"] = output_op["param"];
                            return new_op;
                        }


                    } else {
                        Console.Error.WriteLine("Element依赖推断错误：当前UI Tree记录失败");
                        Console.Out.Flush();
                        // return null;
                        // 失败则返回原参数
                        new_op["param"] = output_op["param"];
                        return new_op;
                    }

                    
                    
                } else {
                    Console.Error.WriteLine("Element依赖推断错误: top_window缺失");
                    Console.Out.Flush();
                    // return null;
                    // 失败则返回原参数
                    new_op["param"] = output_op["param"];
                    return new_op;
                }
                


            }
            // 失败则返回原参数
            new_op["param"] = output_op["param"];
            return new_op;
        }

        JObject param_infer_from_dependency_structure(Dictionary<int, JObject> indexed_operations, IEnumerable<JObject> structure_dependencies, JObject new_op) {

            foreach (JObject structure_dependency in structure_dependencies) {
                List<int> inputs = ((JArray)structure_dependency["inputs"]).Select(jv => (int)jv).ToList();
                int output = structure_dependency.Value<int>("output");
                string type = structure_dependency.Value<string>("type");
                string dep_class = structure_dependency.Value<string>("class");
                string additional = structure_dependency.Value<string>("additional");

                JObject output_op = indexed_operations[output] as JObject;
                JObject input_op_new = new_ops[inputs[0]];

                if (type == "Structure") {
                    Match match_same_list = Regex.Match(additional, @"(\d+): same (\w+) with interval (-?\d+) as (\d+)");
                    Match match_same = Regex.Match(additional, @"(\d+): same element as (\d+)");
                    if (match_same_list.Success) {
                        // 1. same list
                        int output_ele_index = int.Parse(match_same_list.Groups[1].Value);
                        string direction = match_same_list.Groups[2].Value;
                        int interval = int.Parse(match_same_list.Groups[3].Value);
                        int input_ele_index = int.Parse(match_same_list.Groups[4].Value);
                        Console.WriteLine("Structure Dependency: same list " + output_ele_index + " " + direction + " " + interval + " as " + input_ele_index);
                        Console.Out.Flush();
                        
                        JObject old_element = input_op_new["param"]["element"][input_ele_index] as JObject;
                        
                        if (old_element["list"].HasValues && ((JObject)old_element["list"]).ContainsKey(direction)) {
                            int old_index = int.Parse(old_element["list"][direction]["index"].ToString());
                            JObject parent = old_element["list"][direction]["parent"] as JObject;
                            JArray path = old_element["list"][direction]["path"] as JArray;
                            int new_index = old_index + interval;

                            JObject new_element = new JObject(old_element);
                            new_element["src"] = "list";
                            new_element["list"]["direction"] = direction;
                            new_element["list"][direction]["parent"] = new JObject(parent);
                            new_element["list"][direction]["index"] = new_index;
                            new_element["list"][direction]["path"] = new JArray(path);

                            if (((JObject)new_op["param"]).ContainsKey("element")
                                && ((JArray)new_op["param"]["element"]).Count > 0) {
                                // 已有element参数
                                if (((JArray)new_op["param"]["element"]).Count > output_ele_index) {
                                    // 替换
                                    new_op["param"]["element"][output_ele_index] = new_element;
                                } else {
                                    if (output_ele_index == 0) {
                                        // 向前插入
                                        ((JArray)new_op["param"]["element"]).Insert(0, new_element);
                                    } else {
                                        // 添加
                                        ((JArray)new_op["param"]["element"]).Add(new_element);
                                    }
                                }
                            } else {
                                new_op["param"]["element"] = new JArray() { new_element };
                            }
                        } else {
                            new_op["param"]["element"] = new JArray() { old_element };
                        }
                        
                        //Console.WriteLine(new_op);

                    } else if (match_same.Success) {
                        // 2. same element
                        int output_ele_index = int.Parse(match_same.Groups[1].Value);
                        int input_ele_index = int.Parse(match_same.Groups[2].Value);
                        Console.WriteLine("Structure Dependency: same element " + output_ele_index + " as " + input_ele_index);
                        Console.Out.Flush();

                        JObject new_element = input_op_new["param"]["element"][input_ele_index] as JObject;

                        if (((JObject)new_op["param"]).ContainsKey("element")
                            && ((JArray)new_op["param"]["element"]).Count > 0) {
                            // 已有element参数
                            if (((JArray)new_op["param"]["element"]).Count > output_ele_index) {
                                // 替换
                                new_op["param"]["element"][output_ele_index] = new_element;
                            } else {
                                if (output_ele_index == 0) {
                                    // 向前插入
                                    ((JArray)new_op["param"]["element"]).Insert(0, new_element);
                                } else {
                                    // 添加
                                    ((JArray)new_op["param"]["element"]).Add(new_element);
                                }
                            }
                        } else {
                            new_op["param"]["element"] = new JArray() { new_element };
                        }

                        //Console.WriteLine(new_op);

                    } else if (additional == "same window") {
                        // 3. same window
                        Console.WriteLine("Structure Dependency: same window");
                        new_op["top_window"] = input_op_new["top_window"];
                        Console.WriteLine(new_op["top_window"]);
                        Console.Out.Flush();
                    } else {
                        Console.Error.WriteLine("Structure依赖: additional描述错误");
                        Console.Out.Flush();
                    }
                }
            }


            return new_op;
        }


        string get_param_string_infer(JObject param, bool text_only=false, bool element_only=false) {
            string ret = "";
            if (!element_only && param.ContainsKey("text")) {
                ret += $"Text: \"{param["text"]}\".";
            }
            if (text_only) return ret;

            if (param.ContainsKey("element")) {
                JArray elements = param["element"] as JArray;
                if (ret != "") ret += " ";
                //if (elements.Count > 0) ret += "";
                int cnt = 0;
                foreach (JObject element in elements) {
                    if (param.ContainsKey("text")) {
                        element["text"] = param["text"];
                    }
                    ret += $"Element{cnt++}: {DependencyExtractor.Element2Text(element)} ";
                }
                
            }
            if (element_only) return ret;

            // todo: add other param types

            return ret;

        }



        JObject RunSTAOperation(JObject new_op, bool update_element, int op_index) {
            //return true;
            // 创建一个TaskCompletionSource用于获取异步方法的结果
            var tcs = new TaskCompletionSource<JObject>();

            // 创建并配置一个新的STAThread
            Thread thread = new Thread(() =>
            {
                run_operation(new_op, update_element, op_index).ContinueWith(t =>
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
            try {
                JObject result = tcs.Task.Result;
                if (Utils.automating) {
                    return result;
                } else {
                    return null;
                }
                
            } catch {
                return null;
            }
            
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
        public async Task<JObject> run_operation(JObject op, bool update_element, int op_index) {
            if (op == null) return null;
            string type = op.Value<string>("type");
            if (type == "None") return op;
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
            bool none = false;

            Console.WriteLine("::: run operation " + type);
            Console.Out.Flush();

            //Console.WriteLine(op);
            mainForm.set_replay_text("Auto: " + op["type"]);
            Thread.Sleep(300);
            /*
            if (pause) {
                while (!resume) {
                    Thread.Sleep(100);
                    Console.WriteLine("!resume");
                    Console.Out.Flush();
                    if (next) {
                        break;
                    }
                }
                if (next) {
                    next = false;
                    resume = false;
                    return op;
                }
                resume = false;
                pause = false;
            }
            */

            //Console.WriteLine("continue " + op["type"]);
            //Thread.Sleep(10);

            if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                JObject element = param["element"].First() as JObject;
                if (element["name"].ToString() == "运行中的应用程序" ||
                    element["id"].ToString().Contains("MSTaskListWClass")) {
                    return op;
                }
            }

            // 切换窗口，但copy paste不用
            //if (!(src == "win" && (type == "Copy" || type == "Paste" || type == "Cut"))) {
            if (type == "WindowFocusChange") {
                // 切换窗口，先判断是否为桌面
                bool is_desktop = false;
                if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                    JArray elements = param["element"] as JArray;
                    foreach (JObject element in elements) {
                        if (element["src"].ToString() == "win"
                            && element.ContainsKey("origin_info")
                            && ((JObject)element["origin_info"]).ContainsKey("autoids")
                            && ((JArray)element["origin_info"]["autoids"]).Count > 1) {
                            JArray autoids = element["origin_info"]["autoids"] as JArray;
                            if (autoids[autoids.Count - 1]["classname"].ToString() == "#32769"
                                && autoids[autoids.Count - 2]["classname"].ToString() == "SysListView32") {
                                is_desktop = true;
                                break;
                            }
                        }
                    }
                }
                if (is_desktop) {
                    UIController.windowFocusChange(true, null);
                } else {
                    //if (op_index == 0) {
                        JObject new_top_window = UIController.windowFocusChange(false, top_window);
                        if (new_top_window != null) {
                            // 更新top_window
                            op["top_window"] = new_top_window;
                        }
                    //}
                }
                Thread.Sleep(100);
            }
            

            List<string> chrome_ops = new List<string>() {
                Operation.Click.ToString(),
                //Operation.DoubleClick.ToString(),
                Operation.TextInput.ToString(),
                Operation.Paste.ToString(),
                Operation.Copy.ToString(),
                Operation.SelectText.ToString(),

                Operation.NewTab.ToString(),
                Operation.UpdateTab.ToString(),
                //Operation.SwitchTab.ToString(),
                Operation.CloseTab.ToString(),
            };

            if (src == "chrome" && chrome_ops.Contains(type)) {
                if (not_chrome_yet || same_window) {// 每个循环的第一个chrome，或和前面有same window依赖，则需要切换tab
                    succeeded = await do_chrome_operation(type, param, top_window);
                } else {
                    succeeded = await do_chrome_operation(type, param);
                }

                if (not_chrome_yet) {
                    not_chrome_yet = false;
                }
                
                if (succeeded == false) {
                    if (type == Operation.Paste.ToString()) {
                        succeeded = paste();
                    }
                } else { // element和top_window信息回传
                    if (element_info_chrome_sent_back != null) {
                        JObject new_element_chrome = UIExtractor.element_info_without_uitree(element_info_chrome_sent_back).json_object();

                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            //op["param"]["element"][0] = new_element_chrome;

                        }
                        // todo: select text
                        if (type == Operation.SelectText.ToString()) {
                            if (new_element_chrome["text"].ToString() == "") {
                                new_element_chrome["text"] += new_element_chrome["description"].ToString();
                            }
                            op["param"]["text"] = new_element_chrome["text"];
                            selected_text_chrome = new_element_chrome["text"].ToString();
                        }

                    }
                    if (new_top_window_chrome_sent_back != null) {
                        op["top_window"] = new_top_window_chrome_sent_back;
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
                        if (param.ContainsKey("text")) {
                            JObject element = null;
                            if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0)
                                element = param["element"].First() as JObject;
                            string process_name = top_window.Value<string>("process_name");
                            string current_text = param.Value<string>("text");
                            succeeded = textInput(current_text, element, process_name, update_element);
                        } else {
                            none = true;
                        }
                        break;
                    case "Click":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = click(element, update_element);
                        } else {
                            none = true;
                        }
                        break;
                    case "DoubleClick":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = double_click(element, update_element);
                        } else {
                            none = true;
                        }
                        break;
                    case "WindowOpen":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = double_click(element, update_element);
                        } else {
                            none = true;
                        }
                        if (succeeded) window_opened = false; /// 如果windowopen成功则等待窗口打开
                        break;
                    case "WindowClose": 
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = windowClose(element);
                        } else {
                            none = true;
                        }
                        break;
                    case "RightClick":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = right_click(element, update_element);
                        } else {
                            none = true;
                        }
                        break;
                    case "MultiSelect":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 1) {
                            JObject element_from = param["element"].First() as JObject;
                            JObject element_to = param["element"].First.Next as JObject;
                            succeeded = drag(element_from, element_to, update_element);
                        } else {
                            none = true;
                        }
                        break;
                    case "Move":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 1) {
                            JObject element_from = param["element"].First() as JObject;
                            JObject element_to = param["element"].First.Next as JObject;
                            succeeded = move(element_from, element_to, update_element);
                        } else {
                            none = true;
                        }
                        break;
                    case "Drag":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 1) {
                            // 两个element
                            JObject element_from = param["element"].First() as JObject;
                            JObject element_to = param["element"].First.Next as JObject;
                            succeeded = drag(element_from, element_to, update_element);
                        } else if (param.ContainsKey("element") && ((JArray)param["element"]).Count == 1) {
                            // 一个element
                            JObject element = param["element"].First() as JObject;
                            string classname = "";
                            if (element.ContainsKey("origin_info")
                                && ((JObject)element["origin_info"]).ContainsKey("autoids")
                                && ((JArray)element["origin_info"]["autoids"]).Count > 0) {
                                classname = element["origin_info"]["autoids"][0]["classname"].ToString();
                            }
                            if (classname != "EXCEL6"
                                && param.ContainsKey("from_x") && param.ContainsKey("from_y") 
                                && param.ContainsKey("to_x") && param.ContainsKey("to_y")) {
                                // 根据坐标拖拽
                                succeeded = do_drag((int)param["from_x"], (int)param["from_y"],
                                                 (int)param["to_x"], (int)param["to_y"]);
                            } else {
                                // 退化为点击
                                succeeded = click(element, update_element);
                            }
                            
                        } else {
                            none = true;
                        }
                        break;
                    case "Enter":
                        succeeded = enter(top_window.Value<string>("process_name"));
                        break;
                    case "FunctionKey":
                        if (param.ContainsKey("keydata")) {
                            succeeded = functionKey(param["keydata"].ToString());
                        } else {
                            none = true;
                        }
                        break;
                    case "WindowFocusChange": // 参数已经在top_window里了
                        succeeded = true;
                        break;
                    case "SelectText":
                        if (param.ContainsKey("element") && ((JArray)param["element"]).Count > 0) {
                            JObject element = param["element"].First() as JObject;
                            succeeded = select_text(element, update_element);
                            param["text"] = element["text"];
                        } else {
                            none = true;
                        }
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

            if (succeeded) {
                return op;
            } else if (none) {
                return new JObject() {
                    { "type", "None"},
                    { "src", ""},
                    { "top_window", op["top_window"]},
                    { "param", new JObject() },
                };
            } else {
                //return null;
                // 不失败，只跳过
                return new JObject() {
                    { "type", "None"},
                    { "src", ""},
                    { "top_window", op["top_window"]},
                    { "param", new JObject() },
                };
            }
        }









        public bool copy() {
            Thread.Sleep(500);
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

        
        public object find_element(JObject element_obj, bool update_element) {
            if (element_obj == null) return null;
            object element = null;
            string src = element_obj.Value<string>("src");
            if (src == "win") {
                if (element_obj["type"].ToString() == "TextRange") {
                    element = UIController.findTextRangeByAutoIds(element_obj["origin_info"]["autoids"] as JArray);
                } else {
                    element = UIController.findElementByAutoIds(element_obj["origin_info"]["autoids"] as JArray);
                }
            } else if (src == "list") {
                string direction = element_obj["list"]["direction"].ToString();

                JObject parent = element_obj["list"][direction]["parent"] as JObject;
                int new_index = int.Parse(element_obj["list"][direction]["index"].ToString());
                JArray path = element_obj["list"][direction]["path"] as JArray;

                if (element_obj["type"].ToString() == "TextRange") {
                    element = UIController.findTextRangeByParent(parent, new_index, path);
                } else {
                    element = findElementByParent(parent, new_index, path);
                }
            } else if (src == "image") {

            }

            
            if (element == null) {
                Console.WriteLine("element not found: " + element_obj.ToString(formatting: Formatting.None));
                Console.Out.Flush();
            } else if (update_element) {
                // todo: 更新element信息
                JObject element_raw = new JObject();
                bool success = false;
                if (element is IUIAutomationElement) {
                    success = UIController.getElementInfo(element as IUIAutomationElement, element_raw, UIController.get_process());
                } else if (element is IUIAutomationTextRange) {
                    success =  UIController.getTextRangeInfo(element as IUIAutomationTextRange, element_raw, UIController.get_process());
                }

                if (success) {
                    // 更新全部element信息
                    JObject ui_raw = null;
                    var element_arr = UIController.cache_uitree();
                    JObject uitree_item = UIController.record_uitree_run(element_arr);
                    if (uitree_item != null) {
                        ui_raw = uitree_item["uitree"] as JObject;
                    }
                    ElementTree element_tree = UIExtractor.ui2tree(ui_raw, UIController.get_process(), text_only: false);
                    JObject element_full = UIExtractor.element_info(element_raw, element_tree);

                    foreach (var property in element_obj.Properties()) {
                        var matchingProperty = element_full.Property(property.Name);
                        if (matchingProperty != null) {
                            property.Value = matchingProperty.Value;
                        }
                    }


                } else {
                    // 获取element信息失败，只更新text
                    element_obj["text"] = UIController.getText(element);
                }

            }
            return element;

        }


        // click
        public bool click(JObject element, bool update_element) {
            //Console.WriteLine("click" + element);
            if (element == null) return false;
            bool succeeded = false;

            object target = find_element(element, update_element);
            if (target != null) {
                if (target is IUIAutomationElement) {
                    do_click((IUIAutomationElement)target);
                    succeeded = true;
                } else if (target is IUIAutomationTextRange) {
                    do_click((IUIAutomationTextRange)target);
                    succeeded = true;
                } else {

                }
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

            if (element.CurrentClassName == "EXCEL6") {
                //do_double_click(target as IUIAutomationElement);
                SendKeys.SendWait("^s");
                //Thread.Sleep(100);
                //do_textinput(target as IUIAutomationElement, current_text, "EXCEL");
                return;
            }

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
                do_click(dx, dy);
            }
            return;
        }

        public void do_click(IUIAutomationTextRange range) {
            List<int> center = UIController.get_range_center(range);
            do_click(center[0], center[1]);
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
        public bool right_click(JObject element, bool update_element) {
            if (element == null) return false;
            bool succeeded = false;

            object target = find_element(element, update_element);
            if (target != null) {
                if (target is IUIAutomationElement) {
                    do_rightclick((IUIAutomationElement)target);
                    succeeded = true;
                } else if (target is IUIAutomationTextRange) {
                    (target as IUIAutomationTextRange).Select();
                    do_rightclick((IUIAutomationTextRange)target);
                    succeeded = true;
                } else {

                }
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
            if (UIController.getControlTypeStringbyId(element.CurrentControlType) == "Edit") { // 四分之一处
                dx = (element.CurrentBoundingRectangle.left + dx) / 2;
            }
            do_rightclick(dx, dy);
            return;
        }

        public void do_rightclick(IUIAutomationTextRange range) {
            List<int> center = UIController.get_range_center(range);
            do_rightclick(center[0], center[1]);
            return;
        }

        public void do_rightclick(int dx, int dy) {
            SetCursorPos(dx, dy);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTDOWN, dx, dy, 0, 0);
            mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_RIGHTUP, dx, dy, 0, 0);
            return;
        }


        // double click
        public bool double_click(JObject element, bool update_element) {
            if (element == null) return false;
            bool succeeded = false;

            object target = find_element(element, update_element);
            if (target != null) {
                if (target is IUIAutomationElement) {
                    //if (element["type"].ToString() == "DataItem") {
                    //    do_click((IUIAutomationElement)target);
                    //} else {
                        do_double_click((IUIAutomationElement)target);
                    //}
                    succeeded = true;
                } else if (target is IUIAutomationTextRange) {
                    do_double_click((IUIAutomationTextRange)target);
                    succeeded = true;
                } else {

                }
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
            do_double_click(dx, dy);
            return;
        }

        public void do_double_click(IUIAutomationTextRange range) {
            List<int> center = UIController.get_range_center(range);
            do_double_click(center[0], center[1]);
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
            do_triple_click(dx, dy);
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


        public bool drag(JObject from_element, JObject to_element, bool update_element) {
            if (from_element == null || to_element == null) return false;
            bool succeeded = false;

            object from_target = find_element(from_element, update_element);
            object to_target = find_element(to_element, update_element);
            if (from_target != null && to_target != null) {
                if (from_target is IUIAutomationElement && to_target is IUIAutomationElement) {
                    do_drag(from_target as IUIAutomationElement, to_target as IUIAutomationElement);
                    succeeded = true;
                } else if (from_target is IUIAutomationTextRange && to_target is IUIAutomationTextRange) {
                    ((IUIAutomationTextRange)from_target).Select();
                    Thread.Sleep(50);
                    //do_drag(from_target as IUIAutomationTextRange, to_target as IUIAutomationTextRange);
                    succeeded = true;
                } else {

                }
            }


            return succeeded;
        }

        public void do_drag(IUIAutomationElement from_element, IUIAutomationElement to_element) {
            if (from_element.CurrentClassName == "EXCEL6" || to_element.CurrentClassName == "EXCEL6") {
                //do_double_click(target as IUIAutomationElement);
                SendKeys.SendWait("^s");
                //Thread.Sleep(100);
                //do_textinput(target as IUIAutomationElement, current_text, "EXCEL");
                return;
            }

            int from_x = (int)(from_element.CurrentBoundingRectangle.left + from_element.CurrentBoundingRectangle.right) / 2;
            int from_y = (int)(from_element.CurrentBoundingRectangle.top + from_element.CurrentBoundingRectangle.bottom) / 2;
            int to_x = (int)(to_element.CurrentBoundingRectangle.left + to_element.CurrentBoundingRectangle.right) / 2;
            int to_y = (int)(to_element.CurrentBoundingRectangle.top + to_element.CurrentBoundingRectangle.bottom) / 2;
            do_drag(from_x, from_y, to_x, to_y);
            return;
        }

        public void do_drag(IUIAutomationTextRange from_range, IUIAutomationTextRange to_range) {
            List<int> from_center = UIController.get_range_center(from_range);
            List<int> to_center = UIController.get_range_center(to_range);
            int from_x = from_center[0];
            int from_y = from_center[1];
            int to_x = to_center[0];
            int to_y = to_center[1];
            do_drag(from_x, from_y, to_x, to_y);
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

        public bool move(JObject from_element, JObject to_element, bool update_element) {
            if (from_element == null || to_element == null) return false;
            bool succeeded = false;

            object from_target = find_element(from_element, update_element);
            object to_target = find_element(to_element, update_element);
            if (from_target != null && to_target != null) {
                if (from_target is IUIAutomationElement && to_target is IUIAutomationElement) {
                    do_move(from_target as IUIAutomationElement, to_target as IUIAutomationElement);
                    succeeded = true;
                } else {

                }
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
                    Console.Out.Flush();
                    handle = FindWindow(null, window.CurrentName);
                } else if (window.CurrentClassName != "") {
                    Console.WriteLine(window.CurrentClassName);
                    Console.Out.Flush();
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

        public bool textInput(string current_text, JObject element, string process_name, bool update_element) {
            //if (element == null) return false;
            if (current_text == null) return false;
            if (current_text == "") return true;

            bool succeeded = false;

            object target = find_element(element, update_element);

            string origin_text = "";
            if (element != null && element.ContainsKey("text")) {
                origin_text = element["text"].ToString();
            }

            if (target != null && process_name != "explorer"
                && (element.Value<string>("type") != "TextRange" || origin_text != "")
                ) {
                if (target is IUIAutomationElement) {

                    switch (process_name) {
                        case "EXCEL":
                            if ((target as IUIAutomationElement).CurrentClassName == "EXCEL6") {
                                //do_double_click(target as IUIAutomationElement);
                                SendKeys.SendWait("{ESCAPE}");
                                //Thread.Sleep(100);
                                //do_textinput(target as IUIAutomationElement, current_text, "EXCEL");
                                target = UIController.getFocusedElement();
                            } {
                                //点击单元格左上角，进入excel覆盖输入模式
                                int dx = (int)(target as IUIAutomationElement).CurrentBoundingRectangle.right - 1;
                                int dy = (int)(target as IUIAutomationElement).CurrentBoundingRectangle.bottom - 1;
                                SetCursorPos(dx, dy);
                                SetCursorPos(dx, dy);
                                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                                mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
                                //mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTDOWN, dx, dy, 0, 0);
                                //mouse_event(MOUSEEVENTTF_ABSOLUTE | MOUSEEVENTTF_LEFTUP, dx, dy, 0, 0);
                                SendKeys.SendWait(current_text);
                                Thread.Sleep(100);
                            }
                            break;
                        case "explorer":
                            do_click(target as IUIAutomationElement);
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
                            do_textinput(target as IUIAutomationElement, current_text, process_name);
                            break;
                    }

                    succeeded = true;
                } else if (target is IUIAutomationTextRange) {
                    // 找到文本相同的TextRange，【且原文本不为空】，替换文本
                    Console.WriteLine("找到文本相同的TextRange，【且原文本不为空】，替换文本");
                    Console.Out.Flush();
                    IUIAutomationTextRange range = (IUIAutomationTextRange)target;
                    do_click(range);
                    Thread.Sleep(300);
                    Console.WriteLine(range.GetText(-1).Trim('\r'));
                    Console.Out.Flush();
                    if (range.GetText(-1).Trim('\r') != "") {
                        range.Select();
                        Thread.Sleep(100);
                        SendKeys.SendWait("{BACKSPACE}");
                        Thread.Sleep(300);
                    }
                    do_textinput_as_paste(current_text);

                    Thread.Sleep(100);
                    SendKeys.SendWait("{ENTER}");
                    succeeded = true;
                } else {

                }
                element["text"] = UIController.getText(target);
            } else {
                object new_element = null;
                // 未找到元素
                if (element.Value<string>("type") == "TextRange") {
                    // 未找到文本相同的TextRange，追加文本
                    Console.WriteLine("未找到文本相同的TextRange，追加文本");
                    Console.Out.Flush();
                    IUIAutomationElement current_element = UIController.getFocusedElement();
                    var textPattern = current_element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
                    if (textPattern != null) {
                        var textpattern = (IUIAutomationTextPattern)textPattern;
                        textpattern.DocumentRange.Select();
                        SendKeys.SendWait("{RIGHT}");
                        enter(process_name);
                        do_textinput_as_paste(current_text);

                        var ranges = textpattern.GetVisibleRanges();
                        new_element = ranges.GetElement(ranges.Length - 1);

                    } else {
                        do_click(current_element);
                        do_textinput_as_paste(current_text);
                        new_element = current_element;
                    }
                    // 新的element更新为最下方的textrange
                    

                    succeeded = true;
                } else {
                    IUIAutomationElement current_element = UIController.getFocusedElement();
                    succeeded = do_textinput(current_element, current_text, process_name);
                    new_element = current_element;
                }

                if (update_element && new_element != null) {
                    // todo: 更新element信息
                    Console.WriteLine("更新element信息");
                    Console.Out.Flush();
                    JObject element_raw = new JObject();
                    bool success = false;
                    if (new_element is IUIAutomationElement) {
                        success = UIController.getElementInfo(new_element as IUIAutomationElement, element_raw, process_name);
                    } else if (new_element is IUIAutomationTextRange) {
                        success = UIController.getTextRangeInfo(new_element as IUIAutomationTextRange, element_raw, process_name);
                    }

                    if (success) {
                        // 更新全部element信息
                        JObject ui_raw = null;
                        var element_arr = UIController.cache_uitree();
                        JObject uitree_item = UIController.record_uitree_run(element_arr);
                        if (uitree_item != null) {
                            ui_raw = uitree_item["uitree"] as JObject;
                        }
                        ElementTree element_tree = UIExtractor.ui2tree(ui_raw, UIController.get_process(), text_only: false);
                        JObject element_full = UIExtractor.element_info(element_raw, element_tree);


                        foreach (var property in element.Properties()) {
                            var matchingProperty = element_full.Property(property.Name);
                            if (matchingProperty != null) {
                                property.Value = matchingProperty.Value;
                            }
                        }


                    } else {
                        // 获取element信息失败，只更新text
                        element["text"] = UIController.getText(new_element);
                    }

                }
            }


            return succeeded;
        }

        public bool do_textinput(IUIAutomationElement element, string text, string process_name) {
            if (element == null) return false;
            Console.WriteLine("doing textinput!!!!!!!!!!!!!");

            var textPattern = element.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId);
            var valuePattern = element.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId);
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
                            Thread.Sleep(300);
                        } else {
                            do_click(element);
                            Thread.Sleep(300);
                        }

                        Array bbox = textpattern.DocumentRange.GetBoundingRectangles();
                        if (bbox.Length > 4) {
                            int left = (int)(double)bbox.GetValue(0);
                            int right = (int)((double)bbox.GetValue(0) + (double)bbox.GetValue(2));
                            int top = (int)(double)bbox.GetValue(1);
                            int bottom = (int)((double)bbox.GetValue(1) + (double)bbox.GetValue(3));
                            do_triple_click((left + right) / 2, (top + bottom) / 2);
                        } else {
                            do_triple_click(element);
                        }

                        Thread.Sleep(300);
                    } else {
                        //x.SetFocus();
                        do_click(element);
                        textpattern.DocumentRange.Select();
                    }
                    SendKeys.SendWait("{BACKSPACE}");
                    Thread.Sleep(500);

                    Console.WriteLine("!!!!!!!!!!!!! clear original");
                }

                do_textinput_as_paste(text);
            } else if (valuePattern != null) {
                // case: 文件夹名称
                Console.WriteLine("value pattern!!!!!!!!!!!!!!!!!");
                var valuepattern = (IUIAutomationValuePattern)valuePattern;
                string origin_text = valuepattern.CurrentValue;
                if (text.StartsWith(origin_text)) {
                    text = text.Substring(origin_text.Length);
                }
                Thread.Sleep(100);
                valuepattern.SetValue(text);
            } else {
                Console.WriteLine("text pattern not found");
                Console.Out.Flush();
                do_textinput_as_paste(text);
            }
            
            return true;
        }

        public void do_textinput_as_paste(string text) {
            // todo: 剪切板中其它数据格式；剪切板总是失效
            string backup = Clipboard.GetText();
            if (text != "") {
                Clipboard.SetText(text);
                Thread.Sleep(500);
                SendKeys.SendWait("^v");
                Thread.Sleep(500);
            }
            if (backup != null && backup != "") {
                Clipboard.SetText(backup);
            }
        }

        public bool select_text(JObject element, bool update_element) {
            if (element == null) return false;
            bool succeeded = false;

            object target = find_element(element, update_element);
            if (target != null) {
                if (target is IUIAutomationTextRange) {
                    ((IUIAutomationTextRange)target).Select();
                    succeeded = true;
                } else {
                    return false;
                }
            }

            return succeeded;
        }


        public bool enter(string process_name) {
            if (process_name == "WINWORD") {
                //SendKeys.SendWait("{RIGHT}");
            }
            Thread.Sleep(100);
            SendKeys.SendWait("{ENTER}");
            Thread.Sleep(100);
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
        public bool middle_click(JObject element, int delta, bool update_element) {
            if (element == null) return false;
            bool succeeded = false;

            object target = find_element(element, update_element);
            if (target != null) {
                if (target is IUIAutomationElement) {
                    do_middle_click((IUIAutomationElement)target, delta);
                    succeeded = true;
                } else {

                }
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


        

        public IUIAutomationElement findElementByParent(JObject parent, int index, JArray path) {
            // 找到parent
            if (parent == null) return null;
            if (parent["src"].ToString() == "chrome") {
                Console.Error.WriteLine("find Element by parent: 暂不支持web元素");
                Console.Out.Flush();
                return null;
            }
            IUIAutomationElement parent_element = UIController.findElementByAutoIds(parent["origin_info"]["autoids"] as JArray);
            if (parent_element == null) return null;

            // 找到DIN
            IUIAutomationTreeWalker walker = UIController.cui.ControlViewWalker;
            IUIAutomationElement child_element = walker.GetFirstChildElement(parent_element);
            while (child_element != null && index > 0) {
                if (child_element == null) return null;
                child_element = walker.GetNextSiblingElement(child_element);
                index--;
            }

            // 根据path找到正确叶子结点
            if (child_element != null) {
                foreach (JObject path_node in path) {
                    int path_node_index = (Int32)path_node["index"];
                    string control_type = path_node["type"].ToString();

                    child_element = walker.GetFirstChildElement(child_element);
                    while (child_element != null && path_node_index > 0) {
                        child_element = walker.GetNextSiblingElement(child_element);
                        path_node_index--;
                    }
                    if (UIController.getControlTypeStringbyId(child_element.CurrentControlType) != control_type) {
                        Console.WriteLine("find Element by parent: path数据control type不匹配");
                        Console.Out.Flush();
                        return null;
                    }
                }
                return child_element;
            }

            return null;
        }






        public string todo_type = null;
        public TODO_STATUS todo_status = TODO_STATUS.TODO;
        public JObject element_info_chrome_sent_back = null;
        public JObject new_top_window_chrome_sent_back = null;
        public enum TODO_STATUS { TODO = 0, SUCCESS = 1, FAIL = 2 }

        public async Task<bool> do_chrome_operation(string type, JObject param, JObject top_window=null) {
            Console.WriteLine("do_chrome_operation");
            Console.Out.Flush();
            if (type == "Copy" && selected_text_chrome != "") {
                Clipboard.Clear();
                Thread.Sleep(250);
                Clipboard.SetText(selected_text_chrome);
                Thread.Sleep(250);
                return true;
            }
            if (type == "SelectText" && param.ContainsKey("text")) {
                selected_text_chrome = param["text"].ToString();
            } else {
                selected_text_chrome = "";
            }

            if (type == "CloseTab") {
                return true;
            }

            Thread.Sleep(500);
            todo_type = type;
            todo_status = TODO_STATUS.TODO;

            JObject send_op = new JObject {
                { "type", "automate" },
                { "op", type },
                { "param", param },
                { "top_window", top_window }
            };
            if (Utils.automating) {
                Utils.extension.send(send_op.ToString(formatting: Formatting.None));

                Console.WriteLine("waiting for chrome automation");
                Console.Out.Flush();
                Utils.waiting_cnt += 1;
                // 信号量阻塞
                await Utils.semaphore.WaitAsync();
                Console.WriteLine("continue, todo_status = " + todo_status.ToString());
                Console.Out.Flush();

                if (todo_status == TODO_STATUS.SUCCESS) {
                    return true;
                } else if (todo_status == TODO_STATUS.FAIL) {
                    return false;
                }
            }
            
            

            return false;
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
