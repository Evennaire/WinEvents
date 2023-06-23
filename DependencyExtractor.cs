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

namespace WinEvents {
    public class DependencyExtractor {

        JArray data_arr = null;
        public DependencyExtractor(string _data_file_path, string _gragh_file_path) {
            // 加载operations
            data_arr = (JArray)Utils.read_json(_data_file_path);

            // operation数据转化成plain text
            string indexed_inputs = IndexedInputs(data_arr);
            Console.WriteLine(indexed_inputs.Replace("\\n", "\n"));

            // prompt组装和预处理
            string promptFilePath = Path.Combine(Utils.res_dir, "prompt.txt");
            string prompt = File.ReadAllText(promptFilePath);
            prompt = prompt.Replace("\"", "\\\"").Replace(Environment.NewLine, "\\n");
            prompt += "\\n\\nInput:\\n\\n";
            prompt += indexed_inputs.Replace("\"", "\\\"");
            prompt += "\\n\\nOutput:\\n\\n";

            // todo: 调用GPT，发现依赖关系，这里是一个GPT3.5示例
            // Dependency:
            // {
            //     "output": <index of output node>, 
            //     "type": "Text"/"Element", 
            //     "class": "relate", 
            //     "additional": <additional description of the dependency>, 
            //     "inputs": [<index of input_1>, <index of input_2>, ...]
            // }
            string res = Utils.GPT.call_gpt_35(prompt);
            JArray dependencies = res2dependencies(res);
            Console.WriteLine(dependencies);

            // 处理成graph json并保存
            JObject task_graph = TaskGraph.build_graph(data_arr, dependencies);
            Utils.write_json(_gragh_file_path, task_graph);

        }



        // 操作步骤处理成文本
        public static string IndexedInputs(JArray inputs) {
            string text = "";
            for (int i = 0; i < inputs.Count; i++) {
                string input_nl = Input2Text((JObject)inputs[i]);
                text += $"{i+1}. {input_nl}\\n";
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
                    text += "\" desc=\"" + TextProcess(element["description"].ToString()) + "\"";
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
            if (gptResponse == "") return null;
            JArray results = new JArray();

            if (gptResponse.Contains("results are:")) {
                string resultsSection = gptResponse.Split(new string[] { "results are" }, StringSplitOptions.None)[1];

                foreach (Match match in Regex.Matches(resultsSection, @"(\d+)=(\w+)<([^>]+)>(\((\d+)(,\d+)*)\)")) {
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
    }

}
