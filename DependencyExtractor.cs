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
        public DependencyExtractor(string _data_file_path, string _gragh_file_path) {
            // 加载operations
            data_arr = (JArray)Utils.read_json(_data_file_path);

            // operation数据转化成plain text
            string indexed_inputs = IndexedInputs(data_arr);
            indexed_inputs = indexed_inputs.Replace("\n", "\\n");
            Console.WriteLine(indexed_inputs.Replace("\\n", "\n"));

            // prompt1组装和预处理
            string promptFilePath1 = Path.Combine(Utils.res_dir, "prompt1.txt");
            string prompt1 = File.ReadAllText(promptFilePath1);
            prompt1 = prompt1.Replace("\"", "\\\"").Replace(Environment.NewLine, "\\n");
            prompt1 += "\\n\\nInput:\\n\\n";
            prompt1 += indexed_inputs.Replace("\"", "\\\"");
            prompt1 += "\\n\\nOutput:\\n\\n";

            // todo: 调用GPT，发现依赖关系，这里是一个GPT3.5示例
            // prompt1调用
            string res = Utils.GPT.call_gpt_35(prompt1);
            JArray dependencies = res2dependencies(res);
            dependencies = dependencies_filter(dependencies, data_arr);
            JArray dependencies_structure = extract_structure_dependencies(data_arr);
            Trace.WriteLine(dependencies_structure, "【结构依赖】");
            dependencies = merge_structure_dependencies(dependencies, dependencies_structure);
            Trace.WriteLine(dependencies, "【普通依赖关系结果】");

            JArray dependencies_normal = dependencies.DeepClone() as JArray;

            // prompt2组装和预处理
            string promptFilePath2 = Path.Combine(Utils.res_dir, "prompt2.txt");
            string prompt2 = File.ReadAllText(promptFilePath2);
            prompt2 = prompt2.Replace("\"", "\\\"").Replace(Environment.NewLine, "\\n");
            prompt2 += "\\n\\nInput:\\n\\n";
            prompt2 += indexed_inputs.Replace("\"", "\\\"");
            prompt2 += "\\n\\nOutput:\\n\\n";
            // prompt2调用
            string res2 = Utils.GPT.call_gpt_35(prompt2);
            JArray dependencies2 = res2dependencies(res2);
            if (dependencies2 != null)
                Trace.WriteLine(dependencies2, "gpt result2【迭代关系结果】");
            //将prompt2结果merge进prompt1结果
            foreach (JObject iter_dependency in dependencies2) {
                string iter_output = iter_dependency["output"].ToString();
                JArray iter_inputs = (JArray)iter_dependency["inputs"];
                if (iter_inputs.Contains(iter_output)) continue;
                foreach (JObject dependency in dependencies) {
                    // 删除prompt1对应的那条（如果有output相同的）
                    if (dependency["output"].ToString() == iter_output) {
                        dependencies.Remove(dependency);
                        break;
                    }
                }
                //增加prompt2的1条
                ((JArray)iter_dependency["inputs"]).Add(0);
                dependencies.Add(iter_dependency);
            }
            Trace.WriteLine("gpt result merge结果:");
            Trace.WriteLine(dependencies);

            JArray dependencies_iterable = new JArray(dependencies);

            // 处理成graph json并保存
            JObject task_graph = TaskGraph.build_graph(data_arr, dependencies_normal, dependencies_iterable);
            Utils.write_json(_gragh_file_path, task_graph);

        }



        // 操作步骤处理成文本
        public static string IndexedInputs(JArray inputs) {
            string text = "";
            for (int i = 0; i < inputs.Count; i++) {
                string input_nl = Input2Text((JObject)inputs[i]);
                text += $"{i + 1}. {input_nl}\\n";
            }
            return text;
        }

        public static string Input2Text(JObject input) {
            string type = input["type"].ToString();
            JObject paramDict = (JObject)input["param"];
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
                { "Enter", "Press." },
                { "WindowClose", "Close window." },
                { "SwitchTab", "Switch tab." },
                { "SelectText", "Select text." },
                { "Move", "Move file." }
            };

            if (typeMap.ContainsKey(type)) {
                string ret = typeMap[type];

                if (type == Operation.Copy.ToString()
                    || type == Operation.Paste.ToString()
                    || type == Operation.Cut.ToString()) {
                    return ret;
                }

                if (paramDict.ContainsKey("text") && !string.IsNullOrEmpty(paramDict["text"].ToString())) {
                    string text = paramDict["text"].ToString();
                    ret += $" Text: \"{TextProcess(text)}\".";
                }

                if (paramDict.ContainsKey("element")) {
                    ret += " Element:";
                    JArray elementList = (JArray)paramDict["element"];
                    foreach (JObject element in elementList) {
                        ret += $" {Element2Text(element)}";
                    }
                    ret += ".";
                }

                if (paramDict.ContainsKey("url"))
                    ret += $" Url: {paramDict["url"]}.";

                if (paramDict.ContainsKey("keydata"))
                    ret += $" Key: {paramDict["keydata"]}.";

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
                    text += "\" desc=" + TextProcess(element["description"].ToString(Formatting.None));
                text += ">";
                return text;
            } else {
                return "";
            }
        }

        public static string TextProcess(string text) {
            if (text == null)
                return "";
            text = text.Replace("\r", "\n");
            if (text.Length > 500)
                text = text.Replace("\n", "").Replace("\t", "").Substring(0, 500);
            return text;
        }



        // 处理GPT结果得到依赖关系，用Jarray表示

        public JArray res2dependencies(string gptResponse) {
            JArray results = new JArray();
            if (gptResponse == "") return results;

            if (gptResponse.Contains("results are:") || gptResponse.Contains("result is:")) {
                string resultsSection = gptResponse.Split(new string[] { "results are", "result is" }, StringSplitOptions.None)[1];
                //Trace.WriteLine(resultsSection, "resultsSection");
                foreach (Match match in Regex.Matches(resultsSection, @"(\d+)=(\w+)<([^>]+)>(\((\d+)(,\d+)*(,iteration number)*)\)")) {
                    int output = int.Parse(match.Groups[1].Value);
                    string className = match.Groups[2].Value;
                    string additional = match.Groups[3].Value;
                    int[] inputs = match.Groups[5].Value.Split(',').Select(int.Parse).ToArray();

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

            return results;
        }



        // 过滤不合理的GPT判断的依赖关系结果
        public JArray dependencies_filter(JArray dependencies, JArray data_arr) {
            JArray results = new JArray();

            foreach (JObject dependency in dependencies) {
                bool is_valid = true;

                int output = dependency.Value<int>("output");
                List<int> inputs = ((JArray)dependency["inputs"]).Select(jv => (int)jv).ToList();

                // 去掉自依赖
                if (inputs.Contains(output)) {
                    is_valid = false;
                }

                // 去掉Copy Paste等没有参数的操作
                List<string> invalid_operation = new List<string> {
                    Operation.Copy.ToString(),
                    Operation.Paste.ToString(),
                    Operation.Cut.ToString(),
                    Operation.Enter.ToString(),
                };

                JObject output_op = data_arr[output - 1] as JObject;
                if (invalid_operation.Contains(output_op["type"].ToString())) {
                    is_valid = false;
                }
                foreach (int input in inputs) {
                    JObject input_op = data_arr[input - 1] as JObject;
                    if (invalid_operation.Contains(input_op["type"].ToString())) {
                        is_valid = false;
                        break;
                    }
                }



                if (is_valid) {
                    results.Add(dependency);
                }

            }

            return results;
        }



        // 结构依赖
        public JArray extract_structure_dependencies(JArray data_arr) {
            JArray results = new JArray();

            // 检查两个操作的参数的element是否一样
            for (int i = 0; i < data_arr.Count; i++) {
                for (int j = i-1; j >=0; j--) {
                    JObject param_input = data_arr[j]["param"] as JObject;
                    JObject param_output = data_arr[i]["param"] as JObject;
                    if (param_input.ContainsKey("element") && param_output.ContainsKey("element")
                        && !param_input.ContainsKey("text") && !param_output.ContainsKey("text")
                        && ((JArray)param_input["element"]).Count > 0
                        && ((JArray)param_input["element"]).Count == ((JArray)param_output["element"]).Count) {

                        // 1.判断是否相同
                        bool is_same = true;
                        bool is_same_list_all = true;

                        for (int k = 0; k < ((JArray)param_input["element"]).Count; k++) {
                            JObject element1 = ((JArray)param_input["element"])[k] as JObject;
                            JObject element2 = ((JArray)param_output["element"])[k] as JObject;
                            if (!compare_element(element1, element2)) {
                                is_same = false;
                            }
                        }

                        if (is_same) {
                            JArray inputs = new JArray { j + 1 };
                            JObject structure_dependency = new JObject() {
                                { "output", i + 1 },
                                { "type", "Structure" },
                                { "class", "relate" },
                                { "additional", "same element" },
                                { "inputs", inputs }
                            };
                            results.Add(structure_dependency);
                        } else {
                            // 2.判断是否在同一列表
                            string direction_all = "";
                            int interval_all = 0;
                            //Console.WriteLine($" ==== checking same list...{i} {j}");

                            for (int k = 0; k < ((JArray)param_input["element"]).Count; k++) {
                                JObject element1 = ((JArray)param_input["element"])[k] as JObject;
                                JObject element2 = ((JArray)param_output["element"])[k] as JObject;

                                bool is_same_list = false;
                                string direction = "";
                                int interval = 0;

                                if (element1["list"].HasValues && element2["list"].HasValues) {
                                    if (compare_element(element1["list"]["parent"] as JObject, element2["list"]["parent"] as JObject)) {
                                        JObject row_1 = element1["list"]["row"] as JObject;
                                        JObject col_1 = element1["list"]["col"] as JObject;
                                        JObject row_2 = element2["list"]["row"] as JObject;
                                        JObject col_2 = element2["list"]["col"] as JObject;


                                        if (!is_same_list && row_1 != null && row_2 != null) {
                                            //Console.WriteLine("checking row...");
                                            JArray siblings_1 = row_1["siblings"] as JArray;
                                            JArray siblings_2 = row_2["siblings"] as JArray;
                                            foreach (JObject sibling_1 in siblings_1) {
                                                if (compare_element(sibling_1, element2)) {
                                                    is_same_list = true;
                                                    direction = "row";
                                                    interval = row_2.Value<int>("index") - row_1.Value<int>("index");
                                                    //Console.WriteLine($" is same row with interval {interval}");
                                                    break;
                                                }
                                            }

                                            if (!is_same_list) {
                                                foreach (JObject sibling_2 in siblings_2) {
                                                    if (compare_element(sibling_2, element1)) {
                                                        is_same_list = true;
                                                        direction = "row";
                                                        interval = row_2.Value<int>("index") - row_1.Value<int>("index");
                                                        //Console.WriteLine($" is same row with interval {interval}");
                                                        break;
                                                    }
                                                }
                                            }
                                        }

                                        if (!is_same_list && col_1 != null && col_2 != null) {
                                            //Console.WriteLine("checking col...");
                                            JArray siblings_1 = col_1["siblings"] as JArray;
                                            JArray siblings_2 = col_2["siblings"] as JArray;
                                            foreach (JObject sibling_1 in siblings_1) {
                                                if (compare_element(sibling_1, element2)) {
                                                    is_same_list = true;
                                                    direction = "col";
                                                    interval = col_2.Value<int>("index") - col_1.Value<int>("index");
                                                    //Console.WriteLine($" is same col with interval {interval}");
                                                    break;
                                                }
                                            }

                                            if (!is_same_list) {
                                                foreach (JObject sibling_2 in siblings_2) {
                                                    if (compare_element(sibling_2, element1)) {
                                                        is_same_list = true;
                                                        direction = "col";
                                                        interval = col_2.Value<int>("index") - col_1.Value<int>("index");
                                                        //Console.WriteLine($" is same col with interval {interval}");
                                                        break;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }

                                // 判断所有element的同列表数据是否一样，必须全部一样
                                if (is_same_list == false) {
                                    is_same_list_all = false;
                                    break;
                                }

                                if (direction_all == "" || direction_all == direction) {
                                    direction_all = direction;
                                } else {
                                    is_same_list_all = false;
                                    break;
                                }

                                if (interval_all == 0 || interval_all == interval) {
                                    interval_all = interval;
                                } else {
                                    is_same_list_all = false;
                                    break;
                                }
                            }
                            
                            if (is_same_list_all) {
                                JArray inputs = new JArray { j + 1 };
                                JObject structure_dependency = new JObject() {
                                    { "output", i + 1 },
                                    { "type", "Structure" },
                                    { "class", "relate" },
                                    { "additional", $"same {direction_all} with interval {interval_all}" },
                                    { "inputs", inputs }
                                };
                                results.Add(structure_dependency);
                            }


                        }

                        if (is_same || is_same_list_all) {
                            break;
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
                        && dependency_structure["inputs"].ToString() == dependency["inputs"].ToString()) {
                        dependencies.Remove(dependency);
                        break;
                    }
                }
                dependencies.Add(dependency_structure);
            }
            return dependencies;
        }

        // data里的element比较
        // element: {
        // "id": "Custom幻灯片 1",
        // "type": "Custom",
        // "name": "幻灯片 1",
        // "text": "",
        // "description":
        // "origin_info": {
        //      "name": "幻灯片 1",
        //      "classname": "",
        //      "autoid": "",
        //      "control_type": "Custom",
        //  }
        // "list": {}
        public bool compare_element(JObject element1, JObject element2) {
            if (element1["id"].ToString() == element2["id"].ToString() 
                && element1["type"].ToString() == element2["type"].ToString()
                && element1["name"].ToString() == element2["name"].ToString()
                && element1["text"].ToString() == element2["text"].ToString()) {
                return true;
            }
            return false;
        }
    }

}
