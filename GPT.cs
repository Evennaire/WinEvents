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
    public class GPT {

        public static string apiKey = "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";

        public static string call_gpt_4(string prompt) {


            return "";
        }

        public static string call_gpt_35(string prompt) {
            var endpoint = "https://api.openai.com/v1/chat/completions";

            var request = (HttpWebRequest)WebRequest.Create(endpoint);
            request.Method = "POST";
            request.Headers["Authorization"] = "Bearer " + apiKey;
            request.ContentType = "application/json";

            string requestBody = $@"{{
                ""model"": ""gpt-3.5-turbo"",
                ""messages"": [{{""role"": ""user"", ""content"": ""{prompt}""}}],
                ""temperature"": 0
            }}";

            Console.WriteLine(requestBody);

            byte[] byteArray = Encoding.UTF8.GetBytes(requestBody);
            request.ContentLength = byteArray.Length;

            using (Stream dataStream = request.GetRequestStream()) {
                dataStream.Write(byteArray, 0, byteArray.Length);
            }

            try {
                using (WebResponse response = request.GetResponse()) {
                    using (Stream responseStream = response.GetResponseStream()) {
                        using (StreamReader reader = new StreamReader(responseStream)) {
                            string responseJson = reader.ReadToEnd();
                            Console.WriteLine(responseJson);
                            JObject res = JObject.Parse(responseJson);
                            return res["choices"][0]["message"]["content"].ToString();
                        }
                    }
                }
            } catch (WebException ex) {
                using (WebResponse response = ex.Response) {
                    using (Stream responseStream = response.GetResponseStream()) {
                        using (StreamReader reader = new StreamReader(responseStream)) {
                            string errorJson = reader.ReadToEnd();
                            Console.WriteLine(errorJson);
                            return "";
                        }
                    }
                }
            }
        }
    }


    public class DependencyExtractor {

        List<JObject> data_list = null;

        JsonWriter graph_json = null;
        StreamWriter graph_sw = null;
        List<JObject> graph_list = null;

        public DependencyExtractor(string _data_file_path, string _gragh_file_path) {

            graph_list = new List<JObject>();

            // from data path to data list
            JArray data_arr = (JArray)Global.read_json(_data_file_path);
            data_list = new List<JObject>();
            foreach (JObject op_data in data_arr) {
                data_list.Add(op_data);
            }

            string indexed_inputs = IndexedInputs(data_list);
            Console.WriteLine(indexed_inputs.Replace("\\n", "\n"));

            // prompt组装和预处理
            string promptFilePath = Path.Combine(Global.res_dir, "prompt.txt");
            string prompt = File.ReadAllText(promptFilePath);
            prompt = prompt.Replace("\"", "\\\"").Replace(Environment.NewLine, "\\n");
            prompt += "\\n\\nInput:\\n\\n";
            prompt += indexed_inputs.Replace("\"", "\\\"");
            prompt += "\\n\\nOutput:\\n\\n";

            // todo: 调用GPT，发现依赖关系，这里是一个GPT3.5示例
            // Dependency:
            // {
            //  "output": <index of output node>, // 
            //  "type": "Text"/"Element", // 
            //  "class": "relate", // 
            //  "additional": <additional description of the dependency>, 
            //  "inputs": [<index of input_1>, <index of input_2>, ...]
            // }
            string res = GPT.call_gpt_35(prompt);
            JArray dependencies = res2dependencies(res);
            Console.WriteLine(dependencies);


            // 判断任务结构
            string task_type = "normal";


            JArray operations = new JArray(data_arr);
            for (int i = 0;  i < operations.Count; i++) {
                JObject op_data = operations[i] as JObject;
                int index = i + 1;
                // 如果index是某一个dependency的input，且不是任何dependencies的output，则是slot
                // 如果是slot，而且判断为一个循环任务，而且op_data["param"]里有"element"且op_data["param"]["element"][0]["list"]中有内容，不为空，则为iterable

                bool isSlot = false;
                foreach (var dependency in dependencies) {
                    JArray inputs = (JArray)dependency["inputs"];

                    bool isInput = false;
                    foreach (var item in inputs) {
                        if ((int)item == index) {
                            isInput = true;
                            break;
                        }
                    }
                    if (isInput) {
                        isSlot = true;
                        break;
                    }
                }
                foreach (var dependency in dependencies) {
                    int outputIndex = (int)dependency["output"];
                    if (outputIndex == index) {
                        isSlot = false;
                    }
                }


                bool isIterable = false;
                if (isSlot && ((JObject)op_data["param"]).ContainsKey("element")) {
                    JObject element_list = op_data["param"]["element"][0]["list"] as JObject;
                    if (element_list != null && element_list.HasValues) {
                        isIterable = true;
                    }
                }

                if (isIterable) {
                    op_data["param_type"] = "iterable";
                    task_type = "iterable";
                } else if (isSlot) {
                    op_data["param_type"] = "slot";
                } else {
                    op_data["param_type"] = "normal";
                }
            }


            JObject graph = new JObject() {
                { "type", task_type },
                { "operations", operations },
                { "dependencies", dependencies },
            };


            // save dependencies to _gragh_file_path
            Global.write_json(_gragh_file_path, graph);

        }






        // 操作步骤处理成文本
        public static string IndexedInputs(List<JObject> inputs) {
            string text = "";
            for (int i = 0; i < inputs.Count; i++) {
                string input_nl = Input2Text(inputs[i]);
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

                foreach (Match match in Regex.Matches(resultsSection, @"(\d+)=(\w+)<([\w\s\""\*]+)>(\((\d+)(,\d+)*)\)")) {
                    int output = int.Parse(match.Groups[1].Value);
                    string className = match.Groups[2].Value;
                    string additional = match.Groups[3].Value;
                    int[] inputs = match.Groups[5].Value.Split(',').Select(int.Parse).ToArray();

                    JObject function = new JObject();
                    function["output"] = output;
                    if (data_list[output - 1]["type"].ToString() == "TextInput") {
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
