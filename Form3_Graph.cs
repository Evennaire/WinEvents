using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Policy;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using CefSharp;
using CefSharp.DevTools.Database;
using CefSharp.WinForms;
using Newtonsoft.Json.Linq;
using static Emgu.CV.DepthAI.Camera;
using static System.Net.Mime.MediaTypeNames;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using Sunny.UI.Win32;

namespace WinEvents {


    [System.Security.Permissions.PermissionSet(System.Security.Permissions.SecurityAction.Demand, Name = "FullTrust")]
    [System.Runtime.InteropServices.ComVisibleAttribute(true)]

    public partial class Form3_Graph : Form {

        public string _data_filename = "";
        public string _graph_filename = "";
        public Form3_Graph() {
            InitializeComponent();
            
            chromiumWebBrowser1.Dock = DockStyle.Fill;
            chromiumWebBrowser1.JavascriptMessageReceived += OnBrowserJavascriptMessageReceived;
        }

        private void OnBrowserJavascriptMessageReceived(object sender, JavascriptMessageReceivedEventArgs e) {
            var res_json = (string)e.Message;
            JObject res = JObject.Parse(res_json);
            //Console.WriteLine(res);

            string cmd = res["cmd"].ToString();
            if (cmd == "Save") {
                string task_name = res["task_name"].ToString();
                string task_type = res["task_type"].ToString();
                string graph = res["graph"].ToString();
                JObject gojsModel = JObject.Parse(graph);

                // 从用户反馈后的model里更新依赖关系和其它信息
                if (update_task(gojsModel, task_type)) {
                    // 保存到数据库，只保存log的目录路径
                    Console.WriteLine(_data_filename);
                    char[] separators = { '\\', '/' };
                    string[] paths = _data_filename.Split(separators);
                    string task_path = paths[paths.Length - 2];
                    if (TaskRepository.AddTask(task_name, task_path)) {
                        MessageBox.Show("任务保存成功！", "提示");
                        Close_Form(DialogResult.No);
                    } else {
                        MessageBox.Show("任务保存失败，请检查任务是否重名", "提示");
                    }
                } else {
                    MessageBox.Show("任务保存失败，请检查任务参数设置", "提示");
                }

                
            } else if (cmd == "Run") {
                string task_name = res["task_name"].ToString();
                string task_type = res["task_type"].ToString();
                string graph = res["graph"].ToString();
                JObject gojsModel = JObject.Parse(graph);

                if (update_task(gojsModel, task_type)) {
                    // 循环任务直接运行
                    Close_Form(DialogResult.OK);
                } else {
                    MessageBox.Show("任务保存失败，请检查任务参数设置", "提示");
                }
                
            } else if (cmd == "EditIter") {
                string data = res["data"].ToString();
                string node_key = res["node_key"].ToString();
                JArray data_json = JArray.Parse(data);

                Form5_EditIter edit_iter = null;
                // 创建和显示 Form3 必须在 UI 线程上进行
                this.Invoke((MethodInvoker)(() =>
                {
                    edit_iter = new Form5_EditIter();
                    edit_iter.init(data_json);
                    edit_iter.ShowDialog();
                }));

                // 处理 Form3 关闭后的逻辑
                if (edit_iter.DialogResult == DialogResult.OK) {
                    // 执行需要的操作
                    JArray modified_elements = edit_iter.elements_data;
                    //Console.WriteLine(modified_elements);

                    List<Dictionary<string, object>> elements = modified_elements.ToObject<List<Dictionary<string, object>>>();
                    string elements_string = Newtonsoft.Json.JsonConvert.SerializeObject(elements);

                    // 更新到图里
                    string script = $"update_iter({elements_string}, {node_key}); ";
                    //Console.WriteLine(script);

                    chromiumWebBrowser1.ExecuteScriptAsync(script);
                }

            }
        }

        private void Close_Form(DialogResult result) {

            if (this.InvokeRequired) {
                this.Invoke(new Action<DialogResult>(Close_Form), result);
            } else {
                DialogResult = result;
                Close();
            }
        }



        public bool update_task(JObject jsmodel, string task_type) {
            //Console.WriteLine(jsmodel);
            JArray links = jsmodel["linkDataArray"] as JArray;
            JArray nodes = jsmodel["nodeDataArray"] as JArray;

            // from links to dependencies

            Dictionary<int, List<JObject>> outputLinks = new Dictionary<int, List<JObject>>();
            Dictionary<int, List<JObject>> outputLinks_iterable = new Dictionary<int, List<JObject>>();
            JArray restoredDependencies = new JArray();
            JArray restoredDependencies_iterable = new JArray();

            foreach (JObject link in links) {
                if (link.ContainsKey("category")) {
                    int output = link.Value<int>("to");
                    if (link.Value<string>("task_type") == "normal") {
                        if (link.Value<string>("type") != "Structure") { // 对于Text和Element依赖需要合并output相同的依赖
                            if (!outputLinks.ContainsKey(output)) {
                                outputLinks[output] = new List<JObject>();
                            }
                            outputLinks[output].Add(link);

                        } else { // 对于Structure依赖不需要合并，直接加入
                            var dependency = new JObject();
                            dependency["output"] = output;
                            dependency["class"] = link.Value<string>("class");
                            dependency["additional"] = link.Value<string>("info");
                            dependency["type"] = link.Value<string>("type");
                            dependency["inputs"] = new JArray() { link.Value<int>("from") };

                            restoredDependencies.Add(dependency);
                        }
                    } else if (link.Value<string>("task_type") == "iter") {
                        if (link.Value<string>("type") != "Structure") { // 对于Text和Element依赖需要合并output相同的依赖
                            if (!outputLinks_iterable.ContainsKey(output)) {
                                outputLinks_iterable[output] = new List<JObject>();
                            }
                            outputLinks_iterable[output].Add(link);

                        } else {
                            var dependency = new JObject();
                            dependency["output"] = output;
                            dependency["class"] = link.Value<string>("class");
                            dependency["additional"] = link.Value<string>("info");
                            dependency["type"] = link.Value<string>("type");
                            dependency["inputs"] = new JArray() { link.Value<int>("from") };

                            restoredDependencies_iterable.Add(dependency);
                        }
                    }

                    
                }
            }

            foreach (var kvp in outputLinks) {
                int output = kvp.Key;
                List<JObject> links_same_output = kvp.Value;

                var dependency = new JObject();
                dependency["output"] = output;
                dependency["class"] = links_same_output[0].Value<string>("class");
                dependency["additional"] = links_same_output[0].Value<string>("info");
                dependency["type"] = links_same_output[0].Value<string>("type");
                dependency["inputs"] = new JArray(links_same_output.Select(link_same_output => link_same_output.Value<int>("from")));

                restoredDependencies.Add(dependency);
                
            }

            foreach (var kvp in outputLinks_iterable) {
                int output = kvp.Key;
                List<JObject> links_same_output = kvp.Value;

                var dependency = new JObject();
                dependency["output"] = output;
                dependency["class"] = links_same_output[0].Value<string>("class");
                dependency["additional"] = links_same_output[0].Value<string>("info");
                dependency["type"] = links_same_output[0].Value<string>("type");
                dependency["inputs"] = new JArray(links_same_output.Select(link_same_output => link_same_output.Value<int>("from")));

                restoredDependencies_iterable.Add(dependency);
            }



            // from nodes to operations
            JArray operations = (Utils.read_json(_graph_filename) as JObject)["operations"] as JArray;
            
            foreach (JObject node in nodes) {
                int index = node.Value<int>("key");
                if (index > 0) {
                    // 更新param_type
                    string param_type = node.Value<string>("param_type");
                    operations[index - 1]["param_type"] = param_type;

                    // 更新slot value
                    string slot_text = node.Value<string>("slot_text");
                    if (slot_text != "" && param_type == "slot") {
                        if (!(operations[index - 1] as JObject).ContainsKey("slot_value")) {
                            operations[index - 1]["slot_value"] = new JObject();
                        }
                        operations[index - 1]["slot_value"]["text"] = slot_text;
                    } 
                    // todo: 更新slot elements
                    

                    // 更新列表信息
                    JArray elements_modified = node.Value<JArray>("element");
                    for (int i = 0; i < elements_modified.Count; i++) {
                        JObject list_modified = elements_modified[i].Value<JObject>("list");
                        operations[index - 1]["param"]["element"][i]["list"] = list_modified;
                    }

                }

            }

            // 用户反馈
            string user_feedback = "";
            //判断用户增加/修改了哪些依赖关系,并组装用户反馈(user_feedback)
            JArray old_dependencies = (Utils.read_json(_graph_filename) as JObject)["dependencies"] as JArray;
            JArray new_dependencies = restoredDependencies;
            JArray added_dependencies = GetAddedDependency(old_dependencies, new_dependencies, ref user_feedback);
            JArray modified_dependencies = GetModifiedDependency(old_dependencies, new_dependencies, ref user_feedback);
            Trace.WriteLine("Add Dependency!" + added_dependencies.ToString());
            Trace.WriteLine("Modify Dependency!" + modified_dependencies.ToString());
            Trace.WriteLine("user_feedback:" + user_feedback);
            // 反思模块
            ExecuteReflection(added_dependencies, modified_dependencies, user_feedback);
            //
            if (TaskGraph.check_task(operations, restoredDependencies, restoredDependencies_iterable, task_type)) {
                Utils.write_json(_graph_filename, TaskGraph.build_graph(operations, restoredDependencies, restoredDependencies_iterable, task_type));
                return true;
            }else {
                return false;
            }
        }

        public void ExecuteReflection(JArray added_dependencies, JArray modified_dependencies, string user_feedback)
        {
            Trace.WriteLine("【反思模块】");
            // 如果没有增加/修改，不进行反思
            if(added_dependencies == null && modified_dependencies == null)
                return;
            // 反思prompt的组装和预处理
            string reflectPromptFilePath = Path.Combine(Utils.res_dir, "prompt_reflection.txt");
            string reflect_prompt = File.ReadAllText(reflectPromptFilePath);
            reflect_prompt = reflect_prompt.Replace("\"", "\\\"").Replace(Environment.NewLine, "\\n");
            reflect_prompt += "\\nInput:\\n";
            JArray data_arr = (JArray)Utils.read_json(_data_filename);
            string indexed_inputs = DependencyExtractor.IndexedInputs(data_arr);
            indexed_inputs = indexed_inputs.Replace("\n", "\\n");
            reflect_prompt += indexed_inputs.Replace("\"", "\\\"");
            reflect_prompt += "\\nOutput:\\n\\n";
            reflect_prompt += "The Error in Your Response:\\n";
            foreach (JObject dependency in added_dependencies){
                int output_index = (int)dependency["output"];
                string analyse = Form1_Main.actionInfoCollection.GetActionContent(output_index-1); //注意dependency["output"]从1开始
                if (analyse != null)
                    analyse = analyse.Replace("\n", "\\n");
                else analyse = "";
                reflect_prompt += analyse + "\\n";
            }
            foreach (JObject dependency in modified_dependencies){
                int output_index = (int)dependency["output"];
                string analyse = Form1_Main.actionInfoCollection.GetActionContent(output_index-1);
                if (analyse != null)
                    analyse = analyse.Replace("\n", "\\n");
                else analyse = "";
                reflect_prompt += analyse + "\\n";
            }
            reflect_prompt += "\\nUser's Correction:\\n";
            reflect_prompt += user_feedback;
            reflect_prompt += "\\nYour Reflection:\\n1.why my previous answer was incorrect:\\n";
            // prompt调用
            Task task = Task.Factory.StartNew(() => {
                string gpt_response = Utils.GPT.call_gpt_4(reflect_prompt);
                // 处理gpt反思结果
                Trace.WriteLine("【gpt_response】" + gpt_response);
                //用于测试 start
                //gpt_response = "4.suggestion(only output the choosen suggestion):\\nC.SUBCATEGORY.modify(3.1.text_creation.compose_text).name(3.1.text_creation.compose_and_send_email).example1(y = 3.1.text_creation.compose_and_send_email < write and send an email based on the subject > (x)).example2(y = 3.1.text_creation.compose_and_send_email < write and send an application for the post> (x)).[endC]\\nB.RULE - DATABASE.add(If the user is performing an action that involves sending or submitting information(like an email), it is likely related to a previous action where the user created or composed that information).[endB]";
                //用于测试 end
                string gpt_suggestion = "";
                string pattern_suggestion = @"4\.suggestion(\(only output the choosen suggestion\))?[：:](.*)";
                MatchCollection matches = Regex.Matches(gpt_response, pattern_suggestion, RegexOptions.Singleline);
                if (matches.Count > 0){
                    gpt_suggestion = matches[0].Groups[2].Value;
                    Trace.WriteLine("【提取gpt_suggestion】" + gpt_suggestion);
                }
                else
                    Trace.WriteLine("没有从反思回复中提取出gpt_suggestion！");
                // 提取出具体修改方式
                string pattern_modify_rule = @"A\.RULE\s?-\s?DATABASE\.modify\((\d+)[.,](.+)\)\.content\((.*)\)\.?\s*?\[endA\]";
                string pattern_add_rule  = @"B\.RULE\s?-\s?DATABASE\.add\((.*)\)\.?\s*?\[endB\]";
                string pattern_modify_category = @"C\.SUBCATEGORY\.modify\((.+)\.(.+)\)\.name\((.+)\.(.+)\)\.example1\((.*)\).example2\((.*)\)\.?\s*?\[endC\]";
                string pattern_add_category = @"D\.SUBCATEGORY\.add\([0-9.]*(.+)\.(.+)\)\.example1\((.*)\)\.example2\((.*)\)\.?\s*?\[endD\]";
                string pattern_none = @"E\.(NONE|none)\.?\s*?\[endE\]";
                bool pattern_success = true;
                // 对prompt进行修改
                MatchCollection matches_modify_rule = Regex.Matches(gpt_suggestion, pattern_modify_rule);
                if (matches_modify_rule.Count > 0){
                    int rule_index = int.Parse(matches_modify_rule[0].Groups[1].Value);
                    string rule_content_old = matches_modify_rule[0].Groups[2].Value;
                    string rule_content_new = matches_modify_rule[0].Groups[3].Value;
                    pattern_success &= PromptEvolvement.modify_rule(rule_index, rule_content_old, rule_content_new);
                }
                MatchCollection matches_add_rule = Regex.Matches(gpt_suggestion, pattern_add_rule);
                if (matches_add_rule.Count > 0)
                {
                    string new_rule = matches_add_rule[0].Groups[1].Value;
                    pattern_success &= PromptEvolvement.add_rule(new_rule);
                }
                MatchCollection matches_modify_category = Regex.Matches(gpt_suggestion, pattern_modify_category);
                if (matches_modify_category.Count > 0){
                    string main_category_old = matches_modify_category[0].Groups[1].Value;
                    string sub_category_old = matches_modify_category[0].Groups[2].Value;
                    string main_category_new = matches_modify_category[0].Groups[3].Value;
                    string sub_category_new = matches_modify_category[0].Groups[4].Value;
                    string example1 = matches_modify_category[0].Groups[5].Value;
                    string example2 = matches_modify_category[0].Groups[6].Value;
                    pattern_success &= PromptEvolvement.modify_category(main_category_old, sub_category_old, main_category_new, sub_category_new, example1, example2);
                }
                MatchCollection matches_add_category = Regex.Matches(gpt_suggestion, pattern_add_category);
                if (matches_add_category.Count > 0)
                {
                    string main_category = matches_add_category[0].Groups[1].Value;
                    string sub_category = matches_add_category[0].Groups[2].Value;
                    string example1 = matches_add_category[0].Groups[3].Value;
                    string example2 = matches_add_category[0].Groups[4].Value;
                    pattern_success &= PromptEvolvement.add_category(main_category, sub_category, example1, example2);
                }
                MatchCollection matches_none = Regex.Matches(gpt_suggestion, pattern_none);
                if (matches_none.Count > 0){
                    Trace.WriteLine("【修改E】none");
                }
            });
        }

        public static JArray GetAddedDependency(JArray oldDependencies, JArray newDependencies, ref string userFeedback)
        {
            List<JToken> result = new List<JToken>();

            foreach (JToken newDep in newDependencies)
            {
                bool foundMatch = false;

                foreach (JToken oldDep in oldDependencies)
                {
                    if (JToken.DeepEquals(newDep["output"], oldDep["output"]) && JToken.DeepEquals(newDep["inputs"], oldDep["inputs"]))
                    {
                        foundMatch = true;
                        break;
                    }
                }

                if (!foundMatch)
                {
                    result.Add(newDep);
                    List<int> inputsList = newDep["inputs"].ToObject<List<int>>();
                    string inputsString = string.Join(", ", inputsList);
                    userFeedback = userFeedback + newDep["output"] + "=" + newDep["additional"] + "(" + inputsString + ").\\n";
                }
            }

            return new JArray(result);
        }

        public static JArray GetModifiedDependency(JArray oldDependencies, JArray newDependencies, ref string userFeedback)
        {
            List<JToken> result = new List<JToken>();

            foreach (JToken newDep in newDependencies)
            {
                foreach (JToken oldDep in oldDependencies)
                {
                    // Compare 'output' and 'inputs' fields using JToken.DeepEquals
                    if (JToken.DeepEquals(newDep["output"], oldDep["output"]) && JToken.DeepEquals(newDep["inputs"], oldDep["inputs"]))
                    {
                        // Compare 'class' and 'additional' fields
                        if (!JToken.DeepEquals(newDep["class"], oldDep["class"]) || !JToken.DeepEquals(newDep["additional"], oldDep["additional"]))
                        {
                            result.Add(newDep);
                            List<int> inputsList = newDep["inputs"].ToObject<List<int>>();
                            string inputsString = string.Join(", ", inputsList);
                            userFeedback = userFeedback + newDep["output"] + "=" + newDep["additional"] + "(" + inputsString + ").\\n";
                        }
                        break;
                    }
                }
            }
            return new JArray(result);
        }

        public void init(string data_filename, string graph_filename, string task_name="") {
            _data_filename = data_filename;
            _graph_filename = graph_filename;

            JObject graph = Utils.read_json(graph_filename) as JObject;

            // 初始化原始节点
            string graph_type = graph["type"].ToString();
            JArray op_array = graph["operations"] as JArray;

            List<Dictionary<string, object>> nodes = new List<Dictionary<string, object>>();
            List<Dictionary<string, string>> links = new List<Dictionary<string, string>>();


            // 所有任务都加一个Counter
            bool is_iter = graph_type == "iter";
            var node_counter = new Dictionary<string, object>() {
                { "key", "0" },
                { "category", "Counter" },
                { "type", "Counter" },
                { "param_type", "" },
                { "element", new List<Dictionary<string, object>>() },
                { "text", "" },
                { "window", "" },
                { "visible", is_iter }
            };
            nodes.Add(node_counter);

            for (int i = 0; i < op_array.Count; i++) {
                JObject op = op_array[i] as JObject;

                string op_type = op.Value<string>("type");
                string param_type = op.Value<string>("param_type");
                string iterable = op.Value<string>("iterable");

                // top_window
                string op_window = "";
                if (op_type != Operation.WindowFocusChange.ToString()) {
                    op_window = op["top_window"]["process_name"].ToString();
                }

                // param
                string op_text = "";
                List<Dictionary<string, object>> op_elements = new List<Dictionary<string, object>>();
                
                JObject param = op["param"] as JObject;
                if (param.ContainsKey("text")) {
                    op_text = param["text"].ToString();
                }
                if (param.ContainsKey("element")) {
                    JArray elements = param["element"] as JArray;


                    foreach (JObject element in elements) {
                        Dictionary<string, object> list = element["list"].ToObject<Dictionary<string, object>>();

                        Dictionary<string, object> element_dict = new Dictionary<string, object>() {
                            { "type",  element["type"].ToString() },
                            { "name", element["name"].ToString() },
                            { "text", element["text"].ToString() },
                            { "description",  element["description"].ToString() },
                            { "list", list },
                        };

                        op_elements.Add(element_dict);
                    }
                }

                // slot value
                string slot_text = "";
                List<Dictionary<string, object>> slot_elements = new List<Dictionary<string, object>>();
                if (op.ContainsKey("slot_value")) {
                    JObject slot_value = op["slot_value"] as JObject;
                    if (slot_value.ContainsKey("text")) {
                        slot_text = slot_value["text"].ToString();
                    }
                    if (slot_value.ContainsKey("element")) {
                        JArray elements = slot_value["element"] as JArray;


                        foreach (JObject element in elements) {
                            Dictionary<string, object> list = element["list"].ToObject<Dictionary<string, object>>();

                            Dictionary<string, object> element_dict = new Dictionary<string, object>() {
                                { "type",  element["type"].ToString() },
                                { "name", element["name"].ToString() },
                                { "text", element["text"].ToString() },
                                { "description",  element["description"].ToString() },
                                { "list", list },
                            };

                            slot_elements.Add(element_dict);
                        }
                    }
                }


                var node = new Dictionary<string, object>() {
                    { "key", (i+1).ToString() },
                    { "type", op_type },
                    { "param_type", param_type },
                    { "iterable", iterable },
                    { "element", op_elements },
                    { "text", op_text },
                    { "window", op_window },
                    { "slot_text", slot_text },
                    { "slot_element", slot_elements }
                };
                nodes.Add(node);

            }

            for (int i = 1; i < nodes.Count; i++) {
                var link = new Dictionary<string, string> { 
                    { "from", (i).ToString() }, 
                    { "to", (i+1).ToString() }, 
                    { "info", "" } 
                };
                links.Add(link);
            }

            // 初始化依赖边
            JArray dependency_array = graph["dependencies"] as JArray;
            foreach (var dependency in dependency_array) {
                int output = dependency.Value<int>("output");
                string className = dependency.Value<string>("class");
                string additional = dependency.Value<string>("additional");
                string type = dependency.Value<string>("type");
                int[] inputs = dependency["inputs"].ToObject<int[]>();
                foreach (var input in inputs) {
                    var link = new Dictionary<string, string> {
                        { "from", input.ToString() },
                        { "to", output.ToString() },
                        { "category", "Dependency" },
                        { "type", type },
                        { "class", className },
                        { "info", additional },
                        { "task_type", "normal" },
                    };
                    links.Add(link);
                }
            }

            JArray dependency_array_iterable = graph["dependencies_iterable"] as JArray;
            foreach (var dependency in dependency_array_iterable) {
                int output = dependency.Value<int>("output");
                string className = dependency.Value<string>("class");
                string additional = dependency.Value<string>("additional");
                string type = dependency.Value<string>("type");
                int[] inputs = dependency["inputs"].ToObject<int[]>();
                foreach (var input in inputs) {
                    var link = new Dictionary<string, string> {
                        { "from", input.ToString() },
                        { "to", output.ToString() },
                        { "category", "Dependency" },
                        { "type", type },
                        { "class", className },
                        { "info", additional },
                        { "task_type", "iter" },
                    };
                    links.Add(link);
                }
            }


            string nodesJson = Newtonsoft.Json.JsonConvert.SerializeObject(nodes);
            string linksJson = Newtonsoft.Json.JsonConvert.SerializeObject(links);

            string htmlFilePath = "WinEvents.Form3_Graph.htm";//Path.Combine(Utils.res_dir, "Form_Graph.htm");
            //string htmlFileUrl = new Uri(htmlFilePath).AbsoluteUri;

            string html = Utils.GetEmbeddedResource(htmlFilePath);//File.ReadAllText(htmlFilePath);
            html = html.Replace("/*NODES*/", nodesJson);
            html = html.Replace("/*LINKS*/", linksJson);
            html = html.Replace("/*TASKNAME*/", task_name);
            html = html.Replace("/*TASKTYPE*/", graph_type);

            BrowserSettings settings = new BrowserSettings {
                DefaultEncoding = "utf-8"
            };
            chromiumWebBrowser1.BrowserSettings = settings;
            chromiumWebBrowser1.LoadHtml(html, base64Encode: true);
            //chromiumWebBrowser1.Load(htmlFileUrl);


        }
    }
}
