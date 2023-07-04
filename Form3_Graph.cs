using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CefSharp;
using CefSharp.WinForms;
using Newtonsoft.Json.Linq;
using static Emgu.CV.Fuzzy.FuzzyInvoke;
using static Emgu.CV.ML.SVM;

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
            Console.WriteLine(res);

            string cmd = res["cmd"].ToString();
            string task_name = res["task_name"].ToString();
            string task_type = res["task_type"].ToString();
            string graph = res["graph"].ToString();
            JObject gojsModel = JObject.Parse(graph);

            // 从用户反馈后的model里更新依赖关系和其它信息
            update_task(gojsModel, task_type);

            if (cmd == "Save") {
                // 保存到数据库，只保存log的目录路径
                Console.WriteLine(_data_filename);
                char[] separators = { '\\', '/' };
                string[] paths = _data_filename.Split(separators);
                string task_path = paths[paths.Length - 2];
                if (TaskRepository.AddTask(task_name, task_path)) {
                    MessageBox.Show("任务保存成功！", "提示");
                } else {
                    MessageBox.Show("任务保存失败，请检查任务是否重名", "提示");
                }
            } else if (cmd == "Run") {
                // 循环任务直接运行
            }
        }


        public void update_task(JObject jsmodel, string task_type) {
            Console.WriteLine(jsmodel);
            JArray links = jsmodel["linkDataArray"] as JArray;
            JArray nodes = jsmodel["nodeDataArray"] as JArray;

            // from links to dependencies

            Dictionary<int, List<JObject>> outputLinks = new Dictionary<int, List<JObject>>();
            Dictionary<int, List<JObject>> outputLinks_iterable = new Dictionary<int, List<JObject>>();

            foreach (JObject link in links) {
                if (link.ContainsKey("category")) {
                    int output = link.Value<int>("to");
                    if (link.Value<string>("task_type") == "normal") {
                        if (!outputLinks.ContainsKey(output)) {
                            outputLinks[output] = new List<JObject>();
                        }
                        outputLinks[output].Add(link);
                    } else if (link.Value<string>("task_type") == "iterable") {
                        if (!outputLinks_iterable.ContainsKey(output)) {
                            outputLinks_iterable[output] = new List<JObject>();
                        }
                        outputLinks_iterable[output].Add(link);
                    }
                }
            }
            JArray restoredDependencies = new JArray();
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

            JArray restoredDependencies_iterable = new JArray();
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


            JArray operations = Utils.read_json(_data_filename) as JArray;

            foreach (JObject node in nodes) {
                int index = node.Value<int>("key");
                string param_type = node.Value<string>("param_type");
                if (index > 0) {
                    operations[index - 1]["param_type"] = param_type;
                }
            }

            Utils.write_json(_graph_filename, TaskGraph.build_graph(operations, restoredDependencies, restoredDependencies_iterable, task_type));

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
            bool is_iterable = graph_type == "iterable";
            var node_counter = new Dictionary<string, object>() {
                { "key", "0" },
                { "category", "Counter" },
                { "type", "Counter" },
                { "param_type", "" },
                { "element", new List<Dictionary<string, object>>() },
                { "text", "" },
                { "window", "" },
                { "visible", is_iterable }
            };
            nodes.Add(node_counter);

            for (int i = 0; i < op_array.Count; i++) {
                var op = op_array[i];

                string op_type = op.Value<string>("type");
                string param_type = op.Value<string>("param_type");
                string iterable = op.Value<string>("iterable");
                string op_text = "";
                List<Dictionary<string, object>> op_elements = new List<Dictionary<string, object>>();
                string op_window = "";
                if (op_type != Operation.WindowFocusChange.ToString()) {
                    op_window = op["top_window"]["process_name"].ToString();
                }


                JObject param = op["param"] as JObject;
                if (param.ContainsKey("text")) {
                    op_text = param["text"].ToString();
                }
                if (param.ContainsKey("element")) {
                    JArray elements = param["element"] as JArray;


                    
                    foreach (JObject element in elements) {

                        List<Dictionary<string, string>> siblings = new List<Dictionary<string, string>>();
                        if (element["list"]["siblings"] != null) {
                            foreach (JObject sibling in element["list"]["siblings"]) {
                                Dictionary<string, string> sibling_dict = new Dictionary<string, string>() {
                                { "type", sibling["type"].ToString() },
                                { "name", sibling["name"].ToString() },
                                { "text", sibling["text"].ToString() },
                                { "description", sibling["description"].ToString() },
                            };
                                siblings.Add(sibling_dict);
                            }
                        }


                        Dictionary<string, object> element_dict = new Dictionary<string, object>() {
                            { "type",  element["type"].ToString() },
                            { "name", element["name"].ToString() },
                            { "text", element["text"].ToString() },
                            { "description",  element["description"].ToString() },
                            { "siblings", siblings },
                        };

                        op_elements.Add(element_dict);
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
                        { "task_type", "iterable" },
                    };
                    links.Add(link);
                }
            }


            string nodesJson = Newtonsoft.Json.JsonConvert.SerializeObject(nodes);
            string linksJson = Newtonsoft.Json.JsonConvert.SerializeObject(links);

            string htmlFilePath = Path.Combine(Utils.res_dir, "Form_Graph.htm");
            string htmlFileUrl = new Uri(htmlFilePath).AbsoluteUri;

            string html = File.ReadAllText(htmlFilePath);
            html = html.Replace("/*NODES*/", nodesJson);
            html = html.Replace("/*LINKS*/", linksJson);
            html = html.Replace("/*TASKNAME*/", task_name);
            html = html.Replace("/*TASKTYPE*/", graph_type);

            BrowserSettings settings = new BrowserSettings {
                DefaultEncoding = "utf-8"
            };
            chromiumWebBrowser1.BrowserSettings = settings;
            chromiumWebBrowser1.LoadHtml(html);
            //chromiumWebBrowser1.Load(htmlFileUrl);


        }
    }
}
