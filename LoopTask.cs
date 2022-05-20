using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Drawing;

namespace WinEvents {
    internal class LoopTask {
        public List<string> optype_list = null;
        public List<JObject> opdata_list = null;
        int start;
        int loop_end;
        int end;
        int right_len;
        public List<Tuple<int, int>> all_pairs;
        public List<List<JArray>> iter_params = new List<List<JArray>>();
        ShowEvent showEvent = new ShowEvent();
        UIElement ui = new UIElement();
        int min_iter_num = int.MaxValue;
        JArray op_list_origin = null;



        public bool extract_loop(JArray op_list) {
            op_list_origin = op_list;
            /// 1.生成op+data列表，统计各op出现次数
            Dictionary<string, int> op_cnt = new Dictionary<string, int>();
            optype_list = new List<string>();
            opdata_list = new List<JObject>();
            for (int i = 0; i < op_list.Count; i++) {
                JObject op_obj = (JObject)op_list[i];
                /// 提取op类型
                string op_name = op_obj["type"].ToString();
                if (op_obj.ContainsKey("operation")) {
                    op_name = op_obj["operation"].ToString();
                }
                /// 计数
                if (op_cnt.ContainsKey(op_name)) {
                    op_cnt[op_name]++;
                } else {
                    op_cnt[op_name] = 1;
                }

                /// 提取op data
                JObject data;
                /*
                if (op_obj.ContainsKey("data") && op_obj["data"].ToString() != "") {
                    data = op_obj["data"].ToString();
                } else if (op_obj.ContainsKey("element") && ((JObject)op_obj["element"]).ContainsKey("text")) {
                    data = ((JObject)op_obj["element"])["text"].ToString();
                }
                */
                
                if (op_obj.ContainsKey("param")) {
                    data = (JObject)op_obj["param"];
                } else {
                    data = new JObject();
                }
                
                
                /// 记录
                optype_list.Add(op_name);
                opdata_list.Add(data);
                Console.WriteLine(i.ToString() + " " + op_name);
            }

            /// 2.根据op出现次数对op进行标号(token)
            Dictionary<string, int> op2token = new Dictionary<string, int>();
            List<string> token2op = new List<string>();
            var dicSort = from objDic in op_cnt orderby objDic.Value descending select objDic;
            int cnt_tmp = 0;
            foreach (KeyValuePair<string, int> kvp in dicSort) {
                Console.WriteLine(kvp.Key + ":" + kvp.Value);
                op2token[kvp.Key] = cnt_tmp++;
                token2op.Add(kvp.Key);
            }

            /// 3.确认token最大的op出现的位置
            int max_op_token = token2op.Count;
            List<int> loop_tops = new List<int>();
            while (loop_tops.Count < 2) {
                loop_tops.Clear();
                max_op_token--;
                for (int i = 0; i < optype_list.Count; i++) {
                    //Console.WriteLine(op2token[optype_list[i]].ToString() + " == " + max_op_token);
                    if (op2token[optype_list[i]] == max_op_token) {
                        loop_tops.Add(i);
                    }
                }
            }
            int loop1_top = loop_tops[0];
            int loop2_top = loop_tops[1];
            Console.WriteLine(loop1_top + ":" + loop2_top);


            /// 4.动态规划选出loop
            //Dictionary<int, Dictionary<int, int>> dp = new Dictionary<int, Dictionary<int, int>>();
            Dictionary<int, Dictionary<int, List<Tuple<int,int>>>> dp_left = new Dictionary<int, Dictionary<int, List<Tuple<int, int>>>>();
            for (int i = loop2_top; i > loop1_top; i--) {
                dp_left[i] = new Dictionary<int, List<Tuple<int, int>>>();
                for (int j = loop1_top; j >= 0; j--) {
                    dp_left[i][j] = new List<Tuple<int, int>>();
                }
            }
            int max_same_cnt = -1;
            int max_i = 0;
            int max_j = 0;
            for (int i = loop2_top - 1; i > loop1_top; i--) {
                for (int j = loop1_top - 1; j >= 0; j--) {
                    // 比较i和j
                    Console.WriteLine("+===================== " + i.ToString() + ", " + j);
                    bool same = op_compare(i, j);
                    Console.WriteLine(optype_list[i] + " == " + optype_list[j]);

                    if (same) {
                        dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i + 1][j + 1]);
                        dp_left[i][j].Add(new Tuple<int, int>(j, i));
                    } else {
                        if (dp_left[i][j + 1].Count > dp_left[i + 1][j].Count) {
                            dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i][j + 1]);
                        } else {
                            dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i + 1][j]);
                        }
                    }

                    
                    foreach (Tuple<int, int> tuple in dp_left[i][j]) {
                        Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
                    }

                    if (dp_left[i][j].Count > max_same_cnt) {
                        max_same_cnt = dp_left[i][j].Count;
                        max_i = i;
                        max_j = j;
                    }
                }
            }


            
            //foreach (Tuple<int, int> tuple in dp_left[max_i][max_j]) {
            //    Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
            //}

            List<Tuple<int, int>> left_pairs;
            Console.WriteLine("max left i, j = " + max_i.ToString() + ", " + max_j);
            if (dp_left.ContainsKey(max_i) && dp_left[max_i].ContainsKey(max_j)) {
                left_pairs = dp_left[max_i][max_j];
                foreach (Tuple<int, int> tuple in dp_left[max_i][max_j]) {
                    Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
                }
            } else {
                left_pairs = new List<Tuple<int, int>>(); // 空的
            }

            // right
            Dictionary<int, Dictionary<int, List<Tuple<int, int>>>> dp_right = new Dictionary<int, Dictionary<int, List<Tuple<int, int>>>>();
            for (int i = loop2_top; i < optype_list.Count; i++) {
                dp_right[i] = new Dictionary<int, List<Tuple<int, int>>>();
                for (int j = loop1_top; j < loop2_top; j++) {
                    dp_right[i][j] = new List<Tuple<int, int>>();
                }
            }
            int max_same_cnt_right = -1;
            int max_i_right = 0;
            int max_j_right = 0;
            for (int i = loop2_top + 1; i < optype_list.Count; i++) { 
                for (int j = loop1_top + 1; j < max_i; j++) { // 左边遍历到哪里
                    // 比较i和j
                    Console.WriteLine("+===================== " + i.ToString() + ", " + j);
                    bool same = op_compare(i, j);
                    Console.WriteLine(optype_list[i] + " == " + optype_list[j]);

                    if (same) {
                        Console.WriteLine("same");
                        dp_right[i][j] = new List<Tuple<int, int>>(dp_right[i - 1][j - 1]);
                        dp_right[i][j].Add(new Tuple<int, int>(j, i));
                    } else {
                        if (dp_right[i][j - 1].Count > dp_right[i - 1][j].Count) {
                            dp_right[i][j] = new List<Tuple<int, int>>(dp_right[i][j - 1]);
                        } else {
                            dp_right[i][j] = new List<Tuple<int, int>>(dp_right[i - 1][j]);
                        }
                    }


                    foreach (Tuple<int, int> tuple in dp_right[i][j]) {
                        Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
                    }

                    if (dp_right[i][j].Count > max_same_cnt_right) {
                        max_same_cnt_right = dp_right[i][j].Count;
                        max_i_right = i;
                        max_j_right = j;
                    }
                }
            }

            List<Tuple<int, int>> right_pairs;
            Console.WriteLine("max right i, j = " + max_i_right.ToString() + ", " + max_j_right);
            if (dp_right.ContainsKey(max_i_right) && dp_right[max_i_right].ContainsKey(max_j_right)) {
                right_pairs = dp_right[max_i_right][max_j_right];
                foreach (Tuple<int, int> tuple in dp_right[max_i_right][max_j_right]) {
                    Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
                }
            } else {
                right_pairs = new List<Tuple<int, int>>(); // 空的
            }


            left_pairs.Reverse();
            all_pairs = new List<Tuple<int, int>>(left_pairs);
            all_pairs.Add(new Tuple<int, int>(loop1_top, loop2_top));
            all_pairs.AddRange(right_pairs);


            /*
            /// 4.建立滑动窗口，选出loop
            int interval = loop2_top - loop1_top;
            int max_same_cnt = 0;
            int max_left_len = -1;
            int start = -1;
            int loop_end = -1;
            int right_len = -1;
            int end = -1;
            for (int left_len = 0; left_len < interval; left_len++) {
                /// start -- loop1_top -- loop_end -- loop2_top -- end
                /// left_len: 不包括top
                /// right_len: 包括top
                /// end是开区间
                start = loop1_top - left_len;
                loop_end = loop2_top - left_len;
                right_len = loop_end - loop1_top;
                end = loop2_top + right_len;

                if (start < 0 || end > optype_list.Count)
                    continue;

                //Console.WriteLine("left_len = "+left_len);
                int same_cnt_all = same_cnt(start, loop_end, end);
                //Console.WriteLine(same_cnt_all);
                if (same_cnt_all >= max_same_cnt) {
                    max_left_len = left_len;
                    max_same_cnt = same_cnt_all;
                }
                    
            }

            ///max_left_len
            this.start = loop1_top - max_left_len;
            this.loop_end = loop2_top - max_left_len;
            this.right_len = this.loop_end - loop1_top;
            this.end = loop2_top + this.right_len;

            Console.WriteLine(this.start.ToString() + " " + this.loop_end.ToString() + " " + this.end.ToString());
            */



            if (this.end > optype_list.Count || this.end < 0) {
                return false;
            }

            return true;

            
        }


        

        private int same_cnt(int start, int loop_end, int end) {
            /// compare obj: optype_list, opdata_list
            /// list1: start:loop_end
            /// list2: loop_end:end
            int cnt = 0;
            for (int i = start; i < loop_end; i++) {
                string target_type = optype_list[i];
                JObject target_data = opdata_list[i];
                bool has = false;
                for (int j = loop_end; j < end; j++) {
                    if (optype_list[j] == target_type && opdata_list[j] == target_data) {
                        has = true;
                        break;
                    }
                }
                if (has) { cnt++; }
            }
            return cnt;
        }

        public void show_loop(TextBox textbox, PictureBox picturebox_canvas) {
            /// 比较两个循环的不同
            /*
            int loop_len = loop_end - start;
            textbox.Clear();
            for (int i = 0; i < loop_len; i++) {
                textbox.AppendText("第" + i + "个操作:");
                textbox.AppendText(Environment.NewLine);
                int loop1 = start + i;
                int loop2 = loop_end + i;
                string loop1_type = optype_list[loop1];
                string loop1_data = opdata_list[loop1];
                string loop2_type = optype_list[loop2];
                string loop2_data = opdata_list[loop2];

                if (loop1_type != loop2_type) {
                    textbox.AppendText("type1 = " + loop1_type);
                    textbox.AppendText(Environment.NewLine);
                    textbox.AppendText("type2 = " + loop2_type);
                    textbox.AppendText(Environment.NewLine);
                } else {
                    textbox.AppendText("same type = " + loop1_type);
                    textbox.AppendText(Environment.NewLine);
                }
                
                if (loop1_data != loop2_data) {
                    textbox.AppendText("data1 = " + loop1_data);
                    textbox.AppendText(Environment.NewLine);
                    textbox.AppendText("data2 = " + loop2_data);
                    textbox.AppendText(Environment.NewLine);
                } else {
                    textbox.AppendText("same data = " + loop1_data);
                    textbox.AppendText(Environment.NewLine);
                }
                textbox.AppendText(Environment.NewLine);
            }
            */

            min_iter_num = int.MaxValue;

            textbox.Clear();
            for (int i = 0; i < all_pairs.Count; i++) {
                textbox.AppendText("第" + i + "个操作: ");
                int loop1 = all_pairs[i].Item1;
                int loop2 = all_pairs[i].Item2;
                string loop1_type = optype_list[loop1];
                JObject loop1_data = opdata_list[loop1];
                string loop2_type = optype_list[loop2];
                JObject loop2_data = opdata_list[loop2];


                if (loop1_type != loop2_type) {
                    textbox.AppendText("type1 = " + loop1_type);
                    textbox.AppendText(Environment.NewLine);
                    textbox.AppendText("type2 = " + loop2_type);
                    textbox.AppendText(Environment.NewLine);
                } else {
                    textbox.AppendText(loop1_type);
                    textbox.AppendText(Environment.NewLine);
                }

                if (!data_compare(loop1_data, loop2_data)) { // todo: dev  && loop1_type == "Copy"
                    //textbox.AppendText("data1 = " + loop1_data);
                    //textbox.AppendText(Environment.NewLine);
                    //textbox.AppendText("data2 = " + loop2_data);
                    //textbox.AppendText(Environment.NewLine);

                    List<JArray> iter_element = gen_iter(loop1_data, loop2_data, min_iter_num);
                    iter_params.Add(iter_element);
                    if (iter_element.Count > 0) {
                        textbox.AppendText("found iteration: " + iter_element.Count);
                        textbox.AppendText(Environment.NewLine);
                        Console.WriteLine(iter_element.Count);
                        if (iter_element.Count < min_iter_num) {
                            min_iter_num = iter_element.Count;
                        }
                        foreach (JArray iter in iter_element) {
                            AutomationElement element = showEvent.tryFindElementByAutoIds(iter);
                            ui.highlight(element);
                        }
                    }

                } else {
                    textbox.AppendText("same data = " + loop1_data);
                    textbox.AppendText(Environment.NewLine);
                }
                textbox.AppendText(Environment.NewLine);
                
            }

        }



        ///比较两个操作是否可以被认为“对齐”相等
        ///<param> 操作1类型、操作2类型，操作1参数，操作2参数 </param>
        private bool op_compare(int i, int j) {
            //if (optype_list[i] != optype_list[j]) return false;
            //return true;

            string loop1_type = optype_list[i];
            string loop2_type = optype_list[j];
            JObject data1 = opdata_list[i];
            JObject data2 = opdata_list[j];

            //操作类型一定要相等
            if(loop1_type != loop2_type) return false;
            //根据操作类型，分别判断
            switch (loop1_type) { 
                case"Click":
                    return op_compare_param("element",data1,data2);
                    break;
                case"TextInput":
                    return op_compare_param("element",data1,data2);
                    break;
                case"Copy":
                    return op_compare_param("element",data1,data2);
                    break;
                case"Paste":
                    return op_compare_param("element",data1,data2);
                    break;
                case"Save":
                    return op_compare_param("window",data1,data2);
                    break;
                case"WindowOpen":
                    return op_compare_param("window",data1,data2);
                    break;
                case"WindowClose":
                    return true;
                    break;
                case"MiddleClick":
                    return true;
                    break;
                 case"DoubleClick":
                    return op_compare_param("element",data1,data2);
                    break;
                 case"RightClick":
                    return op_compare_param("element",data1,data2);
                    break;
                 case"Enter":
                    return true;
                    break;
                 case"FunctionKey":
                    return op_compare_param("focused_element",data1,data2);
                    break;
                 default:
                    break;
            }
            return true;
        }

        ///op_compare中调用，比较操作的参数是否可以被认为“对齐"，已经进行初步分类
        private bool op_compare_param(string type, JObject data1, JObject data2) {
            switch (type){ 
                case"element":
                    //比较第一层autoid的controltype,若controltyp不等则返回false
                    if(data1["element"]!=null && data1["element"]["autoids"]!=null && ((JArray)data1["element"]["autoids"]).Count > 0 && data1["element"]["autoids"][0]["controltype"]!= null
                        && data2["element"]!=null && data2["element"]["autoids"]!=null && ((JArray)data2["element"]["autoids"]).Count > 0 && data2["element"]["autoids"][0]["controltype"]!= null){
                        Console.WriteLine(data1["element"]["autoids"][0]["controltype"].ToString() + " comparing to " + data2["element"]["autoids"][0]["controltype"].ToString());
                        if(data1["element"]["autoids"][0]["controltype"].ToString() != data2["element"]["autoids"][0]["controltype"].ToString()) {
                            return false;
                        } else
                            return true;
                    }
                    else{
                        return true;
                    }
                    break;
                case "window":
                    //比较controltype,若controltyp不等则返回false
                    if(data1["window"]!=null && data1["window"]["controltype"]!=null && data2["window"]!=null && data2["window"]["controltype"] != null){
                        if(data1["window"]["controltype"].ToString() != data2["window"]["controltype"].ToString())
                            return false;
                        else
                            return true;
                    }
                    else{
                        return true;
                    }
                    break;
                case "focused_element":
                    if(data1["focused_element"]!=null && data1["focused_element"]["autoids"]!=null && ((JArray)data1["focused_element"]["autoids"]).Count > 0 && data1["focused_element"]["autoids"][0]["controltype"]!= null
                        && data2["focused_element"]!=null && data2["focused_element"]["autoids"]!=null && ((JArray)data2["focused_element"]["autoids"]).Count > 0 && data2["focused_element"]["autoids"][0]["controltype"]!= null){
                        if(data1["focused_element"]["autoids"][0]["controltype"].ToString() != data2["focused_element"]["autoids"][0]["controltype"].ToString())
                            return false;
                        else
                            return true;
                    }
                    else{
                        return true;
                    }
                    break;
                 default:
                    break;
            }
            return false;
        }

        public bool data_compare(JObject data1, JObject data2) {


            return false;
        }

        private List<JArray> gen_iter(JObject data1, JObject data2, int min_iter_num) {
            Console.WriteLine("iter generating");
            //Console.WriteLine(data1.ToString());
            //Console.WriteLine(data2.ToString());

            List<JArray> gen = new List<JArray>();

            // todo: 暂时只对element处理
            if (!data1.ContainsKey("element") || !data2.ContainsKey("element") ||
                !((JObject)data1["element"]).ContainsKey("autoids") || !((JObject)data2["element"]).ContainsKey("autoids")) 
                return gen;

            JArray element_autoid1 = (JArray)data1["element"]["autoids"];
            JArray element_autoid2 = (JArray)data2["element"]["autoids"];

            AutomationElement ele1 = showEvent.tryFindElementByAutoIds(element_autoid1);
            AutomationElement ele2 = showEvent.tryFindElementByAutoIds(element_autoid2);
            
            if (ele1 == null) {
                Console.WriteLine(element_autoid1);
            } else {
                Console.WriteLine(ele1.ToString());
                ui.highlight(ele1, "blue");
            }
            if (ele2 == null) {
                Console.WriteLine(element_autoid2);
            } else {
                Console.WriteLine(ele2.ToString());
                ui.highlight(ele2, "blue");
            }

            if (ele1 != null && ele2 != null) {
                // 找DCA（最深公共祖先）, todo: 层数不一样
                TreeWalker.ContentViewWalker.GetLastChild(ele1);
                AutomationElement parent1 = TreeWalker.ControlViewWalker.GetParent(ele1);
                AutomationElement parent2 = TreeWalker.ControlViewWalker.GetParent(ele2);
                AutomationElement child1 = ele1;
                AutomationElement child2 = ele2;
                while (parent1 != null && parent2 != null 
                    && !parent1.Current.ControlType.Equals(ControlType.Window) // 找到窗口层级
                    && !parent2.Current.ControlType.Equals(ControlType.Window) 
                    && parent1 != parent2) {
                    child1 = parent1;
                    child2 = parent2;
                    parent1 = TreeWalker.ControlViewWalker.GetParent(parent1);
                    parent2 = TreeWalker.ControlViewWalker.GetParent(parent2);
                   
                }

                if (parent1 == null || parent2 == null || parent1 != parent2) {
                    //textbox.AppendText("!!!!!!!!!!!!!!!!!!!DCA: failed");
                    //textbox.AppendText(Environment.NewLine);
                    return gen;
                }

                // 获取DCA的其它子元素
                //ui.highlight(parent1);
                //textbox.AppendText("!!!!!!!!!!!!!!!!!!!DCA: " + parent1.Current.Name);
                //textbox.AppendText(Environment.NewLine);

                var path1 = get_path(ele1, parent1);
                var path2 = get_path(ele2, parent2);
                Console.WriteLine(child1.Current.Name);
                Console.WriteLine(child2.Current.Name);
                Console.WriteLine(child1.Current.AutomationId);
                Console.WriteLine(child2.Current.AutomationId);
                int interval = path2[0].Item1 - path1[0].Item1;

                AutomationElement child = child2;//TreeWalker.ContentViewWalker.GetFirstChild(parent1);
                for (int i = 0; i < interval; i++) {
                    child = TreeWalker.ContentViewWalker.GetNextSibling(child);
                }
                int cnt = 0;
                while (child != null && cnt < min_iter_num) {
                    AutomationElement element = get_element_from_path(child, path1);
                    if (element != null && element != ele1 && element != ele2) {
                        gen.Add(ui.getAutoIds(element));
                        cnt++;
                        //ui.highlight(element);
                    }
                    for (int i = 0; i < interval; i++) {
                        child = TreeWalker.ContentViewWalker.GetNextSibling(child);
                    }
                }
            }

            return gen;
        }


        /// <summary>
        /// 获取从root到leaf节点的路径
        /// </summary>
        /// <param name="leaf"></param>
        /// <param name="root"></param>
        /// <returns></returns>
        public List<Tuple<int, string>> get_path(AutomationElement leaf, AutomationElement root) {
            /// Tuple:每一层经过的node的信息
            /// int: 该node是从左到右第几个
            /// child; string: 该node的localized controltype
            List<Tuple<int, string>> path = new List<Tuple<int, string>>();
            AutomationElement child = leaf;
            while (child != root) {
                int cnt = 0;
                AutomationElement previousSibling = TreeWalker.ControlViewWalker.GetPreviousSibling(child);
                while (previousSibling != null) {
                    previousSibling = TreeWalker.ControlViewWalker.GetPreviousSibling(previousSibling);
                    cnt++;
                }
                path.Insert(0, new Tuple<int, string>(cnt, child.Current.ControlType.LocalizedControlType));

                child = TreeWalker.ControlViewWalker.GetParent(child);
            }
            return path;
        }

        /// <summary>
        /// 根据路径从root开始找到目标节点，如无返回null
        /// </summary>
        /// <param name="root"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        public AutomationElement get_element_from_path(AutomationElement root, List<Tuple<int, string>> path) {
            AutomationElement element = root;
            for (int i = 0; i < path.Count; i++) {
                Tuple<int, string> node = path[i];

                if (i == 0) { // 第一层只判断类型是否正确
                    //Console.WriteLine(node.Item2 + " == " + element.Current.ControlType.LocalizedControlType);
                    if (!element.Current.ControlType.LocalizedControlType.Equals(node.Item2)) {
                        return null;
                    }
                    continue;
                }

                element = TreeWalker.ControlViewWalker.GetFirstChild(element);
                int idx = node.Item1;
                while (element != null && idx > 0) {
                    element = TreeWalker.ControlViewWalker.GetNextSibling(element);
                    idx--;
                }
                if (element == null || !element.Current.ControlType.LocalizedControlType.Equals(node.Item2)) {
                    return null;
                }
            }
            return element;
        }



        private void build_executable_json() {
            JArray op_list_new = new JArray();
            for (int iter = 0; iter < min_iter_num; iter++) {
                //每个循环里
                for (int i = 0; i < all_pairs.Count; i++) {
                    int loop1 = all_pairs[i].Item1;
                    int loop2 = all_pairs[i].Item2;
                    string loop1_type = optype_list[loop1];
                    JObject loop1_data = opdata_list[loop1];
                    string loop2_type = optype_list[loop2];
                    JObject loop2_data = opdata_list[loop2];

                    JObject op = (JObject)op_list_origin[loop2];

                    if (iter_params[i].Count > 0) {
                        
                    }

                    op_list_new.Add(op);
                }
            }

        }

    }



}
