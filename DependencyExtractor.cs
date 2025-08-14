using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using System.Net.Http;
using System.Net;
using System.Text.RegularExpressions;
using Emgu.CV;
using System.Diagnostics;
using Emgu.CV.Face;
using System.Drawing.Printing;
using System.ComponentModel;
using Sunny.UI.Win32;

namespace WinEvents {
    public class DependencyExtractor {

        // Dependency:
        // {
        //     "output": <index of output node>, 
        //     "type": "Text"/"Element"/"Structure",  
        //     "class": "relate", 
        //     "additional": <additional description of the dependency>, 
        //     "inputs": [<index of input_1>, <index of input_2>, ...]
        // }

        JArray data_arr = null;
        public DependencyExtractor(string _data_file_path, string _gragh_file_path, string _log_file_path) {
            // 加载operations
            data_arr = (JArray)Utils.read_json(_data_file_path);

            // operation数据转化成plain text
            string indexed_inputs = IndexedInputs(data_arr);
            Console.WriteLine(indexed_inputs);
            Console.Out.Flush();


            JArray dependencies_structure = extract_structure_dependencies(data_arr);

            string res = "";
            string res2 = "";

            // prompt1组装和预处理
            //新的prompt1
            //string promptFilePath1 = Path.Combine(Utils.res_dir, "prompt1.json");
            //// todo 如果打开反思开关，就用进化性的prompt
            //if (Utils.do_prompt_reflection){
            //    promptFilePath1 = Path.Combine(Utils.res_dir, "prompt1_evolved.json");
            //}
            //JArray prompt_messages = (JArray)Utils.read_json(promptFilePath1);
            //JObject input_obj = new JObject();
            //input_obj.Add("role", "user");
            //input_obj.Add("content", indexed_inputs);
            //prompt_messages.Add(input_obj);

            JArray prompt_messages = Prompt.dependency_extractor_message;
            prompt_messages[3]["content"] = indexed_inputs;

            // prompt2组装和预处理
            string promptFilePath2 = Path.Combine(Utils.res_dir, "prompt2.txt");
            string prompt2 = File.ReadAllText(promptFilePath2);
            prompt2 += $"\n\nInput:\n{indexed_inputs}\nOutput:\n";
            JArray prompt_messages_2 = new JArray() {
                new JObject() {
                    { "role", "user" },
                    { "content", prompt2 },
                }
            };
            //Console.WriteLine(prompt2);


            // prompt1调用
            Task task = Task.Factory.StartNew(() => {
                res = Utils.GPT.call_gpt_azure(prompt_messages, 0, 0.1, model: Utils.llm_model);
                //Console.WriteLine(res);
                Form1_Main.actionInfoCollection = new ActionInfoCollection(res);
                //Form1_Main.actionInfoCollection.printAll();
            });

            // prompt2调用
            //Task task2 = Task.Factory.StartNew(() => {
            //    //res2 = Utils.GPT.call_gpt_azure(prompt_messages_2, 0.2, 0.1);
            //});

            Task task2 = Task.Factory.StartNew(() => {
                //JArray prompt_messages_without_db = Prompt.dependency_extractor_message_without_db;
                //prompt_messages_without_db[3]["content"] = indexed_inputs;
                //string res_without_db = Utils.GPT.call_gpt_azure(prompt_messages_without_db, 0, 0.1, model: Utils.llm_model);
                ////Console.WriteLine(res_without_db);
                //ActionInfoCollection collection_without_db = new ActionInfoCollection(res_without_db);

                //JArray dependencies_without_db = res2dependencies(res_without_db, collection_without_db);
                //dependencies_without_db = dependencies_filter(dependencies_without_db, data_arr);
                //dependencies_without_db = merge_structure_dependencies(dependencies_without_db, dependencies_structure);
                //Console.WriteLine(">>>>>>>>> Semantic Dependency without DB >>>>>>>>>");
                //foreach (JToken dependency in dependencies_without_db) {
                //    if (dependency["type"].ToString() == "Element" || dependency["type"].ToString() == "Text") {
                //        Console.WriteLine(Dependency2str(dependency as JObject));
                //    }
                //}
                //Console.WriteLine();
            });

            Task task3 = Task.Factory.StartNew(() => {
                //JArray prompt_messages_without_anything = Prompt.dependency_extractor_message_without_anything;
                //prompt_messages_without_anything[3]["content"] = indexed_inputs;
                //string res_without_anything = Utils.GPT.call_gpt_azure(prompt_messages_without_anything, 0, 0.1, Utils.llm_model);
                ////Console.WriteLine(res_without_anything);
                //ActionInfoCollection collection_without_anything = new ActionInfoCollection(res_without_anything);

                //JArray dependencies_without_anything = res2dependencies(res_without_anything, collection_without_anything);
                //dependencies_without_anything = dependencies_filter(dependencies_without_anything, data_arr);
                //dependencies_without_anything = merge_structure_dependencies(dependencies_without_anything, dependencies_structure);
                //Console.WriteLine(">>>>>>>>> Semantic Dependency without Anything >>>>>>>>>");
                //foreach (JToken dependency in dependencies_without_anything) {
                //    if (dependency["type"].ToString() == "Element" || dependency["type"].ToString() == "Text") {
                //        Console.WriteLine(Dependency2str(dependency as JObject));
                //    }
                //}
                //Console.WriteLine();
            });


            Task.WaitAll(task, task2, task3);
            //Utils.append_file(_log_file_path, $"prompt1: {prompt_messages}");
            //Utils.append_file(_log_file_path, $"prompt1 res: {res}");
            //Utils.append_file(_log_file_path, $"prompt2: {prompt_messages_2}");
            //Utils.append_file(_log_file_path, $"prompt2 res: {res2}");

            //// 为 data_arr 添加 standard
            //List<int> resultTypes = new List<int>();
            //int operationIndex = 0;
            //foreach (Match _match in Regex.Matches(res, @"Type:\s?(standardized|non-standardized)\.?"))
            //{

            //    string standard = _match.Groups[1].Value.ToLower();
            //    if (standard == "standardized" || Utils.operation_no_param.Contains(data_arr[operationIndex]["type"].ToString()))
            //    {
            //        data_arr[operationIndex]["standard"] = "true";
            //    }
            //    else
            //    {
            //        data_arr[operationIndex]["standard"] = "false";
            //    }
            //    operationIndex++;
            //}

            // 提取global parameter of task
            Regex regex = new Regex(@"TASK_PARAM\s*=\s*(\d*)");
            Match match = regex.Match(res);
            List<int> taskParams = new List<int>();
            if (match.Success) {
                string numbers = match.Groups[1].Value;
                Console.WriteLine("slot: " + numbers);
                foreach (var num in numbers.Split(',')) {
                    try {
                        taskParams.Add(int.Parse(num.Trim()));
                    } catch (Exception e) {
                        Console.WriteLine(e.Message + $" 提取global task param 解析错误：{num}");
                    }
                    
                }
            }
            foreach (var param in taskParams) {
                data_arr[param - 1]["param_type"] = "slot";
            }
            //Console.WriteLine($"【这是组装后的】: {data_arr}");

            JArray dependencies = res2dependencies(res, Form1_Main.actionInfoCollection);
            //Console.WriteLine($"【gpt result1】:{dependencies}");

            dependencies = dependencies_filter(dependencies, data_arr);
            //Console.WriteLine($"【gpt result1 after filtering】:{dependencies}");

            dependencies = merge_structure_dependencies(dependencies, dependencies_structure);

            Console.WriteLine(">>>>>>>>> Semantic Dependency from TaskMind >>>>>>>>>");
            string dep_str = "";
            foreach (JToken dependency in dependencies) {
                if (dependency["type"].ToString() == "Element" || dependency["type"].ToString() == "Text") {
                    Console.WriteLine(Dependency2str(dependency as JObject));
                    dep_str += Dependency2str(dependency as JObject) + "\n";
                }
            }
            Console.WriteLine();

            JArray dependencies_normal = dependencies.DeepClone() as JArray;

            //JArray dependencies2 = res2dependencies(res2);
            //Console.WriteLine($"【gpt result2】:{dependencies2}");
            //Console.Out.Flush();
            //Utils.append_file(_log_file_path, "【gpt result2】" + dependencies2);
            ////将prompt2结果merge进prompt1结果
            //foreach (JObject iter_dependency in dependencies2) {
            //    string iter_output = iter_dependency["output"].ToString();
            //    JArray iter_inputs = (JArray)iter_dependency["inputs"];
            //    if (iter_inputs.Contains(iter_output)) continue;
            //    foreach (JObject dependency in dependencies) {
            //        // 删除prompt1对应的那条（如果有output相同的）
            //        if (dependency["output"].ToString() == iter_output) {
            //            dependencies.Remove(dependency);
            //            break;
            //        }
            //    }
            //    //增加prompt2的1条
            //    bool has_0 = iter_inputs.Any(item => item.Type == JTokenType.Integer && item.Value<int>() == 0);
            //    if (!has_0) {
            //        ((JArray)iter_dependency["inputs"]).Add(0);
            //    }
            //    dependencies.Add(iter_dependency);
            //}

            JArray dependencies_iterable = new JArray(dependencies);

            // 处理成graph json并保存
            JObject task_graph = TaskGraph.build_graph(data_arr, dependencies_normal, dependencies_iterable);


            
            //Console.Out.Flush();
            //Utils.append_file(_log_file_path, "【gpt result1】" + dependencies);
            //

            //Console.WriteLine($"【结构依赖】:{dependencies_structure}");
            //Console.Out.Flush();
            //Utils.append_file(_log_file_path, "【结构依赖】" + dependencies_structure);

            //Console.WriteLine($"【gpt result merge结果】:{dependencies}");
            //Console.Out.Flush();
            //Utils.append_file(_log_file_path, "【gpt result merge结果】" + dependencies);



            Utils.append_file(_log_file_path, $"[{Utils.GenerateCustomTimestamp()}] Generation - Dependency: \n{dep_str}");
            Utils.append_file(_log_file_path, $"[{Utils.GenerateCustomTimestamp()}] Generation - Task Type: {task_graph["type"]}");
            //Utils.append_file(_log_file, $"[{Utils.GenerateCustomTimestamp()}] Generation - Iter: {iter}");

            Utils.write_json(_gragh_file_path, task_graph);

        }


        public static string Dependency2str(JObject dependency) {
            int output = dependency.Value<int>("output");
            string className = dependency.Value<string>("class");
            string additional = dependency.Value<string>("additional");
            string type = dependency.Value<string>("type");
            int[] inputs = dependency["inputs"].ToObject<int[]>();

            string input = String.Join(", ", inputs);
            return $"{output}={className}<{additional}>({input})";
        }


        // 操作步骤处理成文本
        public static string IndexedInputs(JArray inputs) {
            string text = "";
            for (int i = 0; i < inputs.Count; i++) {
                string input_nl = Input2Text((JObject)inputs[i]);
                text += $"{i + 1}. {input_nl}\n";
            }
            return text;
        }

        public static string Input2Text(JObject input) {
            string type = input["type"].ToString();
            JObject paramDict = input["param"] as JObject;
            JObject top_window = input["top_window"] as JObject;
            Dictionary<string, string> typeMap = new Dictionary<string, string> {
                { "Click", "Click." },
                { "RightClick", "Right click." },
                { "DoubleClick", "Double click." },
                { "TextInput", "Input text." },
                { "WindowFocusChange", "Switch window." },
                { "Copy", "Copy." },
                { "Paste", "Paste." },
                { "Cut", "Cut." },
                { "Save", "Save." },
                { "NewTab", "Open a new tab." },
                { "UpdateTab", "Update the web url." },
                { "CloseTab", "Close the tab. " },
                { "WindowOpen", "Open file." },
                { "MultiSelect", "Select multiple elements." },
                { "Drag", "Drag." },
                { "FunctionKey", "Press." },
                { "Enter", "Press Enter key." },
                { "WindowClose", "Close window." },
                { "SwitchTab", "Switch tab." },
                { "SelectText", "Select text." },
                { "Move", "Move file." },
                { "Scroll", "Scroll. " },
                { "None", "None" },
            };

            if (typeMap.ContainsKey(type)) {
                string ret = $"Type: {type},"; // typeMap[type];


                if (Utils.operation_no_param.Contains(type) && type != Operation.WindowFocusChange.ToString()) {
                    return ret;
                }

                if (paramDict.ContainsKey("text")) {
                    string text = paramDict["text"].ToString();
                    ret += $" Text: \"{TextProcess(text)}\",";
                }

                if (paramDict.ContainsKey("element")) {
                    ret += " Element:";
                    JArray elementList = (JArray)paramDict["element"];
                    foreach (JObject element in elementList) {
                        ret += $" {Element2Text(element)}";
                    }
                    ret += ",";
                }

                if (paramDict.ContainsKey("url"))
                    ret += $" Url: \"{paramDict["url"]}\",";

                if (paramDict.ContainsKey("keydata"))
                    ret += $" Key: \"{paramDict["keydata"]}\",";

                if (paramDict.ContainsKey("delta"))
                    ret += $" Delta: {paramDict["delta"]},";

                if (paramDict.ContainsKey("window"))
                    ret += $" Window: {Window2Text(paramDict["window"] as JObject)},";

                if (ret.EndsWith(",")) {
                    ret = ret.Trim(',');
                    ret += ".";
                }

                if (top_window.ContainsKey("process_name")) {
                    if (top_window.ContainsKey("top_tab") && top_window["top_tab"].HasValues && ((JObject)top_window["top_tab"]).ContainsKey("tab_title")) {
                        ret += $" Tab: {top_window["top_tab"]["tab_title"]}.";
                    } else {
                        ret += $" Window: {top_window["title"]}."; //{top_window["process_name"]},
                    }
                }

                return ret;
            } else {
                throw new Exception($"input type {type} not found");
            }
        }


        public static string Element2Text(JObject element) {
            if (element.ContainsKey("type")) {
                string text = "<" + element["type"];
                if (element.ContainsKey("text"))
                    text += " text=\"" + TextProcess(element["text"].ToString());
                if (element.ContainsKey("name"))
                    text += "\" name=\"" + TextProcess(element["name"].ToString());
                if (element.ContainsKey("description"))
                    text += "\" info=" + TextProcess(element["description"].ToString(Formatting.None));
                text += ">";
                return text;
            } else {
                return "";
            }
        }

        public static string Window2Text(JObject window) {
            string title = "";
            if (window.ContainsKey("title")) {
                title += window["title"].ToString();
            }
            if (window.ContainsKey("top_tab")) {
                title += window["top_tab"]["tab_title"].ToString();
            }
            return $"{window["process_name"]}, {title}";
        }

        public static string TextProcess(string text) {
            if (text == null)
                return "";
            text = text.Replace("\r", "\n");
            text = text.Replace("\n", "\\n").Replace("\t", "\\t");
            if (text.Length > 500) {
                text = text.Substring(0, 500);
            }
            return text;
        }



        // 处理GPT结果得到依赖关系，用Jarray表示

        public JArray res2dependencies(string gptResponse, ActionInfoCollection infoCollection=null) {
            JArray results = new JArray();
            if (infoCollection == null) {
                if (gptResponse == "") return results;

                if (gptResponse.Contains("results are:") || gptResponse.Contains("result is:")) {
                    string[] resultsSections = gptResponse.Split(new string[] { "results are", "result is" }, StringSplitOptions.None);
                    string resultsSection = resultsSections[resultsSections.Length - 1];
                    foreach (Match match in Regex.Matches(resultsSection, @"(\d+)=([\w.]+)<([^>]+)>(\((\d+|iteration number)(,\d+)*(,iteration number)*)\)")) {
                        int output = int.Parse(match.Groups[1].Value);
                        string className = match.Groups[2].Value;
                        string additional = match.Groups[3].Value;
                        //string[] inputs_str = match.Groups[4].Value.Split(',');
                        List<int> inputs = new List<int>();
                        for (int j = 5; j < match.Groups.Count; j++) {
                            string input = match.Groups[j].Value;
                            if (input.Contains("iteration number")) {
                                inputs.Add(0);
                            } else {
                                Match match_int = Regex.Match(input, @"\d+");
                                if (match_int.Success) {
                                    inputs.Add(int.Parse(match_int.Value));
                                }
                            }

                        }

                        JObject function = new JObject();
                        function["output"] = output;
                        if (data_arr[output - 1]["type"].ToString() == "TextInput") {
                            function["type"] = "Text";
                        } else {
                            function["type"] = "Element";
                        }
                        function["class"] = className;
                        function["additional"] = additional;
                        function["inputs"] = new JArray(inputs);

                        results.Add(function);
                    }
                }
            } else {
                for (int i = 0; i < infoCollection.GetActionCount(); i++) {
                    string content = infoCollection.GetActionContent(i);
                    
                    foreach (Match match in Regex.Matches(content, @"(\d+)\s?=\s?([\w.]+)<([^>]+)>(\((\d+|iteration number)(,\s?\d+)*(,\s?iteration number)*)\)")) {
                        //Console.WriteLine(match.Groups[0].Value);
                        int output = int.Parse(match.Groups[1].Value);
                        string className = match.Groups[2].Value;
                        string additional = match.Groups[3].Value;
                        string[] inputs_str = match.Groups[4].Value.Split(',');

                        string[] parts = className.Split('.');
                        className = parts[1] + "." + parts[0];

                        List<int> inputs = new List<int>();
                        for (int j = 5; j < match.Groups.Count; j++) {
                            string input = match.Groups[j].Value;
                            if (input.Contains("iteration number")) {
                                inputs.Add(0);
                            } else {
                                Match match_int = Regex.Match(input, @"\d+");
                                if (match_int.Success) {
                                    inputs.Add(int.Parse(match_int.Value));
                                }
                            }

                        }



                        JObject function = new JObject();
                        function["output"] = output;
                        if (data_arr[output - 1]["type"].ToString() == "TextInput") {
                            function["type"] = "Text";
                        } else {
                            function["type"] = "Element";
                        }
                        function["class"] = className;
                        function["additional"] = additional;
                        function["inputs"] = new JArray(inputs);

                        results.Add(function);
                    }
                }
            }

            return results;
        }



        // 过滤不合理的GPT判断的依赖关系结果
        public JArray dependencies_filter(JArray dependencies, JArray data_arr) {
            JArray results = new JArray();

            foreach (JObject dependency in dependencies) {
                bool is_valid = true;
                bool is_self = false;

                int output = dependency.Value<int>("output");
                List<int> inputs = ((JArray)dependency["inputs"]).Select(jv => (int)jv).ToList();

                //// 去掉自依赖
                //if (inputs.Contains(output)) {
                //    is_valid = false;
                //}

                // 去掉Copy Paste等没有参数的操作
                JObject output_op = data_arr[output - 1] as JObject;
                if (Utils.operation_no_param.Contains(output_op["type"].ToString())) {
                    is_valid = false;
                }

                if (output_op.ContainsKey("param_type") && output_op["param_type"].ToString() == "slot") {
                    //is_valid = false;
                }

                foreach (int input in inputs) {
                    if (input == 0) {
                        is_valid = false;
                        break;
                    }
                    if (output < input) {
                        is_valid = false;
                        break;
                    }
                    JObject input_op = data_arr[input - 1] as JObject;
                    if (Utils.operation_no_param.Contains(input_op["type"].ToString())) {
                        //is_valid = false;
                        is_self = true;
                        break;
                    }
                }



                if (is_valid) {

                    if (is_self) {
                        dependency["inputs"] = new JArray() {
                            dependency["output"]
                        };
                    }

                    results.Add(dependency);
                }

            }

            return results;
        }



        // 结构依赖
        public JArray extract_structure_dependencies(JArray data_arr) {
            JArray results = new JArray();

            
            // every output
            for (int i = 0; i < data_arr.Count; i++) {
                // 先检查element参数
                JObject param_output = data_arr[i]["param"] as JObject;
                if (!Utils.operation_no_param.Contains(data_arr[i]["type"].ToString()) 
                    && param_output.ContainsKey("element") && ((JArray)param_output["element"]).Count > 0) {
                    
                    for (int output_ele_index = 0; output_ele_index < ((JArray)param_output["element"]).Count; output_ele_index++) {

                        // every input
                        for (int j = i - 1; j >= 0; j--) {
                            JObject param_input = data_arr[j]["param"] as JObject;
                            if (!Utils.operation_no_param.Contains(data_arr[j]["type"].ToString())
                                && param_input.ContainsKey("element") && ((JArray)param_input["element"]).Count > 0) {

                                bool is_same = false;
                                bool is_same_list = false;
                                string direction = "";
                                int interval = 0;
                                int input_ele_i = -1;

                                for (int input_ele_index = 0; input_ele_index < ((JArray)param_input["element"]).Count; input_ele_index++) {
                                    JObject element_input = ((JArray)param_input["element"])[input_ele_index] as JObject;
                                    JObject element_output = ((JArray)param_output["element"])[output_ele_index] as JObject;

                                    // 1. 判断是否相同元素
                                    if (UIExtractor.compare_element(element_input, element_output) && element_output["src"].ToString() != "chrome") {
                                        is_same = true;
                                        input_ele_i = input_ele_index;
                                        break;
                                    }

                                    // 2. 判断是否在同一列表
                                    if (element_input["list"].HasValues && element_output["list"].HasValues) {

                                        JObject horizontal_1 = element_input["list"]["horizontal"] as JObject;
                                        JObject vertical_1 = element_input["list"]["vertical"] as JObject;
                                        JObject horizontal_2 = element_output["list"]["horizontal"] as JObject;
                                        JObject vertical_2 = element_output["list"]["vertical"] as JObject;


                                        if (!is_same_list && horizontal_1 != null && horizontal_2 != null) {
                                            //Console.WriteLine("checking row...");
                                            if (UIExtractor.compare_element(horizontal_1["parent"] as JObject, horizontal_2["parent"] as JObject)) {
                                                JArray siblings_1 = horizontal_1["siblings"] as JArray;
                                                JArray siblings_2 = horizontal_2["siblings"] as JArray;
                                                foreach (JObject sibling_1 in siblings_1) {
                                                    if (UIExtractor.compare_element(sibling_1["element"] as JObject, element_output)) {
                                                        is_same_list = true;
                                                        direction = "horizontal";
                                                        interval = horizontal_2.Value<int>("index") - horizontal_1.Value<int>("index");
                                                        input_ele_i = input_ele_index;
                                                        //Console.WriteLine($" is same row with interval {interval}");
                                                        break;
                                                    }
                                                }
                                            }
                                        }

                                        if (!is_same_list && vertical_1 != null && vertical_2 != null) {
                                            //Console.WriteLine("checking col...");
                                            if (UIExtractor.compare_element(vertical_1["parent"] as JObject, vertical_2["parent"] as JObject)) {
                                                JArray siblings_1 = vertical_1["siblings"] as JArray;
                                                JArray siblings_2 = vertical_2["siblings"] as JArray;
                                                foreach (JObject sibling_1 in siblings_1) {
                                                    if (UIExtractor.compare_element(sibling_1["element"] as JObject, element_output)) {
                                                        is_same_list = true;
                                                        direction = "vertical";
                                                        interval = vertical_2.Value<int>("index") - vertical_1.Value<int>("index");
                                                        input_ele_i = input_ele_index;
                                                        //Console.WriteLine($" is same col with interval {interval}");
                                                        break;
                                                    }
                                                }
                                            }
                                        }
                                    }

                                    if (is_same_list) break;

                                }

                                string additional = "";

                                if (is_same) {
                                    additional = $"{output_ele_index}: same element as {input_ele_i}";
                                } else if (is_same_list) {
                                    additional = $"{output_ele_index}: same {direction} with interval {interval} as {input_ele_i}";
                                }


                                if (additional != "") {
                                    JArray inputs = new JArray { j + 1 };
                                    JObject structure_dependency = new JObject() {
                                        { "output", i + 1 },
                                        { "type", "Structure" },
                                        { "class", "relate" },
                                        { "additional", additional },
                                        { "inputs", inputs }
                                    };
                                    results.Add(structure_dependency);
                                    break;
                                }



                            }
                        }


                    }

                }

                // 3. 判断窗口是否相同
                
                JObject top_window_output = data_arr[i]["top_window"] as JObject;
                if (top_window_output != null && top_window_output.HasValues) {
                    // 如果和上一个不一样，就往前找和他一样的窗口
                    if (i > 0 && !compare_top_window(top_window_output, data_arr[i-1]["top_window"] as JObject)) {
                        // every input
                        for (int j = i - 2; j >= 0; j--) {
                            JObject top_window_input = data_arr[j]["top_window"] as JObject;
                            if (compare_top_window(top_window_input, top_window_output)) {
                                // 找到了
                                JArray inputs = new JArray { j + 1 };
                                JObject structure_dependency = new JObject() {
                                    { "output", i + 1 },
                                    { "type", "Structure" },
                                    { "class", "relate" },
                                    { "additional", "same window" },
                                    { "inputs", inputs }
                                };
                                results.Add(structure_dependency);
                                break;

                            }

                        }

                    }
                    
                }
            }

            return results;
        }


        public JArray merge_structure_dependencies(JArray dependencies, JArray dependencies_structure) {
            foreach (JObject dependency_structure in dependencies_structure) {
                foreach (JObject dependency in dependencies) {
                    if (dependency_structure["output"].ToString() == dependency["output"].ToString()
                        && dependency_structure["additional"].ToString() != "same window"
                        //&& dependency_structure["inputs"].ToString() == dependency["inputs"].ToString()
                        // TextInput不覆盖
                        && data_arr[int.Parse(dependency_structure["output"].ToString()) - 1]["type"].ToString() != "TextInput"
                        ) {
                        dependencies.Remove(dependency);
                        break;
                    }
                }
            }

            //dependency_structure 本身不相互覆盖
            foreach (JObject dependency_structure in dependencies_structure) {
                dependencies.Add(dependency_structure);
            }

            return dependencies;
        }


        public bool compare_top_window(JObject top_window_1, JObject top_window_2) {
            if (top_window_1.ContainsKey("process_name") && top_window_2.ContainsKey("process_name")) {
                if (top_window_1["process_name"].ToString() == top_window_2["process_name"].ToString()) {
                    if (top_window_1["process_name"].ToString() == "Chrome") {
                        if (top_window_1["top_tab"]["tab_id"].ToString() == top_window_2["top_tab"]["tab_id"].ToString()) {
                            return true;
                        }
                    } else {
                        if (top_window_1.ContainsKey("title") && top_window_2.ContainsKey("title")
                            && top_window_1["title"].ToString() == top_window_2["title"].ToString()) {
                            return true;
                        }
                    }
                }
            }

            return false;

        }

        
    }

}
