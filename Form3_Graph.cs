using System;
using System.Collections;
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
using System.Threading;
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
using UIAutomationClient;
using System.Drawing.Imaging;
using Image = System.Drawing.Image;
using Newtonsoft.Json;
using CefSharp.DevTools.IndexedDB;

namespace WinEvents {


    [System.Security.Permissions.PermissionSet(System.Security.Permissions.SecurityAction.Demand, Name = "FullTrust")]
    [System.Runtime.InteropServices.ComVisibleAttribute(true)]

    public partial class Form3_Graph : Form {

        public string _data_filename = "";
        public string _graph_filename = "";
        public string _goal_filename = "";
        public string _log_file = "";

        private Form6_SelectElement select_element_form;
        GlobalHook select_hook = null;
        public Form3_Graph() {
            InitializeComponent();

            this.WindowState = FormWindowState.Maximized;

            chromiumWebBrowser1.Dock = DockStyle.Fill;
            chromiumWebBrowser1.JavascriptMessageReceived += OnBrowserJavascriptMessageReceived;

            select_hook = new GlobalHook();
            select_hook.OnMouseActivity += new MyMouseEventHandler(hook_OnMouseActivity);
        }

        // 记录用户点击的元素信息 win
        private JObject left_click(MouseEventArgs e) {
            JObject event_object = new JObject();

            char[] separators = { '\\', '/' };
            string[] paths = _data_filename.Split(separators);
            string task_token = paths[paths.Length - 2];
            string cap_path = UITree.capture_screen(task_token);
            event_object.Add("cap_path", cap_path);

            JObject element_fromcursor = new JObject();
            UIController.getElementInfoFromCursor(e.X, e.Y, element_fromcursor);
            event_object.Add("element", element_fromcursor);
            
            IUIAutomationElement top_window_element = null;
            JObject top_window_info = UIController.get_top_window(ref top_window_element);
            event_object.Add("top_window", top_window_info);

            List<JObject> ui_list = new List<JObject>();
            var element_arr = UIController.cache_uitree();
            UIController.record_uitree_run(element_arr, ui_list);
            if (ui_list.Count > 0) {
                event_object.Add("uitree", ui_list[0]["uitree"]);
            } else {
                event_object.Add("uitree", null);
            }
            UIController.highlight(element_fromcursor);

            return event_object;
        }


        void hook_OnMouseActivity(object sender, MouseEventArgs e, int timestamp) {
            if (e.Button != MouseButtons.None) { /// 点击/滚轮（非移动事件）
                if (UIController.get_process() == "chrome") {
                    return;
                }

                if (e.Button == MouseButtons.Left & e.Clicks == 1) { /// 左键按下
                    try {
                        JObject event_obj = left_click(e);

                        // 显示全局按钮窗口
                        this.Invoke((MethodInvoker)(() =>
                        {
                            select_element_form.event_object = event_obj;
                            select_element_form.Show();
                            Point buttonsLocation = new Point(e.X + 10, e.Y); // 可以根据需要调整偏移量
                            select_element_form.Location = buttonsLocation;
                            select_element_form.TopMost = true;
                            
                        }));
                        

                    } catch (Exception x) { MessageBox.Show("mouse left click error: " + x.ToString()); }

                }
            }
        }

        // 记录用户点击的元素信息 chrome
        public void on_chrome_element_clicked(JObject chrome_event) {
            // 需要cap_path, element, top_window, uitree

            string cap_path = "";
            // 保存截图
            if (chrome_event.ContainsKey("capture")) {
                char[] separators = { '\\', '/' };
                string[] paths = _data_filename.Split(separators);
                string task_token = paths[paths.Length - 2];

                string base64 = chrome_event["capture"].ToString();
                base64 = base64.Substring(base64.IndexOf(',') + 1);
                byte[] byteBuffer = Convert.FromBase64String(base64);
                MemoryStream memoryStream = new MemoryStream(byteBuffer);
                memoryStream.Position = 0;
                using (Bitmap image = (Bitmap)Bitmap.FromStream(memoryStream)) { //image =  Global.Base64StringToBitmap(base64)
                    cap_path = Path.Combine(Utils.log_dir, task_token, Utils.screenshot_prefix + task_token + "_" + Guid.NewGuid() + Utils.screenshot_suffix);
                    image.Save(cap_path);
                }
                memoryStream.Close();
                memoryStream = null;
                byteBuffer = null;
            }

            JObject top_window = new JObject {
                { "process_name", "Chrome" }
            };
            if (chrome_event.ContainsKey("top_tab")) {
                top_window.Add("top_tab", chrome_event["top_tab"]);
            }


            JObject event_obj = new JObject() {
                { "cap_path", cap_path },
                { "uitree", chrome_event["uitree"] },
                { "top_window", top_window },
                { "element", chrome_event["element"] },
            };

            // 计算浏览器坐标的offset
            int offset_x = 0, offset_y = 0;
            if (chrome_event.ContainsKey("relative_x") && chrome_event.ContainsKey("relative_y")) {
                offset_x = Cursor.Position.X - int.Parse(chrome_event["relative_x"].ToString());
                offset_y = Cursor.Position.Y - int.Parse(chrome_event["relative_y"].ToString());
            }

            // highlight
            UIController.highlight(chrome_event["element"] as JObject, offset_x: offset_x, offset_y: offset_y);

            // 显示全局按钮窗口
            this.Invoke((MethodInvoker)(() => {
                select_element_form.event_object = event_obj;
                select_element_form.Show();
                Point buttonsLocation = new Point(Cursor.Position.X + 10, Cursor.Position.Y); // 可以根据需要调整偏移量
                select_element_form.Location = buttonsLocation;
                select_element_form.TopMost = true;

            }));
        }


        private async void OnBrowserJavascriptMessageReceived(object sender, JavascriptMessageReceivedEventArgs e) {
            var res_json = (string)e.Message;
            JObject res = JObject.Parse(res_json);
            //Console.WriteLine(res);

            string cmd = res["cmd"].ToString();
            if (cmd == "Save") {
                string task_name = res["task_name"].ToString();
                string task_type = res["task_type"].ToString();
                string graph = res["graph"].ToString();
                JObject gojsModel = JObject.Parse(graph);
                if (res.ContainsKey("feedback")) {
                    string feedback = res["feedback"].ToString();
                    //Utils.append_file(_log_file, $"graph generated: {feedback}");
                }
                
                // 从用户反馈后的model里更新依赖关系和其它信息
                if (update_task(gojsModel, task_type)) {
                    // 保存到数据库，只保存log的目录路径
                    //Console.WriteLine(_data_filename);
                    char[] separators = { '\\', '/' };
                    string[] paths = _data_filename.Split(separators);
                    string task_path = paths[paths.Length - 2];
                    if (TaskRepository.AddTask(task_name, task_path)) {
                        MessageBox.Show("任务保存成功！", "提示");
                        //Close_Form(DialogResult.No);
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
                if (res.ContainsKey("feedback")) {
                    string feedback = res["feedback"].ToString();
                    //Utils.append_file(_log_file, $"graph generated: {feedback}");
                }

                if (update_task(gojsModel, task_type)) {

                    char[] separators = { '\\', '/' };
                    string[] paths = _data_filename.Split(separators);
                    string task_path = paths[paths.Length - 2];
                    if (TaskRepository.AddTask(task_name, task_path)) {
                        //MessageBox.Show("任务保存成功！", "提示");
                        Close_Form(DialogResult.OK);
                    } else {
                        MessageBox.Show("任务保存失败，请检查任务是否重名", "提示");
                    }

                    
                } else {
                    MessageBox.Show("任务保存失败，请检查任务参数设置", "提示");
                }
                
            } else if (cmd == "RunGPT") {
                string task_name = res["task_name"].ToString();
                string task_goal = res["task_goal"].ToString();
                string task_type = res["task_type"].ToString();
                string graph = res["graph"].ToString();
                JObject gojsModel = JObject.Parse(graph);
                if (res.ContainsKey("feedback")) {
                    string feedback = res["feedback"].ToString();
                    //Utils.append_file(_log_file, $"graph generated: {feedback}");
                }

                File.WriteAllText(_goal_filename, task_goal);

                if (update_task(gojsModel, task_type, only_nodes: true, command: task_goal)) {

                    char[] separators = { '\\', '/' };
                    string[] paths = _data_filename.Split(separators);
                    string task_path = paths[paths.Length - 2];
                    if (TaskRepository.AddTask(task_name, task_path)) {
                        //MessageBox.Show("任务保存成功！", "提示");
                        Close_Form(DialogResult.Retry);
                    } else {
                        MessageBox.Show("任务保存失败，请检查任务是否重名", "提示");
                    }


                } else {
                    MessageBox.Show("任务保存失败，请检查任务参数设置", "提示");
                }

            } else if (cmd == "EditIter") {
                string data = res["data"].ToString();
                string node_key = res["node_key"].ToString();
                JArray data_json = JArray.Parse(data);

                // 补丁：处理每个element的description字段
                foreach (JObject element in data_json) {
                    if (element.ContainsKey("description")) {
                        element["description"] = JObject.Parse(element["description"].ToString());
                    }
                }

                Form5_EditIter edit_iter = null;
                // 创建和显示 Form5 必须在 UI 线程上进行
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

            } else if (cmd == "SelectElement") {
                // 用户选择Element参数（目前只支持一个element的选择）
                string node_key = res["node_key"].ToString();

                this.Invoke((MethodInvoker)(async () => {
                    if (select_element_form != null) select_element_form.Dispose();
                    select_element_form = new Form6_SelectElement();
                    // 开hook
                    bool r = select_hook.Start();
                    if (r) {
                        /*
                        Form floatingForm = new Form();
                        floatingForm.FormBorderStyle = FormBorderStyle.None;
                        floatingForm.StartPosition = FormStartPosition.Manual;
                        floatingForm.BackColor = Color.White;
                        floatingForm.ShowInTaskbar = false;
                        floatingForm.Size = new Size(32, 32); // 设置悬浮图标的大小
                        /*
                        // 创建PictureBox控件用于显示图标
                        iconPictureBox = new PictureBox();
                        iconPictureBox.Image = Properties.Resources.your_icon; // 将你的图标资源文件添加到项目中
                        iconPictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
                        iconPictureBox.Dock = DockStyle.Fill;
                        floatingForm.Controls.Add(iconPictureBox);
                        */
                        // 将悬浮窗体定位到鼠标当前位置
                        /*
                        Point mousePos = Cursor.Position;
                        floatingForm.Location = new Point(mousePos.X - floatingForm.Width / 2, mousePos.Y - floatingForm.Height / 2);
                        // 显示悬浮窗体
                        floatingForm.Show();
                        */

                        IntPtr customCursor = LoadCursorFromFile(Path.Combine(Utils.res_dir, "selectcursor.cur"));
                        SetSystemCursor(customCursor, 32512);
                        SetSystemCursor(Cursors.Arrow.Handle, 32512);

                        if (Utils.extension != null) {
                            Utils.selecting = true;
                            Utils.extension.start_chrome();
                            
                        }
                        Utils.waiting_cnt += 1;
                        await Utils.semaphore.WaitAsync();
                        // 用户在Form6选择确认或取消后关闭hook
                        select_hook.Stop();

                        SystemParametersInfo(SPI.SPI_SETCURSORS, 0, IntPtr.Zero, SPIF.None);
                        DestroyCursor(customCursor);
                        if (Utils.extension != null) {
                            Utils.selecting = false;
                            Utils.extension.stop_chrome();
                        }
                        //floatingForm.Close();

                        if (select_element_form.result == "OK") {
                            Console.WriteLine("ok element get");
                            Console.Out.Flush();

                            JObject event_obj = select_element_form.event_object;

                            // top_window
                            JObject top_window = new JObject();
                            JObject top_window_info = event_obj["top_window"] as JObject;
                            if (top_window_info.ContainsKey("process_name")) {
                                top_window.Add("process_name", top_window_info["process_name"]);
                            } else {
                                top_window.Add("process_name", "");
                            }
                            if (top_window_info.ContainsKey("title")) {
                                top_window.Add("title", top_window_info["title"]);
                            } else {
                                top_window.Add("title", "");
                            }
                            if (top_window_info.ContainsKey("top_tab")) {
                                top_window.Add("top_tab", top_window_info["top_tab"]);
                            }

                            Dictionary<string, object> top_window_dict = top_window.ToObject<Dictionary<string, object>>();
                            string top_window_string = Newtonsoft.Json.JsonConvert.SerializeObject(top_window_dict);

                            // elements
                            JObject element = event_obj["element"] as JObject;
                            JObject uitree = event_obj["uitree"] as JObject;
                            string cap_path = event_obj["cap_path"].ToString();
                            ElementTree element_tree = UIExtractor.ui2tree(uitree, top_window["process_name"].ToString());
                            JObject element_full = UIExtractor.element_info(element, element_tree, cap_path);

                            JArray selected_elements = new JArray() { element_full };
                            List<Dictionary<string, object>> elements = selected_elements.ToObject<List<Dictionary<string, object>>>();
                            string elements_string = Newtonsoft.Json.JsonConvert.SerializeObject(elements);


                            string script = $"select_element({elements_string}, {top_window_string}, {node_key});";
                            chromiumWebBrowser1.ExecuteScriptAsync(script);

                        } else {
                            Console.WriteLine("cancel element selection");
                            Console.Out.Flush();
                            string script = $"cancel_select({node_key});";
                            chromiumWebBrowser1.ExecuteScriptAsync(script);
                        }

                        this.TopMost = true;
                        this.Refresh(); // 刷新窗口，以确保外观更新
                        this.TopMost = false;


                    } else {
                        Console.WriteLine("安装钩子失败");
                        Console.Out.Flush();
                    }
                }));
            } else if (cmd == "StopSelect") {
                Console.WriteLine("semaphore released from StopSelect");
                Console.Out.Flush();
                Utils.semaphore.Release();
                Utils.waiting_cnt -= 1;
            } else if (cmd == "print") {
                Console.WriteLine(res["data"]);
                Console.Out.Flush();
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



        public bool update_task(JObject jsmodel, string task_type, bool only_nodes = false, string command = "") {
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
            JArray new_operations = new JArray();
            string iter = "";

            foreach (JObject node in nodes) {
                int index = node.Value<int>("key");
                JObject new_operation = null;
                foreach (JObject op in operations) {
                    if (op.ContainsKey("index") && op["index"].ToString() == index.ToString()) {
                        new_operation = op;
                        break;
                    }
                }

                if (new_operation == null && index > 0) new_operation = operations[index - 1] as JObject;

                if (index > 0 && new_operation != null) {
                    // 更新standard_type
                    string standard_type = node.Value<string>("standard");
                    new_operation["standard"] = standard_type;

                    // 更新param_type
                    string param_type = node.Value<string>("param_type");
                    new_operation["param_type"] = param_type;

                    if (param_type == "iter") {
                        iter += $"op {index}, ";
                    }

                    // 更新slot value
                    string slot_text = node.Value<string>("slot_text");
                    if (slot_text != "" && param_type == "slot") {
                        if (!new_operation.ContainsKey("slot_value")) {
                            new_operation["slot_value"] = new JObject();
                        }
                        new_operation["slot_value"]["text"] = slot_text;
                    }
                    // 更新slot elements
                    JArray slot_elements = node["slot_element"] as JArray;
                    if (slot_elements != null && param_type == "slot") {
                        if (!new_operation.ContainsKey("slot_value")) {
                            new_operation["slot_value"] = new JObject();
                        }
                        new_operation["slot_value"]["element"] = slot_elements;
                    }
                    JObject slot_top_window = node["slot_top_window"] as JObject;
                    if (slot_top_window != null && param_type == "slot") {
                        if (!new_operation.ContainsKey("slot_value")) {
                            new_operation["slot_value"] = new JObject();
                        }
                        new_operation["slot_value"]["top_window"] = slot_top_window;
                    }

                    // 更新列表信息
                    JArray elements_modified = node.Value<JArray>("element");
                    for (int i = 0; i < elements_modified.Count; i++) {
                        JObject list_modified = elements_modified[i].Value<JObject>("list");
                        new_operation["param"]["element"][i]["list"] = list_modified;
                    }

                    new_operations.Add(new_operation);
                }


            }

            if (_log_file != "") {
                //Utils.append_file(_log_file, $"用户修改后的：\ntask_type:{task_type}\nrestoredDependencies:{restoredDependencies}\nrestoredDependencies_iterable:{restoredDependencies_iterable}");


                if (only_nodes) {
                    Utils.append_file(_log_file, $"[{Utils.GenerateCustomTimestamp()}] Modification - Command: {command}");
                    Utils.append_file(_log_file, $"[{Utils.GenerateCustomTimestamp()}] Modification - Iter: {iter}");
                } else {

                    JArray new_dependencies = new JArray();
                    if (task_type == "normal") {
                        new_dependencies = restoredDependencies;
                    } else {
                        new_dependencies = restoredDependencies_iterable;
                    }

                    string dep_str = "";
                    foreach (JToken dependency in new_dependencies) {
                        if (dependency["type"].ToString() == "Element" || dependency["type"].ToString() == "Text") {
                            dep_str += DependencyExtractor.Dependency2str(dependency as JObject) + "\n";
                        }
                    }

                    Utils.append_file(_log_file, $"[{Utils.GenerateCustomTimestamp()}] Modification - Dependency: \n{dep_str}");
                    Utils.append_file(_log_file, $"[{Utils.GenerateCustomTimestamp()}] Modification - Task Type: {task_type}");
                    Utils.append_file(_log_file, $"[{Utils.GenerateCustomTimestamp()}] Modification - Iter: {iter}");
                }
            }

            


            if (only_nodes) {
                JObject graph = Utils.read_json(_graph_filename) as JObject;
                graph["operations"] = new_operations;
                graph["type"] = task_type;
                Utils.write_json(_graph_filename, graph);
                Utils.write_json(_data_filename, new_operations);
                return true;
            }


            // 用户反馈
            if (Utils.do_prompt_reflection) {
                string user_feedback = "";
                //判断用户增加/修改了哪些依赖关系,并组装用户反馈(user_feedback)
                JArray old_dependencies = null;
                JArray new_dependencies = null;

                if (task_type == "normal") {
                    old_dependencies = (Utils.read_json(_graph_filename) as JObject)["dependencies"] as JArray;
                    new_dependencies = restoredDependencies;
                } else {
                    old_dependencies = (Utils.read_json(_graph_filename) as JObject)["dependencies_iterable"] as JArray;
                    new_dependencies = restoredDependencies_iterable;
                }

                JArray added_dependencies = GetAddedDependency(old_dependencies, new_dependencies, ref user_feedback);
                JArray modified_dependencies = GetModifiedDependency(old_dependencies, new_dependencies, ref user_feedback);
                Trace.WriteLine("Add Dependency!" + added_dependencies.ToString());
                Trace.WriteLine("Modify Dependency!" + modified_dependencies.ToString());
                Trace.WriteLine("user_feedback:" + user_feedback);
                // 反思模块
                if ((added_dependencies == null || added_dependencies.Count == 0) && (modified_dependencies == null || modified_dependencies.Count == 0))
                    Trace.WriteLine("用户没有修改，不用进行反思");
                else
                    ExecuteReflection(added_dependencies, modified_dependencies, user_feedback, 1);
            } else {
                Console.WriteLine("updating task 未开启反思开关");
                Console.Out.Flush();
            }
            if (TaskGraph.check_task(new_operations, restoredDependencies, restoredDependencies_iterable, task_type)) {
                Utils.write_json(_graph_filename, TaskGraph.build_graph(new_operations, restoredDependencies, restoredDependencies_iterable, task_type));
                return true;
            }else {
                return false;
            }
        }

        public void ExecuteReflection(JArray added_dependencies, JArray modified_dependencies, string user_feedback, int times_of_try)
        {
            Trace.WriteLine("【反思模块】");
            // 如果没有增加/修改，不进行反思
            if(added_dependencies == null && modified_dependencies == null)
                return;
            // 反思prompt的组装和预处理
            string reflectPromptFilePath = Path.Combine(Utils.res_dir, "prompt_reflection.json");
            JArray reflectPromptMessages = (JArray)Utils.read_json(reflectPromptFilePath);
            string user_message = "The Analysis Task:";
            //加入进化最新版的prompt
            String promptFilePath1 = Path.Combine(Utils.res_dir, "prompt1_evolved.json");
            JArray prompt_messages = (JArray)Utils.read_json(promptFilePath1);
            if(prompt_messages != null && prompt_messages[0] != null && prompt_messages[0]["content"] != null)
            {
                String task_instruction = prompt_messages[0]["content"].ToString();
                task_instruction = task_instruction.Replace("\n", "\\n");
                user_message += "\\n";
                user_message += task_instruction;
            }
            else
            {
                Trace.WriteLine("error:读取prompt1_evolved.json失败，没有找到 prompt_messages[0][\"content\"]！");
                return;
            }
            //加入特定任务的input
            user_message += "\\nInput:\\n";
            JArray data_arr = (JArray)Utils.read_json(_data_filename);
            string indexed_inputs = DependencyExtractor.IndexedInputs(data_arr);
            indexed_inputs = indexed_inputs.Replace("\n", "\\n");
            user_message += indexed_inputs.Replace("\"", "\\\"");
            user_message += "\\nOutput:\\n\\n";
            user_message += "The Error in Your Response:\\n";
            foreach (JObject dependency in added_dependencies){
                int output_index = (int)dependency["output"];
                string analyse = Form1_Main.actionInfoCollection.GetActionContent(output_index-1); //注意dependency["output"]从1开始
                if (analyse != null)
                    analyse = analyse.Replace("\n", "\\n");
                else analyse = "";
                user_message += analyse + "\\n";
            }
            foreach (JObject dependency in modified_dependencies){
                int output_index = (int)dependency["output"];
                string analyse = Form1_Main.actionInfoCollection.GetActionContent(output_index-1);
                if (analyse != null)
                    analyse = analyse.Replace("\n", "\\n");
                else analyse = "";
                user_message += analyse + "\\n";
            }
            user_message += "\\nUser's Correction:\\n";
            user_message += user_feedback;
            user_message += "\\nYour Reflection:\\n1.why my previous answer was incorrect:\\n";

            JObject user_prompt_message = new JObject();
            user_prompt_message.Add("role", "user");
            user_prompt_message.Add("content", user_message);
            reflectPromptMessages.Add(user_prompt_message);
            // prompt调用
            Task task = Task.Factory.StartNew(() => {
                string gpt_response = Utils.GPT.call_gpt_4(reflectPromptMessages, 0.5, 0.5);
                // 处理gpt反思结果
                Trace.WriteLine("【gpt_response】" + gpt_response);
                //用于测试 start
                //gpt_response = "4.suggestion(only output the chosen suggestion): \\nA.RULE-DATABASE.modify(4, If it's a select element action, you should only look for the relation between current Element's features with previous action's Text/ Element).content(If it's a select element action, you should always look for the relation between current Element's features with previous action's Text/ Element, even if it's the first time this type of action has occurred).[endA]";
                //用于测试 end
                string gpt_suggestion = "";
                string pattern_suggestion = @"6\.suggestion(\(only output the chosen suggestion\))?[：:](.*)";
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
                    int rule_index = int.Parse(matches_modify_rule[0].Groups[1].Value.Trim());
                    string rule_content_old = matches_modify_rule[0].Groups[2].Value.Trim();
                    string rule_content_new = matches_modify_rule[0].Groups[3].Value.Trim();
                    pattern_success &= PromptEvolvement.modify_rule(rule_index, rule_content_old, rule_content_new);
                }
                MatchCollection matches_add_rule = Regex.Matches(gpt_suggestion, pattern_add_rule);
                if (matches_add_rule.Count > 0)
                {
                    string new_rule = matches_add_rule[0].Groups[1].Value.Trim();
                    pattern_success &= PromptEvolvement.add_rule(new_rule);
                }
                MatchCollection matches_modify_category = Regex.Matches(gpt_suggestion, pattern_modify_category);
                if (matches_modify_category.Count > 0){
                    string main_category_old = matches_modify_category[0].Groups[1].Value.Trim();
                    string sub_category_old = matches_modify_category[0].Groups[2].Value.Trim();
                    string main_category_new = matches_modify_category[0].Groups[3].Value.Trim();
                    string sub_category_new = matches_modify_category[0].Groups[4].Value.Trim();
                    string example1 = matches_modify_category[0].Groups[5].Value.Trim();
                    string example2 = matches_modify_category[0].Groups[6].Value.Trim();
                    pattern_success &= PromptEvolvement.modify_category(main_category_old, sub_category_old, main_category_new, sub_category_new, example1, example2);
                }
                MatchCollection matches_add_category = Regex.Matches(gpt_suggestion, pattern_add_category);
                if (matches_add_category.Count > 0)
                {
                    string main_category = matches_add_category[0].Groups[1].Value.Trim();
                    string sub_category = matches_add_category[0].Groups[2].Value.Trim();
                    string example1 = matches_add_category[0].Groups[3].Value.Trim();
                    string example2 = matches_add_category[0].Groups[4].Value.Trim();
                    pattern_success &= PromptEvolvement.add_category(main_category, sub_category, example1, example2);
                }
                MatchCollection matches_none = Regex.Matches(gpt_suggestion, pattern_none);
                if (matches_none.Count > 0){
                    Trace.WriteLine("【修改E】none");
                    //如果反思出none，最多尝试3次
                    if (times_of_try <= 2)
                        ExecuteReflection(added_dependencies, modified_dependencies, user_feedback, times_of_try + 1);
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

        public void init(string data_filename, string graph_filename, string goal_filename, bool is_llm, string task_name="", string log_file="") {
            _data_filename = data_filename;
            _graph_filename = graph_filename;
            _goal_filename = goal_filename;
            _log_file = log_file;

            JObject graph = Utils.read_json(graph_filename) as JObject;
            
            if (!File.Exists(goal_filename)) {
                using (FileStream fs = File.Create(goal_filename)) {
                    // 使用 using 语句确保文件流在使用后立即关闭
                }
            }
            string task_goal = File.ReadAllText(goal_filename);

            // 初始化原始节点
            string graph_type = graph["type"].ToString();
            JArray op_array = graph["operations"] as JArray;
            string indexed_inputs = DependencyExtractor.IndexedInputs(op_array);
            Console.WriteLine(indexed_inputs);
            Console.WriteLine(graph_type);
            Console.WriteLine("");
            Console.Out.Flush();

            JArray nodes = new JArray();
            List<Dictionary<string, string>> links = new List<Dictionary<string, string>>();


            // 所有任务都加一个Counter
            bool is_iter = graph_type == "iter";
            var node_counter = new JObject() {
                { "key", "0" },
                { "category", "Counter" },
                { "type", "Counter" },
                { "param_type", "" },
                { "element", new JArray() },
                { "text", "" },
                { "window", "" },
                { "visible", is_iter }
            };
            nodes.Add(node_counter);

            for (int i = 0; i < op_array.Count; i++) {
                JObject op = op_array[i] as JObject;
                int index = i + 1;
                if (op.ContainsKey("index")) {
                    index = int.Parse(op["index"].ToString());
                }

                string op_type = op.Value<string>("type");
                string standard_type = op.Value<string>("standard");
                string param_type = op.Value<string>("param_type");
                string iterable = op.Value<string>("iterable");

                // top_window
                JObject top_window = null;
                if (op.ContainsKey("top_window")) {
                    top_window = (op["top_window"] as JObject);
                }

                // param
                string op_text = "";
                string op_window = "";
                JArray op_elements = new JArray();
                string op_img_base64 = "";
                string op_url = "";
                string op_key = "";
                
                JObject param = op["param"] as JObject;
                if (param.ContainsKey("text")) {
                    op_text = param["text"].ToString();
                }
                if (param.ContainsKey("element")) {
                    JArray elements = param["element"] as JArray;


                    foreach (JObject element in elements) {
                        JObject list = element["list"] as JObject;

                        JObject element_dict = new JObject() {
                            { "type",  element["type"].ToString() },
                            { "name", element["name"].ToString() },
                            { "text", element["text"].ToString() },
                            { "description",  element["description"].ToString() },
                            { "list", list },
                        };

                        op_elements.Add(element_dict);

                        if (element["img_path"].ToString() != "") {
                            string filepath = element["img_path"].ToString();
                            filepath = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(filepath)), task_name, Path.GetFileName(filepath));

                            if (File.Exists(filepath)) {

                                float left = element["left"].Value<float>();
                                float top = element["top"].Value<float>();
                                float right = element["right"].Value<float>();
                                float bottom = element["bottom"].Value<float>();
                                int left_margin = 50;
                                int top_margin = 30;

                                using (Image originalImage = Image.FromFile(filepath)) {
                                    int cutWidth = (int)(right - left) + 2 * left_margin;
                                    int cutHeight = (int)(bottom - top) + 2 * top_margin;
                                    Point pos = new Point((int)Math.Max(left - left_margin, 0), (int)Math.Max(top - top_margin, 0));

                                    // 裁剪图片
                                    Image croppedImage = ImageRecognition.cutImage(originalImage, pos, cutWidth, cutHeight);

                                    // 将裁剪后的图片转换为Base64
                                    using (MemoryStream ms = new MemoryStream()) {
                                        croppedImage.Save(ms, ImageFormat.Jpeg);
                                        op_img_base64 = Convert.ToBase64String(ms.ToArray());
                                    }
                                }
                            }

                        }
                    }
                }
                if (param.ContainsKey("window")) {
                    op_window = DependencyExtractor.Window2Text(param["window"] as JObject);
                }
                if (param.ContainsKey("keydata")) {
                    op_key = param["keydata"].ToString();
                }
                if (param.ContainsKey("url")) {
                    op_url = param["url"].ToString();
                }

                // slot value
                string slot_text = "";
                JArray slot_elements = null;
                JObject slot_top_window = null;

                if (op.ContainsKey("slot_value")) {
                    JObject slot_value = op["slot_value"] as JObject;
                    if (slot_value.ContainsKey("text")) {
                        slot_text = slot_value["text"].ToString();
                    }
                    if (slot_value.ContainsKey("element")) {
                        JArray elements = slot_value["element"] as JArray;
                        slot_elements = elements;
                    }
                    if (slot_value.ContainsKey("top_window")) {
                        slot_top_window = (slot_value["top_window"] as JObject);
                    }
                }


                var node = new JObject() {
                    { "key", index.ToString() },
                    { "type", op_type },
                    { "standard", standard_type },
                    { "param_type", param_type },
                    { "iterable", iterable },
                    { "element", op_elements },
                    { "text", op_text },
                    { "window", op_window },
                    { "url", op_url },
                    { "keydata", op_key },
                    { "top_window", top_window },
                    { "slot_text", slot_text },
                    { "slot_element", slot_elements },
                    { "slot_top_window", slot_top_window },
                    { "img", $"data:image/jpeg;base64,{op_img_base64}" },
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
                if (!is_iter) {
                    if (type == "Text" || type == "Element") {
                        string input = String.Join(", ", inputs);
                        Console.WriteLine($"{output}={className}<{additional}>({input})");
                    }
                    Console.Out.Flush();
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
                if (is_iter) {
                    if (type == "Text" || type == "Element") {
                        string input = String.Join(", ", inputs);
                        Console.WriteLine($"{output}={className}<{additional}>({input})");
                    }
                    Console.Out.Flush();
                }
            }


            if (is_llm) {
                links.Clear();
            }
            
            string linksJson = JsonConvert.SerializeObject(links);

            string nodesJson = nodes.ToString();//JsonConvert.SerializeObject(nodes);
            byte[] nodesJsonBytes = Encoding.UTF8.GetBytes(nodesJson);
            string base64NodesJson = Convert.ToBase64String(nodesJsonBytes);


            string htmlFilePath = "WinEvents.Form3_Graph.htm";//Path.Combine(Utils.res_dir, "Form_Graph.htm");
            //string htmlFileUrl = new Uri(htmlFilePath).AbsoluteUri;

            string html = Utils.GetEmbeddedResource(htmlFilePath);//File.ReadAllText(htmlFilePath);
            html = html.Replace("/*NODES*/", base64NodesJson);
            html = html.Replace("/*LINKS*/", linksJson);
            html = html.Replace("/*TASKNAME*/", task_name);
            html = html.Replace("/*TASKTYPE*/", graph_type);
            html = html.Replace("/*TASKGOAL*/", task_goal);
            html = html.Replace("/*ISLLM*/", is_llm.ToString());
            Console.WriteLine(is_llm.ToString());

            BrowserSettings settings = new BrowserSettings {
                DefaultEncoding = "utf-8"
            };
            //if (html.Length >= 2097152) {
            //    MessageBox.Show("任务数据过长!");
            //} else {

                // 创建临时文件路径
                string tempFilePath = Path.Combine(Path.GetTempPath(), "temp_task.html");

                // 将 HTML 写入临时文件
                File.WriteAllText(tempFilePath, html);

                // 使用文件 URL 加载 HTML
                string fileUrl = "file:///" + tempFilePath.Replace("\\", "/");

                chromiumWebBrowser1.BrowserSettings = settings;
                //chromiumWebBrowser1.LoadHtml(html, base64Encode: true);
                chromiumWebBrowser1.Load(fileUrl);

            //}

        }



        // ======== dll ========

        [DllImport("user32.dll")]
        static extern IntPtr LoadCursorFromFile(string lpFileName);
        [DllImport("user32.dll")]
        static extern bool SetSystemCursor(IntPtr hcur, uint id);
        [DllImport("user32.dll")]
        static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);
        [DllImport("user32.dll")]
        public static extern bool DestroyCursor(IntPtr hCursor);
        public enum SPI : uint {
            SPI_SETCURSORS = 0x0057,
        }
        [Flags]
        public enum SPIF {
            None = 0x00,
        }
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SystemParametersInfo(SPI uiAction, uint uiParam, IntPtr pvParam, SPIF fWinIni);

    }
}
