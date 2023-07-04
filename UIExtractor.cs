using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using System.Text.RegularExpressions;
using static WinEvents.UIExtractor;

namespace WinEvents {
    public class UIExtractor {

        public List<JObject> op_list = null;
        public readonly List<JObject> ui_list = null;
        JsonWriter data_json = null;
        StreamWriter data_sw = null;
        List<JObject> data_list = null;


        public class TreeNode {
            public string id = "-1";

            public string type = "";
            public string name = "";
            public string text = "";
            public JObject description = null;

            public float top = -1;
            public float bottom = -1;
            public float left = -1;
            public float right = -1;

            public string img_path = "";

            public JObject origin_info = null;
            public JObject list = new JObject();

            public List<TreeNode> children = new List<TreeNode>();
            public TreeNode parent = null;

            public TreeNode prevSibling() {
                if (parent == null) return null;
                int index = parent.children.IndexOf(this) - 1;
                if (index < 0 || index >= parent.children.Count) return null;
                return parent.children[index];
            }

            public TreeNode nextSibling() {
                if (parent == null) return null;
                int index = parent.children.IndexOf(this) + 1;
                if (index < 0 || index >= parent.children.Count) return null;
                return parent.children[index];
            }

            public void print() {
                Console.WriteLine("<" + this.type 
                    + " id=\"" + this.id
                    + "\" name=\"" + this.name
                    + "\" info=\"" + this.description
                    + "\" text=\"" + this.text
                    + "\" left=\"" + this.left
                    + "\" right=\"" + this.right
                    + "\" top=\"" + this.top
                    + "\" bottom=\"" + this.bottom
                    + "\"/>");
            }

            public JObject json_object() {
                JObject element = new JObject {
                    { "id", this.id },
                    { "type", this.type },
                    { "name", this.name },
                    { "text", this.text },
                    { "description", this.description },
                    { "img_path", this.img_path },
                    { "left", this.left },
                    { "right", this.right },
                    { "top", this.top },
                    { "bottom", this.bottom },
                    { "origin_info", this.origin_info },
                    { "list", this.list },
                };

                return element;
            }

        }

        public class ElementTree {
            public TreeNode root = null;
            public TreeNode root_textonly = null;
            public List<TreeNode> elements = null;
            public JObject ui_raw = null;

            public ElementTree (TreeNode root, List<TreeNode> elements, JObject ui_raw, TreeNode root_textonly) {
                this.root = root;
                this.elements = elements;
                this.ui_raw = ui_raw;
                this.root_textonly = root_textonly;
            }

            public void print() {
                print_tree_traverse(root);
            }

            public void print_textonly() {
                print_tree_traverse(root_textonly);
            }

            private void print_tree_traverse(TreeNode node, int depth = 0) {

                if (node == null)
                    return;


                for (int i = 0; i < depth; i++) { Console.Write("\t"); }
                node.print();

                //if (node.children.Count > 0) { Console.WriteLine(); }


                foreach (TreeNode child in node.children) {
                    print_tree_traverse(child, depth + 1);
                }

                /*
                if (node.children.Count > 0)
                    for (int i = 0; i < depth; i++) { Console.Write("\t"); }

                Console.WriteLine("</" + node.type + ">");
                */
            }
        }

        


        // 外部调用
        public UIExtractor(string _op_file_path, string _ui_file_path, string _data_file_path) {
            
            data_list = new List<JObject>();

            // from op path to op list
            JArray op_arr = (JArray)Utils.read_json(_op_file_path);
            List<JObject> op_list = new List<JObject>();
            foreach (JObject op in op_arr) {
                op_list.Add(op);
            }

            // from ui path to ui list
            JArray ui_arr = (JArray)Utils.read_json(_ui_file_path);
            var ui_dict = LoopTask.build_uitree_dict(ui_arr);

            // 遍历op
            int tail = 0;
            while (tail < op_list.Count) {
                JObject op = op_list[tail];
                JObject data = new JObject();
                //Console.WriteLine("\r================== " + tail.ToString() + "/" + op_list.Count + " " + op["type"].ToString());

                // 找到下一个op对应的top_window
                JObject op_next = op_list[tail];
                if (tail < op_list.Count - 1) {
                    op_next = op_list[tail + 1];
                }
                if (op_next["type"].ToString() == Operation.WindowFocusChange.ToString()
                    || op["type"].ToString() == Operation.WindowFocusChange.ToString()
                    || op["top_window"]["process_name"].ToString() == "Chrome") {
                    op_next = op_list[tail];
                }
                JObject next_top_window = op_next["top_window"] as JObject;
                string top_window_process = "";
                if (next_top_window != null) {
                    top_window_process = next_top_window["process_name"].ToString();
                }

                // 找到上个op的event_index，从这里开始找ui
                JObject op_last = op_list[tail];
                if (tail > 0) {
                    op_last = op_list[tail - 1];
                }
                int last_event_index = op_last.Value<int>("event_index");

                // 找到op对应的ui
                JObject ui = get_uitree(last_event_index, next_top_window, ui_dict);
                //Console.WriteLine(op_next["top_window"]["process_name"]);
                //Console.WriteLine(ui["event_index"]);


                // 找到op对应的图片
                int event_index = op.Value<int>("event_index");
                string cap_path = _op_file_path.Replace("_op.json", "_" + event_index + Utils.screenshot_suffix);
                if (!File.Exists(cap_path)) {
                    cap_path = "";
                }


                JObject param = (JObject)op["param"];

                // 有没有element
                List<JObject> element_list = new List<JObject>();
                if (param != null && param.ContainsKey("element") && param["element"] is JObject) {
                    element_list.Add((JObject)param["element"]);
                }
                if (param != null && param.ContainsKey("element_chrome") && param["element_chrome"] is JObject) {
                    element_list.Add((JObject)param["element_chrome"]);
                } 
                if (param != null && param.ContainsKey("from_element") && param["from_element"] is JObject) {
                    element_list.Add((JObject)param["from_element"]);
                } 
                if (param != null && param.ContainsKey("to_element") && param["to_element"] is JObject) {
                    element_list.Add((JObject)param["to_element"]);
                }

                JArray elements = new JArray();
                // 在ui中定位到element并记录信息；爬取list信息
                
                ElementTree element_tree = ui2tree(ui, top_window_process);
                //element_tree.print();
                foreach (JObject element in element_list) {
                    JObject element_full = element_info(element, element_tree, cap_path);
                    elements.Add(element_full);
                }





                
                data.Add("src", op["src"]);
                data.Add("type", op["type"]);

                // 把next_top_window作为当前top_window
                if (next_top_window != null && next_top_window.ToString() != "") {
                    JObject top_window_new = new JObject();
                    if (next_top_window.ContainsKey("process_name")) {
                        top_window_new.Add("process_name", next_top_window["process_name"]);
                    } else {
                        top_window_new.Add("process_name", "");
                    }

                    if (next_top_window.ContainsKey("title")) {
                        top_window_new.Add("title", next_top_window["title"]);
                    } else {
                        top_window_new.Add("title", "");
                    }
                    data.Add("top_window", top_window_new);
                } else {
                    // windowfocuschange 没有top_window
                }
                


                JObject param_new = new JObject();
                if (elements.HasValues) {
                    param_new["element"] = elements;
                }
                if (param != null && param.ContainsKey("text")) {
                    param_new["text"] = param["text"];
                }

                data.Add("param", param_new);




                data_list.Add(data);
                tail += 1;
            }



            // write
            data_sw = File.CreateText(_data_file_path);
            data_json = new JsonTextWriter(data_sw);
            data_json.Formatting = Formatting.Indented;
            data_json.WriteStartArray();
            for (int i = 0; i < op_list.Count; i++) {
                data_list[i].WriteTo(data_json);
                data_json.Flush();
            }
            data_json.WriteEndArray();
            data_sw.Close();
        }









        // 处理UI为Tree结构，提取所有元素的description
        // 输入：UI；输出：UI中所有元素和信息
        public ElementTree ui2tree(JObject ui_raw, string top_window_process) {
            if (ui_raw == null) return null;

            List<TreeNode> elements = new List<TreeNode>();
            List<TreeNode> elements_textonly = new List<TreeNode>();
            TreeNode root = traverse_ui_tree((JObject)ui_raw, 0, null, elements);
            TreeNode root_textonly = traverse_ui_tree((JObject)ui_raw, 0, null, elements_textonly, text_only:true);
            
            get_info_uitree(elements, top_window_process);

            ElementTree elementTree = new ElementTree(root, elements, ui_raw, root_textonly);
            
            
            //elementTree.print_textonly();
            foreach (var element in elements_textonly) {
                //element.print();
            }
            //Console.WriteLine("\n=========================================");
            return elementTree;
        }

        // 遍历ui_raw原始数据，生成Tree结构
        public TreeNode traverse_ui_tree(JObject node, int depth, JObject parent, List<TreeNode> elements, bool text_only=false) {
            JArray children = null;
            if (node.ContainsKey("children")) {
                children = (JArray)node["children"];
                if (!children.HasValues) {
                    children = null;
                }
            }

            // parse node
            TreeNode element = new TreeNode();
            bool valid = false;
            if (!node.ContainsKey("root_info")) {// win的叶子结点  && children == null

                string name = node["name"].ToString();
                string classname = node["classname"].ToString();
                string autoid = node["autoid"].ToString();
                string type = node["control_type"].ToString();
                string text = node["text"].ToString();
                float left = float.Parse(node["left"].ToString());
                float right = float.Parse(node["right"].ToString());
                float top = float.Parse(node["top"].ToString());
                float bottom = float.Parse(node["bottom"].ToString());
                float size = (right - left) * (bottom - top);
                bool has_pos = left >= 0 && right >= 0 && top >= 0 && bottom >= 0;
                float center_x = (left + right) / 2;
                float center_y = (top + bottom) / 2;


                if (!text_only || (name != "" || text != "")) {
                    //Console.WriteLine(depth + " | " + name + " | " + type + " | " + text);

                    element.id = string.Join("+", (type + name + classname + autoid).Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                    element.id = element.id.Substring(0, Math.Min(element.id.Length, 50));
                    element.type = type;
                    element.text = text;
                    element.name = name;
                    element.left = left;
                    element.right = right;
                    element.top = top;
                    element.bottom = bottom;

                    JObject node_info = new JObject(node);
                    node_info.Remove("children");
                    element.origin_info = node_info;

                    valid = true;

                }



            }

            if (node.ContainsKey("root_info")) { //web的所有结点
                string type = node["root_info"]["nodeName"].ToString();
                string id = "";
                if (((JObject)node["root_info"]).ContainsKey("id")) id = node["root_info"]["id"].ToString();
                string class_ = "";
                if (((JObject)node["root_info"]).ContainsKey("class")) class_ = node["root_info"]["class"].ToString();
                string name = "";
                if (((JObject)node["root_info"]).ContainsKey("name")) name = node["root_info"]["name"].ToString();
                string text = "";
                if (((JObject)node["root_info"]).ContainsKey("text")) text = node["root_info"]["text"].ToString();
                string xpath = node["root_info"]["XPath"].ToString();

                class_ = Regex.Replace(class_, @"\s+", " ");
                name = Regex.Replace(name, @"\s+", " ");
                text = Regex.Replace(text, @"\s+", " ");

                string text_trim = text.Replace("\n", "");
                text_trim = text_trim.Replace("\r", "");
                text_trim = text_trim.Replace(" ", "");
                text_trim = Regex.Replace(text_trim, @"\s+", "");




                float left = float.Parse(node["root_info"]["left"].ToString());
                float right = float.Parse(node["root_info"]["right"].ToString());
                float top = float.Parse(node["root_info"]["top"].ToString());
                float bottom = float.Parse(node["root_info"]["bottom"].ToString());
                float size = (right - left) * (bottom - top);
                bool has_pos = left >= 0 && right >= 0 && top >= 0 && bottom >= 0;
                float center_x = (left + right) / 2;
                float center_y = (top + bottom) / 2;


                // 如果元素的type是input或textarea，但是位置为0，则找到它的父级元素（可以视情况多找几级）
                // 如果父级元素不为0，则将父级元素的bb作为该元素的bb
                // 如果父级元素都是0，则无视该元素，不加入候选集
                // 由此可以得到所有的可视元素
                if ((type == "INPUT" || type == "TEXTAREA") && (int)size == 0 && parent != null) {
                    left = float.Parse(parent["root_info"]["left"].ToString());
                    right = float.Parse(parent["root_info"]["right"].ToString());
                    top = float.Parse(parent["root_info"]["top"].ToString());
                    bottom = float.Parse(parent["root_info"]["bottom"].ToString());
                    size = (right - left) * (bottom - top);
                    has_pos = left >= 0 && right >= 0 && top >= 0 && bottom >= 0;
                    center_x = (left + right) / 2;
                    center_y = (top + bottom) / 2;
                }


                if (!text_only || (size > 0 && has_pos && (text_trim != "" || type == "INPUT" || type == "TEXTAREA"))) {
                    //Console.WriteLine(depth + " | " + type + " | " + name + " | " + text + " | " + xpath);
                    element.id = string.Join("+", xpath.Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                    element.id = element.id.Substring(0, Math.Min(element.id.Length, 50));
                    element.type = type;
                    element.text = text;
                    element.name = name;
                    element.left = left;
                    element.right = right;
                    element.top = top;
                    element.bottom = bottom;
                    element.origin_info = (JObject)node["root_info"];

                    valid = true;
                }


            }



            // DFS，删去不符合条件的元素节点，并保留剩下的结构关系
            if (valid) {
                if (elements != null) {
                    elements.Add(element);
                }
                if (children == null) return element;
                foreach (JToken child in children) {
                    TreeNode ret_child = traverse_ui_tree((JObject)child, depth + 1, node, elements, text_only);
                    if (ret_child != null) {
                        element.children.Add(ret_child);
                    }
                }
            } else {
                element = null;
                if (children == null) return element;
                foreach (JToken child in children) {
                    JObject child_node = (JObject)child;
                    var ret_child = traverse_ui_tree(child_node, depth + 1, node, elements, text_only);
                    if (ret_child != null) {
                        if (element == null) {
                            element = new TreeNode();
                            element.type = "None";
                        }
                        element.children.Add(ret_child);
                    }
                }
            }


            // 删去多余的空枝干节点，保留最简单的结构关系
            if (element != null && element.children.Count == 1
                    && element.children.First<TreeNode>().type == "None") {
                element.children = element.children.First<TreeNode>().children;

            }

            // 添加parent节点信息
            if (element != null) {
                foreach (TreeNode child in element.children) {
                    child.parent = element;
                }
            }


            return element;
        }

        // 对每个元素补充description信息
        private void get_info_uitree(List<TreeNode> elements, string top_window_process) {
            foreach (TreeNode element in elements) {
                // 额外补充信息
                JObject description = new JObject();


                // 找邻近文本，包括前后sibling，parent，parent的前后sibling
                JArray text_around = new JArray();
                if (element.prevSibling() != null && element.prevSibling().text != "") {
                    text_around.Add(element.prevSibling().text);
                }
                if (element.nextSibling() != null && element.nextSibling().text != "") {
                    text_around.Add(element.nextSibling().text);
                }
                if (element.parent != null) {
                    if (element.parent.text != "") {
                        text_around.Add(element.parent.text);
                    }
                    if (element.parent.prevSibling() != null && element.parent.prevSibling().text != "") {
                        text_around.Add(element.parent.prevSibling().text);
                    }
                    if (element.parent.nextSibling() != null && element.parent.nextSibling().text != "") {
                        text_around.Add(element.parent.nextSibling().text);
                    }
                }
                // (如果是word/表格，不要相邻文本)
                if (text_around.HasValues && top_window_process != "WINWORD" && top_window_process != "EXCEL") {
                    description["text_around"] = text_around;
                }

                // 内嵌文本，包括所有子节点的text
                JArray text_inside = new JArray();
                if (element.children.Count > 0) {
                    foreach (var child in element.children) {
                        if (child.text != "") {
                            text_inside.Add(child.text);
                        }
                    }
                }
                if (text_inside.HasValues) {
                    description["text_inside"] = text_inside;
                }


                // 如果是表格的内容项，找表头和相邻格子里的信息
                if (element.type == "DataItem") {
                    string grid_name = element.name;
                    string header_name = "";
                    string row_index = "";
                    string column_index = "";
                    Match match = Regex.Match(grid_name, @"([A-Za-z]+)(\d+)");
                    if (match.Success) {
                        column_index = match.Groups[1].Value;
                        row_index = match.Groups[2].Value;
                        if (row_index != "1") {// 如果是表格内容项（不是表头）
                            header_name = column_index + "1";

                            // 找到所有表头、同行内容
                            Dictionary<string, string> headers = new Dictionary<string, string>();
                            Dictionary<string, string> values = new Dictionary<string, string>();
                            foreach (TreeNode element_tmp in elements) {
                                if (grid_name == element_tmp.name) {
                                    continue;
                                }

                                // 找所有表头
                                if (element_tmp.name == header_name && element_tmp.text != "") {
                                    description["column_header"] = element_tmp.text;
                                } else {
                                    match = Regex.Match(element_tmp.name, $@"([A-Za-z]+)1$");
                                    string col = match.Groups[1].Value;
                                    if (match.Success) {
                                        headers[col] = element_tmp.text;
                                    }
                                }


                                // 找同行元素和它们的表头
                                match = Regex.Match(element_tmp.name, $@"([A-Za-z]+){row_index}$");
                                if (match.Success && element_tmp.text != "") {
                                    string col = match.Groups[1].Value;
                                    values[col] = element_tmp.text;
                                }
                            }

                            JObject other_properties = new JObject();
                            foreach (KeyValuePair<string, string> value in values) {
                                if (headers.ContainsKey(value.Key)) {
                                    string key = headers[value.Key];
                                    other_properties.Add(key, value.Value);
                                }
                                
                            }

                            if (other_properties.HasValues) {
                                description["other_properties"] = other_properties;
                            }
                        }
                    }
                }

                element.description = description;
            }
        }
        
   
        // 在Tree里找到element并输出element所有信息
        // 输入：element, 处理过的elementTree；输出：element的所有信息
        public JObject element_info(JObject element, ElementTree elementTree, string cap_path="") {
            TreeNode element_treenode = null;
            
            if (elementTree != null) {
                element_treenode = locate_element(element, elementTree.elements);

                if (element_treenode != null) {
                    //Console.WriteLine("found element");
                    //element_treenode.print();
                    // 找到元素图像
                    if (cap_path != "" && (int)element_treenode.right - (int)element_treenode.left > 0
                                       && (int)element_treenode.bottom - (int)element_treenode.top > 0) {
                        element_treenode.img_path = cap_path;
                    }

                    // 提取该元素所在列表信息
                    var ret = param_element(element, elementTree.ui_raw, 10);
                    if (ret != null) {
                        // 定位parent
                        TreeNode parent = locate_element(new JObject { { "autoids", (JArray)ret["parent"] } }, elementTree.elements);
                        ret["parent"] = parent.json_object();

                        // 定位siblings
                        if (ret.ContainsKey("row")) {
                            JArray siblings = new JArray();
                            for (int i = 0; i < ((JArray)ret["row"]["siblings"]).Count; i++) {
                                JObject sibling = (JObject)ret["row"]["siblings"][i];
                                TreeNode sibling_node = locate_element(sibling, elementTree.elements);
                                if (sibling_node != null) {
                                    siblings.Add(sibling_node.json_object());
                                }
                            }
                            ret["row"]["siblings"] = siblings;
                        }
                        
                        if (ret.ContainsKey("col")) {
                            JArray siblings_col = new JArray();
                            for (int i = 0; i < ((JArray)ret["col"]["siblings"]).Count; i++) {
                                JObject sibling = (JObject)ret["col"]["siblings"][i];
                                TreeNode sibling_node = locate_element(sibling, elementTree.elements);
                                if (sibling_node != null) {
                                    siblings_col.Add(sibling_node.json_object());
                                }
                            }
                            ret["col"]["siblings"] = siblings_col;
                        }
                        

                        element_treenode.list = ret;
                    } else {
                        element_treenode.list = new JObject();
                    }



                    //Console.WriteLine(element_treenode.json_object());
                    return element_treenode.json_object();

                } 
            }


            //Console.WriteLine("not found");
            //Console.WriteLine(element.ToString());
            element_treenode = new TreeNode();
            JObject node = element;
            if (!node.ContainsKey("root_info")) {// win
                
                if (node.ContainsKey("autoids") && node["autoids"] is JArray && ((JArray)node["autoids"]).Count > 0) {
                    JObject info = (JObject)node["autoids"][0];
                    string name = info["name"].ToString();
                    string classname = info["classname"].ToString();
                    string autoid = info["autoid"].ToString();
                    string type = info["control_type"].ToString();
                    string text = node["text"].ToString();
                    float left = float.Parse(info["left"].ToString());
                    float right = float.Parse(info["right"].ToString());
                    float top = float.Parse(info["top"].ToString());
                    float bottom = float.Parse(info["bottom"].ToString());

                    element_treenode.id = string.Join("+", (type + name + classname + autoid).Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                    element_treenode.id = element_treenode.id.Substring(0, Math.Min(element_treenode.id.Length, 50));
                    element_treenode.type = type;
                    element_treenode.text = text;
                    element_treenode.name = name;
                    element_treenode.left = left;
                    element_treenode.right = right;
                    element_treenode.top = top;
                    element_treenode.bottom = bottom;
                    element_treenode.description = new JObject();

                    JObject node_info = new JObject(node);
                    node_info.Remove("children");
                    element_treenode.origin_info = node_info;
                } else {
                    // invalid element
                }
                

            } else {
                string type = node["root_info"]["nodeName"].ToString();
                string id = "";
                if (((JObject)node["root_info"]).ContainsKey("id")) id = node["root_info"]["id"].ToString();
                string class_ = "";
                if (((JObject)node["root_info"]).ContainsKey("class")) class_ = node["root_info"]["class"].ToString();
                string name = "";
                if (((JObject)node["root_info"]).ContainsKey("name")) name = node["root_info"]["name"].ToString();
                string text = "";
                if (((JObject)node["root_info"]).ContainsKey("text")) text = node["root_info"]["text"].ToString();
                string xpath = node["root_info"]["XPath"].ToString();

                class_ = Regex.Replace(class_, @"\s+", " ");
                name = Regex.Replace(name, @"\s+", " ");
                text = Regex.Replace(text, @"\s+", " ");

                string text_trim = text.Replace("\n", "");
                text_trim = text_trim.Replace("\r", "");
                text_trim = text_trim.Replace(" ", "");
                text_trim = Regex.Replace(text_trim, @"\s+", "");

                float left = float.Parse(node["root_info"]["left"].ToString());
                float right = float.Parse(node["root_info"]["right"].ToString());
                float top = float.Parse(node["root_info"]["top"].ToString());
                float bottom = float.Parse(node["root_info"]["bottom"].ToString());

                element_treenode.id = string.Join("+", xpath.Split(Path.GetInvalidFileNameChars())).Replace(":", "+");
                element_treenode.id = element_treenode.id.Substring(0, Math.Min(element_treenode.id.Length, 50));
                element_treenode.type = type;
                element_treenode.text = text;
                element_treenode.name = name;
                element_treenode.left = left;
                element_treenode.right = right;
                element_treenode.top = top;
                element_treenode.bottom = bottom;
                element_treenode.description = new JObject();
                element_treenode.origin_info = (JObject)node["root_info"];
            }

            //Console.WriteLine(element_treenode.json_object());
            return element_treenode.json_object();
        }


        // 在Tree里定位element
        public TreeNode locate_element(JObject element, List<TreeNode> elements) {
            List<TreeNode> element_treenode = new List<TreeNode>();
            
            foreach (TreeNode element_tmp in elements) {
                if (element_tmp.origin_info.ContainsKey("XPath")) {
                    if (element_tmp.origin_info["XPath"].ToString() == element["XPath"].ToString()) {
                        element_treenode.Add(element_tmp);
                    }
                } else if (element_tmp.origin_info.ContainsKey("autoid")) { 
                    if (compare_element(element, element_tmp)){
                        element_treenode.Add(element_tmp); 
                    }
                }
            }
            if (element_treenode.Count == 0) {
                return null;
            } else if (element_treenode.Count == 1) {
                return element_treenode[0];
            } else { // 找到了多个符合的
                Console.WriteLine("multiple element located");
                return element_treenode[0];
            }
        }


        // 比较原始数据表示的element和TreeNode表示的element是否相同
        public static bool compare_element(JObject element_obj, TreeNode element_node) {
            TreeNode node = element_node;
            if (element_obj != null && element_obj.ContainsKey("autoids") && element_obj["autoids"] != null 
                && ((JArray)element_obj["autoids"]).Count > 0) {
                for (int i = 0; i < ((JArray)element_obj["autoids"]).Count; i++) {
                    if (node == null) return false;
                    if (node.origin_info["name"].ToString() != element_obj["autoids"][i]["name"].ToString()
                        || node.origin_info["classname"].ToString() != element_obj["autoids"][i]["classname"].ToString()
                        || node.origin_info["autoid"].ToString() != element_obj["autoids"][i]["autoid"].ToString()
                        || node.origin_info["control_type"].ToString() != element_obj["autoids"][i]["control_type"].ToString()) {
                        return false;
                    }
                    node = node.parent;
                }
                return true;
            }
            
            return false;
        }


        // 找到op对应的ui
        public JObject get_uitree(int event_index, JObject top_window, Dictionary<int, JObject> ui_dict) {
            JObject res = null;
            if (ui_dict.Keys.Count == 0 || top_window == null) {
                return res;
            }

            string process_name = top_window["process_name"].ToString();

            /*
            // 如果是chrome，event_index与网页uitree一一对应
            if (process_name == "Chrome") {
                int index_chrome = event_index;
                while (index_chrome >= 0) {
                    if (ui_dict.ContainsKey(index_chrome)) {
                        return ui_dict[index_chrome];
                    }
                    index_chrome--;
                }
                return null;

            }
            */

            int limit_window = 50;
            int delta = 0;
            int flag = -1;
            int index = event_index;
            int max_index = ui_dict.Keys.Max();
            int min_index = ui_dict.Keys.Min();
            if (event_index + limit_window < max_index) max_index = event_index + limit_window;
            if (event_index - limit_window > min_index) min_index = event_index - limit_window;

            //特判event_index>max_index
            if (event_index > max_index)
                event_index = max_index;

            //先双向交错找
            while (index >= min_index && index <= max_index) {
                index = event_index + delta * flag;
                //找到了，返回uitree
                if (ui_dict.ContainsKey(index) && UITree.compare_window(ui_dict[index], top_window)) {
                    return ui_dict[index];
                }
                //否则改变序号，继续寻找
                if (flag == -1)
                    delta += 1;
                flag = flag * (-1);
            }

            //再单向找剩下的
            do {
                index = event_index + delta * flag;
                if (ui_dict.ContainsKey(index) && UITree.compare_window(ui_dict[index], top_window)) {
                    return ui_dict[index];

                }
                delta += 1;
            } while (index >= min_index && index <= max_index);

            Console.WriteLine("uitree not found");
            // 找不到返回null
            return res;
        }








        // ========================== 列表迭代 ==========================


        /// <summary>
        /// 判断两个list是否在同样的位置，存在这样的等差子数列：>=3个且包含第ele_index个元素
        /// </summary>
        public static bool check_arithmetic_progression(List<double> double_list1, List<double> double_list2, int ele_index) {
            return true; // 判断list的条件变宽松，去掉位置等差的要求
            if (double_list1 == null || double_list1.Count < 3 || double_list2 == null || double_list2.Count < 3)
                return false;
            //case1:与前两个元素形成等差
            if (ele_index > 1 && (double)double_list1[ele_index] - (double)double_list1[ele_index - 1] == (double)double_list1[ele_index - 1] - (double)double_list1[ele_index - 2]
                && (double)double_list2[ele_index] - (double)double_list2[ele_index - 1] == (double)double_list2[ele_index - 1] - (double)double_list2[ele_index - 2])
                return true;
            //case2:与前后两元素形成等差
            if (ele_index > 0 && ele_index < double_list1.Count - 1 && (double)double_list1[ele_index] - (double)double_list1[ele_index - 1] == (double)double_list1[ele_index + 1] - (double)double_list1[ele_index]
                && ele_index < double_list2.Count - 1 && (double)double_list2[ele_index] - (double)double_list2[ele_index - 1] == (double)double_list2[ele_index + 1] - (double)double_list2[ele_index])
                return true;
            //case3:与后两个元素形成等差
            if (ele_index < double_list1.Count - 2 && (double)double_list1[ele_index + 1] - (double)double_list1[ele_index] == (double)double_list1[ele_index + 2] - (double)double_list1[ele_index + 1]
                && ele_index < double_list2.Count - 2 && (double)double_list2[ele_index + 1] - (double)double_list2[ele_index] == (double)double_list2[ele_index + 2] - (double)double_list2[ele_index + 1])
                return true;
            return false;
        }

        public static List<JObject> check_list_or_table(JObject element, JObject uitree) {
            if (element == null || element["autoids"] == null || ((JArray)element["autoids"]).Count <= 0 || uitree == null) return null;
            List<JObject> check_res_list = new List<JObject>();
            JArray remain_autoids = (JArray)element["autoids"];
            int autoids_num = ((JArray)element["autoids"]).Count;
            for (int i = 0; i < autoids_num; i++) {
                JObject cur_layer_autoids = (JObject)remain_autoids[0]; //每次取尚未访问的最深层
                JObject new_res = new JObject();
                new_res.Add("index", i);
                new_res.Add("name", cur_layer_autoids["name"]);
                new_res.Add("control_type", cur_layer_autoids["control_type"]);
                new_res.Add("type", "none");
                //1.根据该层control_type，初步判断list/table
                if (cur_layer_autoids["control_type"] != null && (cur_layer_autoids["control_type"].ToString() == "ListItem" || cur_layer_autoids["control_type"].ToString() == "TabItem"))
                    new_res["type"] = "list";
                else if (cur_layer_autoids["control_type"] != null && cur_layer_autoids["control_type"].ToString() == "DataItem")
                    new_res["type"] = "table";
                //2.否则进一步判断
                else {
                    //在uitree中找到该元素
                    JObject cur_layer_ele = UITree.tryFindElementByAutoIds(remain_autoids, uitree);
                    if (cur_layer_ele != null) {
                        //双向找到所有符合要求的sibling，按原有顺序插入top/bottom/left/right_same_list
                        List<JObject> top_same_list = new List<JObject>();
                        List<JObject> bottom_same_list = new List<JObject>();
                        List<JObject> left_same_list = new List<JObject>();
                        List<JObject> right_same_list = new List<JObject>();
                        top_same_list.Add(cur_layer_ele);
                        bottom_same_list.Add(cur_layer_ele);
                        left_same_list.Add(cur_layer_ele);
                        right_same_list.Add(cur_layer_ele);
                        JObject front_ele = UITree.get_previous_sibling(cur_layer_ele); //向前
                        while (front_ele != null && front_ele["control_type"].ToString() == cur_layer_ele["control_type"].ToString()) {
                            if ((double)front_ele["top"] == (double)cur_layer_ele["top"])
                                top_same_list.Insert(0, front_ele);
                            if ((double)front_ele["bottom"] == (double)cur_layer_ele["bottom"])
                                bottom_same_list.Insert(0, front_ele);
                            if ((double)front_ele["left"] == (double)cur_layer_ele["left"])
                                left_same_list.Insert(0, front_ele);
                            if ((double)front_ele["right"] == (double)cur_layer_ele["right"])
                                right_same_list.Insert(0, front_ele);
                            front_ele = UITree.get_previous_sibling(front_ele);
                        }
                        JObject back_ele = UITree.get_next_sibling(cur_layer_ele); //向后
                        while (back_ele != null && back_ele["control_type"].ToString() == cur_layer_ele["control_type"].ToString()) {
                            if ((double)back_ele["top"] == (double)cur_layer_ele["top"])
                                top_same_list.Add(back_ele);
                            if ((double)back_ele["bottom"] == (double)cur_layer_ele["bottom"])
                                bottom_same_list.Add(back_ele);
                            if ((double)back_ele["left"] == (double)cur_layer_ele["left"])
                                left_same_list.Add(back_ele);
                            if ((double)back_ele["right"] == (double)cur_layer_ele["right"])
                                right_same_list.Add(back_ele);
                            back_ele = UITree.get_next_sibling(back_ele);
                        }
                        bool is_horizontal_list = false;
                        bool is_vertical_list = false;
                        //考察横向list
                        //top
                        if (top_same_list.Count >= 3) {
                            int cur_ele_index = top_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）left.right等差
                            List<double> left_list = new List<double>();
                            List<double> right_list = new List<double>();
                            foreach (JObject ele in top_same_list) {
                                left_list.Add((double)ele["left"]);
                                right_list.Add((double)ele["right"]);
                            }
                            if (check_arithmetic_progression(left_list, right_list, cur_ele_index)) {
                                is_horizontal_list = true;
                            }
                        }
                        //bottom
                        if (bottom_same_list.Count >= 3) {
                            int cur_ele_index = bottom_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）left.right等差
                            List<double> left_list = new List<double>();
                            List<double> right_list = new List<double>();
                            foreach (JObject ele in bottom_same_list) {
                                left_list.Add((double)ele["left"]);
                                right_list.Add((double)ele["right"]);
                            }
                            if (check_arithmetic_progression(left_list, right_list, cur_ele_index)) {
                                is_horizontal_list = true;
                            }
                        }
                        //考察纵向list
                        //left
                        if (left_same_list.Count >= 3) {
                            int cur_ele_index = left_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）top.bottom等差
                            List<double> top_list = new List<double>();
                            List<double> bottom_list = new List<double>();
                            foreach (JObject ele in left_same_list) {
                                top_list.Add((double)ele["top"]);
                                bottom_list.Add((double)ele["bottom"]);
                            }
                            if (check_arithmetic_progression(top_list, bottom_list, cur_ele_index)) {
                                is_vertical_list = true;
                            }
                        }
                        //right
                        if (right_same_list.Count >= 3) {
                            int cur_ele_index = right_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）top.bottom等差
                            List<double> top_list = new List<double>();
                            List<double> bottom_list = new List<double>();
                            foreach (JObject ele in right_same_list) {
                                top_list.Add((double)ele["top"]);
                                bottom_list.Add((double)ele["bottom"]);
                            }
                            if (check_arithmetic_progression(top_list, bottom_list, cur_ele_index)) {
                                is_vertical_list = true;
                            }
                        }
                        //最终判断
                        if (is_horizontal_list && is_vertical_list)
                            new_res["type"] = "table";
                        else if (is_horizontal_list || is_vertical_list)
                            new_res["type"] = "list";
                    }
                }
                //写入最终结果
                check_res_list.Add(new_res);
                //删除该层autoids
                remain_autoids.Remove(cur_layer_autoids);
            }
            return check_res_list;
        }

        public JObject param_element(JObject element1, JObject uitree1, int min_iter_num) {
            JObject list = new JObject();
            
            //Console.WriteLine("Extend Param: element" + element1);
            List<JObject> extended_elements = new List<JObject>();
            JArray siblings = new JArray();
            List<JObject> check_res_list1 = check_list_or_table((JObject)element1.DeepClone(), uitree1);
            if (check_res_list1 == null) return null;
            //找两个element的最深可迭代元素，并找到parent
            JArray ele1_autoids = new JArray();
            JObject cur_ele1 = new JObject();
            JObject parent1 = new JObject();
            JArray path1 = new JArray();
            for (int i = 0; i < check_res_list1.Count; i++) {
                //Console.WriteLine(check_res_list1[i]["type"].ToString());
                if (check_res_list1[i]["type"].ToString() != "none") {
                    foreach (JObject ele in (JArray)element1["autoids"])
                        ele1_autoids.Add(ele);
                    for (int j = 0; j < i; j++)
                        ele1_autoids.RemoveAt(0);
                    cur_ele1 = UITree.tryFindElementByAutoIds(ele1_autoids, uitree1);
                    //Console.WriteLine(ele1_autoids);
                    if (cur_ele1 != null) {
                        //Console.WriteLine(cur_ele1["name"]);
                    } else {
                        //Console.WriteLine("cur_ele1 is null");
                    }
                    parent1 = UITree.get_parent(cur_ele1);

                    JObject original_ele1 = UITree.tryFindElementByAutoIds((JArray)element1["autoids"], uitree1);
                    path1 = UITree.get_path(original_ele1, cur_ele1);
                    break;
                }
            }
            //if (parent1 != null) Console.WriteLine(parent1["name"]); else Console.WriteLine("parent 1 is null");
            // 找到parent，进行参数迭代
            if (parent1 != null) {


                int index1 = 0;
                bool flag1 = false; //是否在parent中找到cur_ele1，位于index1
                JObject cur_child = UITree.get_fisrt_child(parent1);
                while (cur_child != null) {
                    if (UITree.equals(cur_ele1, cur_child)) flag1 = true;
                    if (flag1) break;
                    if (!flag1) index1 += 1;
                    cur_child = UITree.get_next_sibling(cur_child);
                }
                //Console.WriteLine("index1 = " + index1 + flag1);
                //找到cur_ele1，才能迭代
                if (flag1) {
                    //传递parent参数
                    JArray parent_autoids = UITree.getAutoIds(parent1, uitree1);
                    //迭代
                    int interval = 1;
                    cur_child = UITree.get_fisrt_child(parent1);
                    for (int i = 0; i < index1; i++)
                        cur_child = UITree.get_next_sibling(cur_child);
                    //每次向后找interval个
                    int iter_time = 1;
                    while (iter_time <= min_iter_num) {
                        for (int j = 0; j < interval; j++) {
                            if (cur_child != null)
                                cur_child = UITree.get_next_sibling(cur_child);
                        }
                        if (cur_child == null) break;
                        // 如果text为空则跳过
                        //if (cur_child["text"].ToString() == "") continue;
                        JArray cur_child_autoids = UITree.getAutoIds(cur_child, uitree1);
                        JObject cur_element = new JObject {
                            { "index", iter_time * interval + index1 }, //在sibling中的index
                            { "autoids", cur_child_autoids },
                            { "parent", parent_autoids },
                            { "path", path1 },
                            { "type", "uitree" },
                            { "bottom", cur_child["bottom"] },
                            { "top", cur_child["top"] },
                            { "left", cur_child["left"] },
                            { "right", cur_child["right"] },
                            { "event_index", uitree1["event_index"] }
                        };


                        extended_elements.Add(cur_element);

                        JObject sibling = new JObject() {
                            { "index", iter_time * interval + index1 },
                            { "autoids", cur_child_autoids },
                        };
                        siblings.Add(sibling);

                        iter_time += 1;
                    }
                    //Console.WriteLine("extended elements: " + extended_elements.Count);
                    //if (extended_elements.Count == min_iter_num) {
                    //return extended_elements;
                    //}
                    if (extended_elements.Count == 0) return null;

                    JObject row = new JObject() {
                        { "index", index1 },
                        { "siblings", siblings }
                    };
                    JObject col = new JObject();

                    list.Add("parent", parent_autoids);
                    list.Add("path", path1);
                    list.Add("row", row);
                    return list;
                }
            }
            return null;
        }


        public List<JObject> param_element_dom(JObject element1, JObject element2, JObject uitree1, JObject uitree2, int min_iter_num) {
            //Console.WriteLine("Extend Param: element of DOM");

            if (!element1.ContainsKey("element_chrome") || !element2.ContainsKey("element_chrome") ||
                uitree1["type"].ToString() != "dom" || uitree2["type"].ToString() != "dom") {
                return null;
            }

            string xpath1 = element1["element_chrome"]["XPath"].ToString();
            string xpath2 = element2["element_chrome"]["XPath"].ToString();

            //Console.WriteLine(xpath1);
            //Console.WriteLine(xpath2);

            JObject element1_obj = UITree.tryFindDOMElementByXPath(xpath1, uitree1);
            JObject element2_obj = UITree.tryFindDOMElementByXPath(xpath2, uitree2);

            List<JObject> extended_elements = new List<JObject>();

            if (element1_obj != null && element2_obj != null) {
                ///比较xpath
                string[] paths1 = xpath1.Split('/');
                string[] paths2 = xpath2.Split('/');
                int len = paths1.Length < paths2.Length ? paths1.Length : paths2.Length;

                int diff_depth = -1;
                string diff_nodename = "";
                int diff_index1 = -1;
                int diff_index2 = -1;
                /// 找到哪一层不一样
                for (int i = 0; i < len; i++) {
                    string nodename1 = paths1[i].Split('[')[0];
                    string nodename2 = paths2[i].Split('[')[0];
                    if (paths1[i] == paths2[i]) {
                        continue;
                    } else if (nodename1 == nodename2) {
                        diff_depth = i;
                        diff_index1 = int.Parse(paths1[i].Split('[')[1].Split(']')[0]);
                        diff_index2 = int.Parse(paths2[i].Split('[')[1].Split(']')[0]);
                        diff_nodename = nodename1;
                    } else { /// nodename也不匹配
                        break;
                    }
                }

                //Console.WriteLine("diff: " + diff_depth + " " + diff_index1 + " " + diff_index2);
                /// 扩展参数
                if (diff_depth >= 0 && diff_index1 >= 0 && diff_index2 >= 0) {
                    /// 确保index2 > index1
                    if (diff_index2 < diff_index1) {
                        int tmp = diff_index1;
                        diff_index1 = diff_index2;
                        diff_index2 = tmp;
                    }
                    int interval = diff_index2 - diff_index1;

                    for (int i = 0; i < min_iter_num; i++) {
                        int new_index = diff_index2 + interval * i;
                        string new_xpath = "";
                        /// 生成新的XPath
                        for (int j = 0; j < len; j++) {
                            if (paths1[j].ToString() == "") continue;
                            if (j == diff_depth) {
                                new_xpath += "/" + diff_nodename + "[" + new_index + "]";
                            } else {
                                new_xpath += "/" + paths1[j];
                            }
                        }

                        JObject new_element_obj = UITree.tryFindDOMElementByXPath(new_xpath, uitree1);
                        if (new_element_obj != null) {
                            /// 找得到，加入结果
                            //Console.WriteLine(new_xpath);
                            //Console.WriteLine(new_element_obj.ToString());
                            extended_elements.Add((JObject)new_element_obj["root_info"]);
                        } else {
                            /// 找不到，迭代停止
                            break;
                        }

                    }

                }

            } else {
                //Console.WriteLine("original elements not found");
            }
            return extended_elements;
        }

    }
}
