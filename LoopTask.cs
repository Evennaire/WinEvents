using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Automation;
using System.Drawing;
using System.Diagnostics;

namespace WinEvents {
    internal class LoopTask {
        public List<string> optype_list = null;
        public List<JObject> opdata_list = null;
        public List<JObject> optopwindow_list = null;
        public List<JObject> topwindow_loop1_list = new List<JObject>(); //loop1实际的topwindow
        public List<JObject> topwindow_loop2_list = new List<JObject>(); //loop2实际的topwindow
        int start;
        int loop_end;
        int end;
        int right_len;
        public List<Tuple<int, int>> all_pairs = null;
        public List<int> ops_single = null;
        public List<List<JObject>> iter_params = new List<List<JObject>>();
        int min_iter_num = int.MaxValue;
        JArray op_list_origin = null;
        //JArray ui_tree = null;
        Dictionary<int, JObject> uitree_dict = null;
        JArray op_list_extend = null;

        public LoopTask(JArray op_list, JArray uitree) {
            op_list_origin = op_list;
            //ui_tree = uitree;
           
            uitree_dict = build_uitree_dict(uitree);

        }

        public Dictionary<int, JObject> build_uitree_dict(JArray uitree) {
            var dic = new Dictionary<int, JObject>();
            foreach (JToken item in uitree.Children()) {
                JObject ui_item = item as JObject;
                if (ui_item.ContainsKey("event_index")) {
                    JObject uitree_item = ui_item.Value<JObject>("uitree");
                    if (!uitree_item.ContainsKey("event_index")) {
                        uitree_item.Add("event_index", ui_item.Value<int>("event_index"));
                    }
                    
                    dic.Add(ui_item.Value<int>("event_index"), uitree_item);
                }
            }
            return dic;
        }

        /// <summary>
        /// 找到op对应的ui帧
        /// </summary>
        /// <param name="op"></param>
        /// <param name="top_window">下一帧op的top_window</param>
        /// <returns></returns>
        public JObject get_uitree(JObject op, JObject top_window) {
            JObject res = null;
            int event_index = op.Value<int>("event_index");// find topwindow of the next frame// if delay mode, the index should be event_index

            // 如果是chrome，event_index与网页uitree一一对应
            if (top_window.ContainsKey("process_name") && top_window["process_name"].ToString() == "Chrome") {
                int index_chrome = event_index;
                while (index_chrome >= 0) {
                    if (uitree_dict.ContainsKey(index_chrome)) {
                        return uitree_dict[index_chrome];
                    }
                    index_chrome--;
                }
                return null;
               
            }

            if (uitree_dict.Keys.Count == 0) {
                return res;
            }
            int delta = 0;
            int flag = -1;
            int index = event_index;
            int max_index = uitree_dict.Keys.Max();
            //特判event_index>max_index
            if(event_index > max_index)
                 event_index = max_index;
            //先双向交错找
            while (index >= 0 && index <= max_index) {
                index = event_index + delta * flag;
                //找到了，返回uitree
                if (uitree_dict.ContainsKey(index) && ParamSpace.compare_window(uitree_dict[index], top_window)) {
                    //JObject ret = uitree_dict[index];
                    //ret.Add("event_index", index.ToString());
                    //return ret;
                    return uitree_dict[index];
                }
                //否则改变序号，继续寻找    ``
                if (flag == -1)
                    delta += 1;
                flag = flag * (-1);
            }
            //再单向找剩下的
            do {
                index = event_index + delta * flag;
                if (uitree_dict.ContainsKey(index) && ParamSpace.compare_window(uitree_dict[index], top_window)) {
                    //JObject ret = uitree_dict[index];
                    //ret.Add("event_index", index.ToString());
                    //return ret;
                    return uitree_dict[index];

                }
                delta += 1;
            } while (index >= 0 && index <= max_index);
            //找不到，就返回初始值uitree_dict[event_index]
            return res;
        }
        
        public int extract_loop_online() {
            //Console.WriteLine("!!!!!!!!!!! extracting loop...");

            Dictionary<string, int> op_cnt = new Dictionary<string, int>();
            optype_list = new List<string>();
            opdata_list = new List<JObject>();
            optopwindow_list = new List<JObject>();
            for (int i = 0; i < op_list_origin.Count; i++) {
                JObject op_obj = (JObject)op_list_origin[i];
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
                if (op_obj.ContainsKey("param")) {
                    data = (JObject)op_obj["param"];
                    if (data["event_index"] == null) {
                        data.Add("event_index", op_obj["event_index"].ToString());
                    }
                    else
                        data["event_index"] = op_obj["event_index"].ToString();
                } else {
                    data = new JObject();
                    if (data["event_index"] == null)
                        data.Add("event_index", op_obj["event_index"].ToString());
                    else
                        data["event_index"] = op_obj["event_index"].ToString();
                }

                /// 提取topwindow
                JObject top_window;
                if (op_obj.ContainsKey("top_window")) {
                    top_window = (JObject)op_obj["top_window"];
                    if (top_window["event_index"] == null)
                        top_window.Add("event_index", op_obj["event_index"].ToString());
                    else
                        top_window["event_index"] = op_obj["event_index"].ToString();
                } else {
                    top_window = new JObject();
                    if (top_window["event_index"] == null)
                        top_window.Add("event_index", op_obj["event_index"].ToString());
                    else
                        top_window["event_index"] = op_obj["event_index"].ToString();
                }
                /// 记录
                optype_list.Add(op_name);
                opdata_list.Add(data);
                optopwindow_list.Add(top_window);
                //Console.WriteLine(i.ToString() + " " + op_name);
            }


            // loop extraction

            int last_index = op_list_origin.Count - 1;
            int left_bound = last_index >= Global.WINDOW_SIZE ? last_index - Global.WINDOW_SIZE : 0;

            List<Tuple<int, int>> pairs = null;
            bool has_pair = false;
            for (int k = left_bound; k < last_index; k++) {
                if (op_sim(k, last_index) > 0.4) {
                    has_pair = true;
                    Tuple<int, int> last_pair = new Tuple<int, int>(k, last_index);
                    // set boundary
                    int i_max = last_pair.Item1 - 1;
                    int j_max = last_pair.Item2 - 1;
                    int i_min = 0;
                    int j_min = last_pair.Item1 + 1;


                    /// dp
                    Dictionary<int, Dictionary<int, List<Tuple<int, int>>>> dp_left = new Dictionary<int, Dictionary<int, List<Tuple<int, int>>>>();
                    for (int i = i_max + 1; i >= i_min; i--) {
                        dp_left[i] = new Dictionary<int, List<Tuple<int, int>>>();
                        for (int j = j_max + 1; j >= j_min; j--) {
                            dp_left[i][j] = new List<Tuple<int, int>>();
                        }
                    }
                    int max_same_cnt = -1;
                    int max_i = 0;
                    int max_j = 0;
                    for (int i = i_max; i >= i_min; i--) {
                        for (int j = j_max; j >= j_min; j--) {
                            // 比较i和j
                            //Console.WriteLine("+===================== " + i.ToString() + ", " + j);
                            bool same = op_compare(i, j);


                            if (same) {
                                //Console.WriteLine(optype_list[i] + " == " + optype_list[j]);
                                dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i + 1][j + 1]);
                                dp_left[i][j].Add(new Tuple<int, int>(j, i));
                            } else {
                                //Console.WriteLine(optype_list[i] + " != " + optype_list[j]);
                                if (dp_left[i][j + 1].Count > dp_left[i + 1][j].Count) {
                                    dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i][j + 1]);
                                } else {
                                    dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i + 1][j]);
                                }
                            }


                            foreach (Tuple<int, int> tuple in dp_left[i][j]) {
                                //Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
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
                    } else {
                        left_pairs = new List<Tuple<int, int>>(); // 空的
                    }

                    left_pairs.Add(last_pair);
                    foreach (Tuple<int, int> tuple in left_pairs) {
                        //Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString() + " " + optype_list[tuple.Item1]);
                    }
                    pairs = left_pairs;
                }
            }
            if (has_pair) {

                Console.WriteLine("↓↓↓↓↓↓↓↓↓↓");
                foreach (Tuple<int, int> tuple in pairs) {
                    Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString() + " " + optype_list[tuple.Item1]);
                }
                Console.WriteLine("↑↑↑↑↑↑↑↑↑↑");
            }

            /*
            if (pairs != null && pairs.Count < 3) {
                has_pair = false;
            }
            */

            //Console.WriteLine("!!!!!!!!!!! extraction done.");
            if (has_pair) {
                return pairs.Count;
            } else {
                return 0;
            }

        }

        private float op_sim(int i, int j) {
            string type1 = optype_list[i];
            string type2 = optype_list[j];
            JObject param1 = opdata_list[i];
            JObject param2 = opdata_list[j];

            // op type 必须一样
            if (!type1.Equals(type2)) {
                return 0;
            }

            // 检查keys是否相同
            foreach (JProperty prop in param1.Properties()) {
                if (!param2.ContainsKey(prop.Name)) {
                    return 0;
                }
            }
            foreach (JProperty prop in param2.Properties()) {
                if (!param1.ContainsKey(prop.Name)) {
                    return 0;
                }
            }

            if (param1.ContainsKey("element")) {
                if (param1["element"].Equals(param2["element"])) {
                    return 1;
                }

                if (((JObject)param1["element"]).ContainsKey("autoids") && ((JObject)param2["element"]).ContainsKey("autoids")) {
                    if (param1["element"]["autoids"].Count() > 0 && param2["element"]["autoids"].Count() > 0) {
                        float cnt = 0;
                        if (param1["element"]["autoids"][0]["controltype"].ToString() == param2["element"]["autoids"][0]["controltype"].ToString()) {
                            cnt += 1;
                        }
                        if (param1["element"]["autoids"][0]["autoid"].ToString() == param2["element"]["autoids"][0]["autoid"].ToString()) {
                            cnt += 1;
                        }
                        if (param1["element"]["autoids"][0]["name"].ToString() == param2["element"]["autoids"][0]["name"].ToString()) {
                            cnt += 1;
                        }
                        if (param1["element"]["autoids"][0]["classname"].ToString() == param2["element"]["autoids"][0]["classname"].ToString()) {
                            cnt += 1;
                        }
                        return cnt / 4;
                    } else {
                        return 0;
                    }
                }

            }

            if (type1 == Operation.WindowFocusChange.ToString()) {
                if (param1["window"]["title"].ToString() == param2["window"]["title"].ToString()) {
                    return 1;
                }
                if (param1["window"]["process_name"].ToString() == param2["window"]["process_name"].ToString() && param1["window"]["process_name"].ToString() == "chrome") {
                    return 1;
                } else {
                    return 0;
                }
            }

            if (type1 == type2) return 1;


            return 0;
        }


        public bool extract_loop() {

            /// 1.生成op+data列表，统计各op出现次数
            Dictionary<string, int> op_cnt = new Dictionary<string, int>();
            optype_list = new List<string>();
            opdata_list = new List<JObject>();
            optopwindow_list = new List<JObject>();
            for (int i = 0; i < op_list_origin.Count; i++) {
                JObject op_obj = (JObject)op_list_origin[i];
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
                if (op_obj.ContainsKey("param"))
                {
                    data = (JObject)op_obj["param"];
                    if (data["event_index"] == null)
                        data.Add("event_index", op_obj["event_index"].ToString());
                    else
                        data["event_index"] = op_obj["event_index"].ToString();
                }
                else
                {
                    data = new JObject();
                    if (data["event_index"] == null)
                        data.Add("event_index", op_obj["event_index"].ToString());
                    else
                        data["event_index"] = op_obj["event_index"].ToString();
                }

                /// 提取topwindow
                JObject top_window;
                if (op_obj.ContainsKey("top_window"))
                {
                    top_window = (JObject)op_obj["top_window"];
                    if(top_window["event_index"] == null)
                        top_window.Add("event_index", op_obj["event_index"].ToString());
                    else
                        top_window["event_index"] = op_obj["event_index"].ToString();
                }
                else
                {
                    top_window = new JObject();
                    if(top_window["event_index"] == null)
                        top_window.Add("event_index", op_obj["event_index"].ToString());
                    else
                        top_window["event_index"] = op_obj["event_index"].ToString();
                }
                /// 记录
                optype_list.Add(op_name);
                opdata_list.Add(data);
                optopwindow_list.Add(top_window);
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


            int loop1_top = -1;
            int loop2_top = -1;
            for (int i = 0; i < loop_tops.Count; i++) {
                for (int j = i+1; j < loop_tops.Count; j++) {
                    if (op_compare(loop_tops[i], loop_tops[j])) {
                        loop1_top = loop_tops[i];
                        loop2_top = loop_tops[j];
                        break;
                    }
                }
            }
            Console.WriteLine(loop1_top + ":" + loop2_top);
            if (loop1_top < 0 || loop2_top < 0) {
                Console.WriteLine("cannot find aligned loop top");
                return false;
            }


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
                    //Console.WriteLine("+===================== " + i.ToString() + ", " + j);
                    bool same = op_compare(i, j);
                    

                    if (same) {
                        //Console.WriteLine(optype_list[i] + " == " + optype_list[j]);
                        dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i + 1][j + 1]);
                        dp_left[i][j].Add(new Tuple<int, int>(j, i));
                    } else {
                        //Console.WriteLine(optype_list[i] + " != " + optype_list[j]);
                        if (dp_left[i][j + 1].Count > dp_left[i + 1][j].Count) {
                            dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i][j + 1]);
                        } else {
                            dp_left[i][j] = new List<Tuple<int, int>>(dp_left[i + 1][j]);
                        }
                    }

                    
                    foreach (Tuple<int, int> tuple in dp_left[i][j]) {
                        //Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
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
                    Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString() + " " + optype_list[tuple.Item1]);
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
                    //Console.WriteLine("+===================== " + i.ToString() + ", " + j);
                    bool same = op_compare(i, j);
                    

                    if (same) {
                        //Console.WriteLine(optype_list[i] + " == " + optype_list[j]);
                        dp_right[i][j] = new List<Tuple<int, int>>(dp_right[i - 1][j - 1]);
                        dp_right[i][j].Add(new Tuple<int, int>(j, i));
                    } else {
                        //Console.WriteLine(optype_list[i] + " != " + optype_list[j]);
                        if (dp_right[i][j - 1].Count > dp_right[i - 1][j].Count) {
                            dp_right[i][j] = new List<Tuple<int, int>>(dp_right[i][j - 1]);
                        } else {
                            dp_right[i][j] = new List<Tuple<int, int>>(dp_right[i - 1][j]);
                        }
                    }


                    foreach (Tuple<int, int> tuple in dp_right[i][j]) {
                        //Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString());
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
                    Console.WriteLine(tuple.Item1.ToString() + ", " + tuple.Item2.ToString() + " " + optype_list[tuple.Item1]);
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


        public void show_loop() {

            min_iter_num = Global.max_iter_num;
            int window_record_index = 0;

            for (int i = 0; i < all_pairs.Count; i++) {
                int loop1 = all_pairs[i].Item1;
                int loop2 = all_pairs[i].Item2;
                string loop1_type = optype_list[loop1];
                JObject loop1_data = opdata_list[loop1];
                string loop2_type = optype_list[loop2];
                JObject loop2_data = opdata_list[loop2];


                Console.WriteLine("第" + i + " / " + (all_pairs.Count - 1) + "个操作: " + loop1_type);

                //获取top_window，尽量使用下一个操作记录的top_window
                JObject loop1_topwindow;
                JObject loop2_topwindow;
                if(loop1_type != "WindowOpen" && loop1 < optype_list.Count-1)
                    loop1_topwindow = optopwindow_list[loop1+1];
                else
                    loop1_topwindow = optopwindow_list[loop1];
                if(loop2_type != "WindowOpen" && loop2 < optype_list.Count-1)
                    loop2_topwindow = optopwindow_list[loop2+1];
                else
                    loop2_topwindow = optopwindow_list[loop2];



                // 获取uitree
                JObject uitree1;
                JObject uitree2;
                uitree1 = get_uitree((JObject)op_list_origin[loop1], loop1_topwindow);//(JObject)op_list_origin[loop1]["top_window"]["uitree"];
                uitree2 = get_uitree((JObject)op_list_origin[loop2], loop2_topwindow);//(JObject)op_list_origin[loop2]["top_window"]["uitree"];

                if (uitree1 != null)
                    if (uitree1["type"].ToString() == "accessibility") Console.WriteLine("found tree 1:" + uitree1["name"].ToString());
                    else if (uitree1["type"].ToString() == "dom") Console.WriteLine("found tree 1:" + uitree1["type"]);
                if (uitree2 != null)
                    if (uitree2["type"].ToString() == "accessibility") Console.WriteLine("found tree 2:" + uitree2["name"].ToString());
                    else if (uitree2["type"].ToString() == "dom") Console.WriteLine("found tree 2:" + uitree2["type"]);



                //1.uitree记录处理法
                if (if_data_enough(loop1_data, uitree1) && if_data_enough(loop2_data, uitree2)) {
                    Console.WriteLine("uitree data enough");
                    if (!data_compare(loop1_data, loop2_data)) { // todo: dev  && loop1_type == "Copy"

                        //List<JArray> iter_element = gen_iter(loop1_data, loop2_data, uitree1, uitree2, min_iter_num);
                        int window_tobe_record = -1; //复现时需要记录的窗口在topwindow_loop1_list的index，-1表示没有
                        //List<JObject> iter_element = ParamSpace.extend_param(loop1_data, loop2_data, loop1_topwindow, loop2_topwindow, uitree1, uitree2, min_iter_num, topwindow_loop1_list, topwindow_loop2_list, window_record_index, ref window_tobe_record);
                        List<JObject> iter_element = extend_param_with2op(loop1_data, loop2_data, uitree1, uitree2, min_iter_num, window_record_index, ref window_tobe_record);
                        if (iter_element.Count > 0 
                            && !iter_element[0].ContainsKey("element")
                            && !iter_element[0].ContainsKey("from_element")
                            && !iter_element[0].ContainsKey("window")
                            && !iter_element[0].ContainsKey("text")
                            && !iter_element[0].ContainsKey("element_chrome")) 
                        {
                            iter_element.Clear();
                        }
                        iter_params.Add(iter_element);
                        topwindow_loop1_list.Add(loop1_topwindow);
                        topwindow_loop2_list.Add(loop2_topwindow);
                        //参数列表记录对需要record window的操作进行标记
                        if(window_tobe_record != -1){ 
                            for(int j=0; j<min_iter_num; j++){
                                iter_params[window_tobe_record][j].Add("record_window",window_record_index+j);
                            }
                            window_record_index += min_iter_num;
                            Console.WriteLine("try record window "+(window_tobe_record).ToString());
                        }
                        //显示迭代的参数
                        if (iter_element.Count > 0) {
                            Console.WriteLine("found iteration: " + iter_element.Count);
                            if (iter_element.Count < min_iter_num) {
                                min_iter_num = iter_element.Count;
                            }
                            foreach (JObject iter in iter_element) {
                                if (iter != null) {
                                    //Console.WriteLine("found one of iteration" + iter);
                                }
                                //todo找到实际元素
                                /*var element = UITree.tryFindElementByAutoIds(iter, uitree1);
                                if (element != null) {
                                    UITree.highlight(element, uitree1);
                                    Console.WriteLine("found one of iteration" + iter);
                                }*/

                            }
                        }

                    } else {
                        Console.WriteLine("same data = " + loop1_data);
                    }
                }
                //2.图像处理法
                else{
                    Console.WriteLine("uitree not found or data not enough");
                    topwindow_loop1_list.Add(loop1_topwindow);
                    topwindow_loop2_list.Add(loop2_topwindow);
                    //找到截图路径
                    string screen_cap_1 = Global.log_dir+"cap_"+op_list_origin[loop1]["event_index"].ToString()+".jpg";
                    string screen_cap_2= Global.log_dir+"cap_"+op_list_origin[loop2]["event_index"].ToString()+".jpg";
                    string event_index1 = op_list_origin[loop1]["event_index"].ToString();
                    string event_index2 = op_list_origin[loop2]["event_index"].ToString();

                    //判断list/table并保存
                    if (((JObject)op_list_origin[loop1]).ContainsKey("x") && ((JObject)op_list_origin[loop2]).ContainsKey("x")){
                        List<Rectangle> loop1_x_sibling = new List<Rectangle>();
                        List<Rectangle> loop1_y_sibling = new List<Rectangle>();
                        List<Rectangle> loop2_x_sibling = new List<Rectangle>();
                        List<Rectangle> loop2_y_sibling = new List<Rectangle>();
                        int loop1_index_x = 0; 
                        int loop1_index_y = 0; 
                        int loop2_index_x = 0; 
                        int loop2_index_y = 0; 
                        //分别判断两个元素是否在list中
                        int type1 = ImageRecognition.check_list(screen_cap_1,(int)op_list_origin[loop1]["x"], (int)op_list_origin[loop1]["y"], 
                                    ref loop1_x_sibling, ref loop1_y_sibling, ref loop1_index_x, ref loop1_index_y);
                        int type2 = ImageRecognition.check_list(screen_cap_2, (int)op_list_origin[loop2]["x"], (int)op_list_origin[loop2]["y"], 
                                    ref loop2_x_sibling, ref loop2_y_sibling, ref loop2_index_x, ref loop2_index_y);
                        Console.WriteLine("type1 = " + type1 + " type2 = " + type2);
                        if (type1 == 1)
                            Console.WriteLine("image1 :  " + "horizontal list, " + loop1_index_y.ToString()+" of "+ loop1_y_sibling.Count.ToString());
                        else if(type1 == 2)
                            Console.WriteLine("image1 :  " + "vertical list, "+ loop1_index_x.ToString()+" of "+ loop1_x_sibling.Count.ToString());
                        else if(type1 == 3)
                            Console.WriteLine("image1 :  " + "table, "+ loop1_index_y.ToString()+" of "+ loop1_y_sibling.Count.ToString() +" & "+ loop1_index_x.ToString()+" of "+ loop1_x_sibling.Count.ToString());
                        if(type2 == 1)
                            Console.WriteLine("image2 :  " + "horizontal list, " + loop2_index_y.ToString()+" of "+ loop2_y_sibling.Count.ToString());
                        else if(type2 == 2)
                            Console.WriteLine("image2 :  " + "vertical list, "+ loop2_index_x.ToString()+" of "+ loop2_x_sibling.Count.ToString());
                        else if(type2== 3)
                            Console.WriteLine("image2 :  " + "table, "+ loop2_index_y.ToString()+" of "+ loop2_y_sibling.Count.ToString() +" & "+ loop2_index_x.ToString()+" of "+ loop2_x_sibling.Count.ToString());
                        //进行参数迭代
                        //迭代竖直方向x_sibling
                        if((type1 == 2 || type1 == 3) && (type2 == 2 || type2 == 3)){
                            //当两个元素都在对方的list里
                            int check1 = ImageRecognition.check_element_in_list(loop1_x_sibling[loop1_index_x], loop2_x_sibling, screen_cap_1, screen_cap_2);
                            if(check1 == -1) Console.WriteLine("ele1不在第2次操作的竖直列表中");
                            else Console.WriteLine("ele1在第2次操作的竖直列表中："+ check1.ToString());
                            int check2 = ImageRecognition.check_element_in_list(loop2_x_sibling[loop2_index_x], loop1_x_sibling, screen_cap_2, screen_cap_1);
                            if(check2 == -1) Console.WriteLine("ele2不在第1次操作的竖直列表中");
                            else Console.WriteLine("ele2在第1次操作的竖直列表中："+ check2.ToString());
                            if (check1 != -1 && check2 != -1){
                                //寻找公共sibling list
                                List<Rectangle> merged_x_sibling = ImageRecognition.merge_sibling_list(loop1_x_sibling,loop2_x_sibling,screen_cap_1, screen_cap_2);
                                //找到新list中的index1和index2
                                int new_index_1 =  ImageRecognition.check_element_in_list(loop1_x_sibling[loop1_index_x], merged_x_sibling, screen_cap_1, screen_cap_1);
                                int new_index_2 =  ImageRecognition.check_element_in_list(loop2_x_sibling[loop2_index_x], merged_x_sibling, screen_cap_2, screen_cap_1);
                                Console.WriteLine("合并后的竖直列表中，index1="+new_index_1.ToString()+", index2="+ new_index_2.ToString());
                                //进行参数迭代
                                List<JObject> iter_element =new List<JObject>();
                                int index_small = (new_index_1 > new_index_2 ? new_index_2 : new_index_1);
                                int index_big = (new_index_1 < new_index_2 ? new_index_2 : new_index_1);
                                int interval = index_big - index_small;
                                Console.WriteLine("竖直方向迭代:");
                                for(int j=1; j<=min_iter_num; j++){
                                    int cur_index = index_big+interval*j;
                                    //iter_time在范围内
                                    if(cur_index < merged_x_sibling.Count){
                                        Console.WriteLine("index " + j.ToString() + " = " + cur_index.ToString());
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        cur_ele.Add("type","image");
                                        cur_ele.Add("index",cur_index);
                                        cur_ele.Add("image_path",screen_cap_1);
                                        cur_ele.Add("top", merged_x_sibling[cur_index].Top);
                                        cur_ele.Add("bottom", merged_x_sibling[cur_index].Bottom);
                                        cur_ele.Add("left", merged_x_sibling[cur_index].Left);
                                        cur_ele.Add("right", merged_x_sibling[cur_index].Right);
                                        cur_ele.Add("op_event_index1", event_index1);
                                        cur_ele.Add("op_event_index2", event_index2);
                                        var element = new JObject();
                                        element.Add("element", cur_ele);
                                        
                                        iter_element.Add(element);
                                    }
                                    //iter_time超出范围
                                    else{
                                        min_iter_num = j - 1;
                                        break;
                                        Console.WriteLine("index " + j.ToString() + " overflow");
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        var element = new JObject();
                                        element.Add("element", cur_ele);
                                        iter_element.Add(element);
                                    }
                                }
                                iter_params.Add(iter_element);
                                

                                //画出sibling（暂时用于测试）
                                Image img = Image.FromFile(screen_cap_1);
                                using (var g = Graphics.FromImage(img)) {
                                    foreach (Rectangle rect in merged_x_sibling){
                                            g.DrawRectangle(new System.Drawing.Pen(Color.Blue, 3), rect);
                                    }
                                    g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), loop1_x_sibling[loop1_index_x]);
                                    g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), loop2_x_sibling[loop2_index_x]);
                                    img.Save(Global.log_dir + "merged_x_sibling_"+i.ToString()+".jpg");
                                }
                            } else {
                                iter_params.Add(new List<JObject>());
                            }
                        } else if((type1 == 1 || type1 == 3) && (type2 == 1 || type2 == 3))
                            //迭代水平方向y_sibling
                        {
                            int check1 = ImageRecognition.check_element_in_list(loop1_y_sibling[loop1_index_y], loop2_y_sibling, screen_cap_1, screen_cap_2);
                            if(check1 == -1) Console.WriteLine("ele1不在第2次操作的水平列表中");
                            else Console.WriteLine("ele1在第2次操作的水平列表中："+ check1.ToString());
                            int check2 = ImageRecognition.check_element_in_list(loop2_y_sibling[loop2_index_y], loop1_y_sibling, screen_cap_2, screen_cap_1);
                            if(check2 == -1) Console.WriteLine("ele2不在第1次操作的水平列表中");
                            else Console.WriteLine("ele2在第1次操作的水平列表中："+ check2.ToString());
                            if (check1 != -1 && check2 != -1){
                                //寻找公共sibling list
                                List<Rectangle> merged_y_sibling = ImageRecognition.merge_sibling_list(loop1_y_sibling,loop2_y_sibling,screen_cap_1, screen_cap_2);
                                    //找到新list中的index1和index2
                                int new_index_1 =  ImageRecognition.check_element_in_list(loop1_y_sibling[loop1_index_y], merged_y_sibling, screen_cap_1, screen_cap_1);
                                int new_index_2 =  ImageRecognition.check_element_in_list(loop2_y_sibling[loop2_index_y], merged_y_sibling, screen_cap_2, screen_cap_1);
                                Console.WriteLine("合并后的水平列表中，index1="+new_index_1.ToString()+", index2="+ new_index_2.ToString());
                                //进行参数迭代
                                List<JObject> iter_element =new List<JObject>();
                                int index_small = (new_index_1 > new_index_2 ? new_index_2 : new_index_1);
                                int index_big = (new_index_1 < new_index_2 ? new_index_2 : new_index_1);
                                int interval = index_big - index_small;
                                Console.WriteLine("水平方向迭代:");
                                for(int j=1; j<=min_iter_num; j++){
                                    int cur_index = index_big+interval*j;
                                    //iter_time在范围内
                                    if(cur_index < merged_y_sibling.Count){
                                        Console.WriteLine("index " + j.ToString() + " = " + cur_index.ToString());
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        cur_ele.Add("type","image");
                                        cur_ele.Add("index",cur_index);
                                        cur_ele.Add("image_path",screen_cap_1);
                                        cur_ele.Add("top", merged_y_sibling[cur_index].Top);
                                        cur_ele.Add("bottom", merged_y_sibling[cur_index].Bottom);
                                        cur_ele.Add("left", merged_y_sibling[cur_index].Left);
                                        cur_ele.Add("right", merged_y_sibling[cur_index].Right);
                                        cur_ele.Add("op_event_index1", event_index1);
                                        cur_ele.Add("op_event_index2", event_index2);
                                        var element = new JObject();
                                        element.Add("element", cur_ele);
                                        
                                        iter_element.Add(element);
                                    }
                                    //iter_time超出范围
                                    else{
                                        min_iter_num = j - 1;
                                        break;
                                        Console.WriteLine("index " + j.ToString() + " overflow");
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        var element = new JObject();
                                        element.Add("element", cur_ele);
                                        iter_element.Add(element);
                                    }
                                }
                                iter_params.Add(iter_element);

                                //画出sibling（暂时用于测试）
                                Image img = Image.FromFile(screen_cap_1);
                                using (var g = Graphics.FromImage(img)) {
                                    foreach (Rectangle rect in merged_y_sibling){
                                            g.DrawRectangle(new System.Drawing.Pen(Color.Blue, 3), rect);
                                    }
                                    g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), loop1_y_sibling[loop1_index_y]);
                                    g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), loop2_y_sibling[loop2_index_y]);
                                    img.Save(Global.log_dir + "merged_y_sibling_"+i.ToString()+".jpg");
                                }
                            } else {
                            iter_params.Add(new List<JObject>());
                            }
                        } else {
                            Console.WriteLine("无法迭代");
                            iter_params.Add(new List<JObject>());
                        }
                        
                    }
                    else{
                        Debug.WriteLine("missing mouse x/y info");
                        iter_params.Add(new List<JObject>());
                    }
                }
                
            }
            /*
            ///新思路：对于每个操作的element判断是否为list/table
            /*Console.WriteLine("## 判断是否为list/table");
            for (int i = 0; i < optype_list.Count; i++) {
                //获得第i个操作的element和uitree信息
                string cur_loop_type = optype_list[i];
                JObject cur_loop_data = opdata_list[i];
                Console.WriteLine("第" + i + "个操作: "+cur_loop_type);
                JObject cur_loop_topwindow;
                if(cur_loop_type != "WindowOpen" && i < optype_list.Count-1)
                    cur_loop_topwindow = optopwindow_list[i+1];
                else
                    cur_loop_topwindow = optopwindow_list[i];
                JObject cur_uitree;
                try {
                    cur_uitree = get_uitree((JObject)op_list_origin[i], cur_loop_topwindow);
                    Console.WriteLine("try find " + cur_loop_topwindow["autoids"][0]["name"].ToString());
                    if(cur_uitree != null) {
                        Console.WriteLine("found " + cur_uitree["name"].ToString());
                    }
                } catch {
                    cur_uitree = null;
                    Console.WriteLine("uitree not found");
                }
                //进行list/table判断
                if(cur_uitree != null && cur_loop_data != null && cur_loop_data.ContainsKey("element") && (JObject)cur_loop_data["element"] != null){
                    List<JObject> check_res_list = check_list_or_table((JObject)cur_loop_data["element"].DeepClone(), cur_uitree);
                    foreach(JObject check_res in check_res_list){
                        Console.WriteLine("第"+(int)check_res["index"]+"层   类型："+check_res["type"]+",   name："+check_res["name"]+",   controltype："+check_res["controltype"]);
                    }
                }
                else{
                    Console.WriteLine("data uncompleted");
                }
            }
            */
        }

        /// <summary>
        /// 判断uitree数据是否可以支持参数迭代
        /// </summary>
        public static bool if_data_enough(JObject loop_data, JObject uitree){
            if(loop_data == null || loop_data.Count == 0 ||  uitree == null) return false;
            if (uitree["type"].ToString() == "dom") return true;
            //找到考察的元素
            JObject key_ele = new JObject();
            if (loop_data.ContainsKey("element"))
                 key_ele = (JObject)loop_data["element"];
            else if (loop_data.ContainsKey("from_element"))
                 key_ele = (JObject)loop_data["from_element"];

            //uitree找不到元素，返回false
            JArray autoids = (JArray)key_ele["autoids"];
            if (autoids == null || autoids.Count<=0) return false;
            autoids.RemoveAt(autoids.Count-1);
            if(UITree.tryFindElementByAutoIds(autoids, uitree) == null)
                return false;
            
            //查看element的每一层在uitree中是否可迭代
            List<JObject> check_res_list = check_list_or_table((JObject)key_ele.DeepClone(), uitree);
            if (check_res_list == null) return false;
            for (int i = 0; i < check_res_list.Count; i++) {
                //存在一层为list/table，返回true
                if (check_res_list[i]["type"].ToString() != "none") 
                    return true;
            }
            //每一层都不为list/table，返回false
            return false;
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
            if (loop1_type != loop2_type) return false;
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
                    //return op_compare_param("window",data1,data2);
                    return true;
                    break;
                case"WindowOpen":
                    return op_compare_param("element",data1,data2);
                    break;
                case"WindowFocusChange":
                    return op_compare_param("window", data1, data2);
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
                        //Console.WriteLine(data1["element"]["autoids"][0]["controltype"].ToString() + " ==? " + data2["element"]["autoids"][0]["controltype"].ToString());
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
                    try {
                        //比较controltype,若controltyp不等则返回false
                        if (data1["window"] != null && data1["window"]["process_name"] != null && data2["window"] != null && data2["window"]["process_name"] != null) {
                            if (data1["window"]["process_name"].ToString() != data2["window"]["process_name"].ToString())
                                return false;
                            else
                                return true;
                        } else {
                            return true;
                        }
                    } catch { return false; }
                    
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

        private List<JArray> gen_iter(JObject data1, JObject data2 , JObject uitree1, JObject uitree2, int min_iter_num) {
            Console.WriteLine("iter generating");
            //Console.WriteLine(data1.ToString());
            //Console.WriteLine(data2.ToString());

            List<JArray> gen = new List<JArray>();

            // todo: 暂时只对element处理
            if (!data1.ContainsKey("element") || !data2.ContainsKey("element") ||
                !((JObject)data1["element"]).ContainsKey("autoids") || !((JObject)data2["element"]).ContainsKey("autoids")) 
                return gen;
            if (uitree1 == null && uitree2 == null) return gen;

            JArray element_autoid1 = (JArray)data1["element"]["autoids"];
            JArray element_autoid2 = (JArray)data2["element"]["autoids"];

            var ele1 = UITree.tryFindElementByAutoIds(element_autoid1, uitree1);
            var ele2 = UITree.tryFindElementByAutoIds(element_autoid2, uitree2);

            if (uitree1 != null && uitree1["name"] != null) {
                Console.WriteLine(uitree1["name"].ToString());
            } else {
                Console.WriteLine("null uitree1");
            }

            if (uitree2 != null && uitree2["name"] != null) {
                Console.WriteLine(uitree2["name"].ToString());
            } else {
                Console.WriteLine("null uitree1");
            }

            

            if (ele1 == null) {
                Console.WriteLine("not found ele1");
                Console.WriteLine(element_autoid1.ToString());
            } else {
                Console.WriteLine("found ele1");
                Console.WriteLine(element_autoid1.ToString());
                UITree.highlight(ele1, uitree1, "blue");
            }
            if (ele2 == null) {
                Console.WriteLine("not found ele2");
                Console.WriteLine(element_autoid2.ToString());
            } else {
                Console.WriteLine("found ele2");
                Console.WriteLine(element_autoid2.ToString());
                UITree.highlight(ele2, uitree2, "blue");
            }


            if (ele1 != null && ele2 != null) {

                // 确定topwindow


                // 找DCA（最深公共祖先）, todo: 层数不一样
                //TreeWalker.ContentViewWalker.GetLastChild(ele1);
                var parent1 = UITree.get_parent(ele1);//TreeWalker.ControlViewWalker.GetParent(ele1);
                var parent2 = UITree.get_parent(ele2);//TreeWalker.ControlViewWalker.GetParent(ele2);
                var child1 = ele1;
                var child2 = ele2;
                while (parent1 != null && parent2 != null 
                    && !parent1["control_type"].Equals(ControlType.Window.ProgrammaticName) // 找到窗口层级
                    && !parent2["control_type"].Equals(ControlType.Window.ProgrammaticName)
                    && !UITree.equals(parent1, parent2)) {
                    child1 = parent1;
                    child2 = parent2;
                    parent1 = UITree.get_parent(parent1);//TreeWalker.ControlViewWalker.GetParent(parent1);
                    parent2 = UITree.get_parent(parent2);//TreeWalker.ControlViewWalker.GetParent(parent2);


                }

                if (parent1 == null || parent2 == null || !UITree.equals(parent1, parent2)) {
                    Console.WriteLine("!!!!!!!!!!!!!!!!!!!DCA: failed");
                    return gen;
                }

                // 获取DCA的其它子元素
                //ui.highlight(parent1);
                Console.WriteLine("!!!!!!!!!!!!!!!!!!!DCA: " + parent1["name"]);

                var path1 = get_path(ele1, parent1);
                var path2 = get_path(ele2, parent2);
                Console.WriteLine(child1["name"]);
                Console.WriteLine(child2["name"]);
                Console.WriteLine(child1["autoid"]);
                Console.WriteLine(child2["autoid"]);
                int interval = path2[0].Item1 - path1[0].Item1;
                Console.WriteLine("interval = "+ interval);
                if (interval <= 0) return gen;

                var child = child2;//TreeWalker.ContentViewWalker.GetFirstChild(parent1);
                for (int i = 0; i < interval; i++) {
                    child = UITree.get_next_sibling(child);//TreeWalker.ContentViewWalker.GetNextSibling(child);
                }
                int cnt = 0;
                while (child != null && cnt < min_iter_num) {
                    var element = get_element_from_path(child, path1, uitree1);
                    
                    if (element != null && element != ele1 && element != ele2) {
                        gen.Add(UITree.getAutoIds(element, uitree1));
                        Console.WriteLine(element.ToString());
                        cnt++;
                        //ui.highlight(element);
                    }
                    for (int i = 0; i < interval; i++) {
                        child = UITree.get_next_sibling(child);//TreeWalker.ContentViewWalker.GetNextSibling(child);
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
        public static List<Tuple<int, string>> get_path(JObject leaf, JObject root) {
            /// Tuple:每一层经过的node的信息
            /// int: 该node是从左到右第几个
            /// child; string: 该node的localized controltype
            List<Tuple<int, string>> path = new List<Tuple<int, string>>();
            JObject child = leaf;
            while ((!UITree.equals(child,root)) && child != null) {
                int cnt = 0;
                var previousSibling = UITree.get_previous_sibling(child);//TreeWalker.ControlViewWalker.GetPreviousSibling(child);
                while (previousSibling != null) {
                    previousSibling = UITree.get_previous_sibling(previousSibling);//TreeWalker.ControlViewWalker.GetPreviousSibling(previousSibling);
                    cnt++;
                }               
                path.Insert(0, new Tuple<int, string>(cnt, child["control_type"].ToString()));
                child = UITree.get_parent(child);//TreeWalker.ControlViewWalker.GetParent(child);
            }
            return path;
        }

        /// <summary>
        /// 根据路径从root开始找到目标节点，如无返回null
        /// </summary>
        /// <param name="root"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        public static JObject get_element_from_path(JObject root, List<Tuple<int, string>> path, JObject ui_tree) {
            JObject element = root;
            for (int i = 0; i < path.Count; i++) {
                Tuple<int, string> node = path[i];

                if (i == 0) { // 第一层只判断类型是否正确
                    //Console.WriteLine(node.Item2 + " == " + element.Current.ControlType.LocalizedControlType);
                    if (!element["control_type"].ToString().Equals(node.Item2)) {
                        return null;
                    }
                    continue;
                }

                element = UITree.get_fisrt_child(element);//TreeWalker.ControlViewWalker.GetFirstChild(element);
                int idx = node.Item1;
                while (element != null && idx > 0) {
                    element = UITree.get_next_sibling(element);//TreeWalker.ControlViewWalker.GetNextSibling(element);
                    idx--;
                }
                if (element == null || !element["control_type"].ToString().Equals(node.Item2)) {
                    return null;
                }
            }
            return element;
        }

        /// <summary>
        /// 根据路径从root开始找到目标节点的上一层节点（倒数第二层），如无返回null
        /// </summary>
        /// <param name="root"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        public static JObject get_2last_element_from_path(JObject root, List<Tuple<int, string>> path) {
            JObject element = root;

            for (int i = 0; i < path.Count-1; i++) {
                Tuple<int, string> node = path[i];
                if (i == 0) { // 第一层只判断类型是否正确
                    if (!element["control_type"].ToString().Equals(node.Item2)) {
                        return null;
                    }
                    continue;
                }

                element = UITree.get_fisrt_child(element);//TreeWalker.ControlViewWalker.GetFirstChild(element);
                int idx = node.Item1;
                while (element != null && idx > 0) {
                    element = UITree.get_next_sibling(element);//TreeWalker.ControlViewWalker.GetNextSibling(element);
                    idx--;
                }
                if (element == null || !element["control_type"].ToString().Equals(node.Item2)) {
                    return null;
                }
            }
            return element;
        }


        /// <summary>
        /// 根据路径从倒数第二个元素开始，找到目标节点，如无返回null
        /// </summary>
        /// <param name="ele_2last">倒数第二个元素</param>
        /// <param name="path"></param>
        /// <returns></returns>
        public static JObject get_last_element_from_path(JObject ele_2last, List<Tuple<int, string>> path){
            //数据不全，返回空
            if(path == null || path.Count == 0 || ele_2last == null)
                return null;
            //寻找最后一个元素
            JObject element = ele_2last;
            Tuple<int, string> node = path[path.Count-1];
            element = UITree.get_fisrt_child(element);
            int idx = node.Item1;
            while (element != null && idx > 0) {
                element = UITree.get_next_sibling(element);
                idx--;
            }
            if (element == null || !element["control_type"].ToString().Equals(node.Item2)) {
                return null;
            }
            return element;
        }

        /// <summary>
        /// 判断element每一级是否为list/table
        /// </summary>
        /// <param name="element">元素</param>
        /// <param name="uitree">该元素所在的uitree</param>
        /// <returns>一个list，每个分别是{index:最深层为0 , name:该层元素名，controltype: , type:"list/table/none"}</returns>
        public static List<JObject> check_list_or_table(JObject element, JObject uitree){
            if(element == null || element["autoids"] == null || ((JArray)element["autoids"]).Count <= 0 || uitree == null) return null;
            List<JObject> check_res_list = new List<JObject>();
            JArray remain_autoids = (JArray)element["autoids"];
            int autoids_num = ((JArray)element["autoids"]).Count;
            for(int i=0 ; i < autoids_num; i++){
                JObject cur_layer_autoids = (JObject)remain_autoids[0]; //每次取尚未访问的最深层
                JObject new_res = new JObject();
                new_res.Add("index",i);
                new_res.Add("name",cur_layer_autoids["name"]);
                new_res.Add("controltype",cur_layer_autoids["controltype"]);
                new_res.Add("type","none");
                //1.根据该层control_type，初步判断list/table
                if(cur_layer_autoids["controltype"]!= null && (cur_layer_autoids["controltype"].ToString() == "ControlType.ListItem" || cur_layer_autoids["controltype"].ToString() == "ControlType.TabItem"))
                    new_res["type"] = "list";
                else if(cur_layer_autoids["controltype"]!= null && cur_layer_autoids["controltype"].ToString() == "ControlType.DataItem")
                    new_res["type"] = "table";
                //2.否则进一步判断
                else{
                    //在uitree中找到该元素
                    JObject cur_layer_ele =  UITree.tryFindElementByAutoIds(remain_autoids, uitree);
                    if(cur_layer_ele != null){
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
                        while(front_ele != null && front_ele["control_type"].ToString() == cur_layer_ele["control_type"].ToString()){
                            if((double)front_ele["top"] == (double)cur_layer_ele["top"]) 
                                top_same_list.Insert(0,front_ele);
                            if((double)front_ele["bottom"] == (double)cur_layer_ele["bottom"]) 
                                bottom_same_list.Insert(0,front_ele);
                            if((double)front_ele["left"] == (double)cur_layer_ele["left"]) 
                                left_same_list.Insert(0,front_ele);
                            if((double)front_ele["right"] == (double)cur_layer_ele["right"]) 
                                right_same_list.Insert(0,front_ele);
                            front_ele = UITree.get_previous_sibling(front_ele);
                        }
                        JObject back_ele = UITree.get_next_sibling(cur_layer_ele); //向后
                        while(back_ele != null && back_ele["control_type"].ToString() == cur_layer_ele["control_type"].ToString()){
                            if((double)back_ele["top"] == (double)cur_layer_ele["top"])
                                top_same_list.Add(back_ele);
                            if((double)back_ele["bottom"] == (double)cur_layer_ele["bottom"])
                                bottom_same_list.Add(back_ele);
                            if((double)back_ele["left"] == (double)cur_layer_ele["left"])
                                left_same_list.Add(back_ele);
                            if((double)back_ele["right"] == (double)cur_layer_ele["right"])
                                right_same_list.Add(back_ele);
                            back_ele = UITree.get_next_sibling(back_ele);
                        }
                        bool is_horizontal_list = false;
                        bool is_vertical_list = false;
                        //考察横向list
                        //top
                        if(top_same_list.Count >= 3){
                            int cur_ele_index = top_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）left.right等差
                            List<double> left_list = new List<double>();
                            List<double> right_list = new List<double>();
                            foreach(JObject ele in top_same_list){
                                left_list.Add((double)ele["left"]);
                                right_list.Add((double)ele["right"]);
                            }
                            if (check_arithmetic_progression(left_list, right_list, cur_ele_index)){
                                is_horizontal_list = true;
                            }     
                        }
                        //bottom
                        if(bottom_same_list.Count >= 3){
                            int cur_ele_index = bottom_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）left.right等差
                            List<double> left_list = new List<double>();
                            List<double> right_list = new List<double>();
                            foreach(JObject ele in bottom_same_list){
                                left_list.Add((double)ele["left"]);
                                right_list.Add((double)ele["right"]);
                            }
                            if (check_arithmetic_progression(left_list, right_list, cur_ele_index)){
                                is_horizontal_list = true;
                            }
                        }
                        //考察纵向list
                        //left
                        if(left_same_list.Count >= 3){
                            int cur_ele_index = left_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）top.bottom等差
                            List<double> top_list = new List<double>();
                            List<double> bottom_list = new List<double>();
                            foreach(JObject ele in left_same_list){
                                top_list.Add((double)ele["top"]);
                                bottom_list.Add((double)ele["bottom"]);
                            }
                            if (check_arithmetic_progression(top_list, bottom_list, cur_ele_index)){
                                is_vertical_list = true;
                            }
                        }
                        //right
                        if(right_same_list.Count >= 3){
                            int cur_ele_index = right_same_list.IndexOf(cur_layer_ele);
                            //检查是否存在>=3个元素（包括cur_layer_ele）top.bottom等差
                            List<double> top_list = new List<double>();
                            List<double> bottom_list = new List<double>();
                            foreach(JObject ele in right_same_list){
                                top_list.Add((double)ele["top"]);
                                bottom_list.Add((double)ele["bottom"]);
                            }
                            if (check_arithmetic_progression(top_list, bottom_list, cur_ele_index)){
                                is_vertical_list = true;
                            }
                        }
                         //最终判断
                        if(is_horizontal_list && is_vertical_list)
                            new_res["type"] = "table";
                        else if(is_horizontal_list || is_vertical_list)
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

        /// <summary>
        /// 判断两个list是否在同样的位置，存在这样的等差子数列：>=3个且包含第ele_index个元素
        /// </summary>
         public static bool check_arithmetic_progression(List<double> double_list1, List<double> double_list2, int ele_index){
            if(double_list1 == null || double_list1.Count < 3 || double_list2 == null || double_list2.Count < 3)
                return false;
            //case1:与前两个元素形成等差
            if(ele_index > 1 && (double)double_list1[ele_index] - (double)double_list1[ele_index-1] == (double)double_list1[ele_index-1] - (double)double_list1[ele_index-2]
                && (double)double_list2[ele_index] - (double)double_list2[ele_index-1] == (double)double_list2[ele_index-1] - (double)double_list2[ele_index-2])
                return true;
            //case2:与前后两元素形成等差
            if(ele_index > 0 && ele_index < double_list1.Count-1 && (double)double_list1[ele_index] - (double)double_list1[ele_index-1] == (double)double_list1[ele_index+1] - (double)double_list1[ele_index]
                && ele_index < double_list2.Count-1 && (double)double_list2[ele_index] - (double)double_list2[ele_index-1] == (double)double_list2[ele_index+1] - (double)double_list2[ele_index])
                 return true;
            //case3:与后两个元素形成等差
            if(ele_index < double_list1.Count-2 && (double)double_list1[ele_index+1] - (double)double_list1[ele_index] == (double)double_list1[ele_index+2] - (double)double_list1[ele_index+1]
                && ele_index < double_list2.Count-2 && (double)double_list2[ele_index+1] - (double)double_list2[ele_index] == (double)double_list2[ele_index+2] - (double)double_list2[ele_index+1])
                 return true;
            return false;
         }

        /*/// <summary>
        /// 判断一个list是否存在这样的相同数字子列：>=3个且包含第ele_index个元素
        /// </summary>
        public bool check_same_number(List<double> double_list,int ele_index){
            if(double_list == null || double_list.Count < 3 || double_list.Count <= ele_index)
                return false;
            double key_num = (double)double_list[ele_index];
            int count = 1;
            //向前找
            for(int i=ele_index-1; i>=0; i--){
                if((double)double_list[i] == key_num)
                    count += 1;
                else break;
            }
            //向后找
            for(int i=ele_index+1; i<double_list.Count; i++){
                if((double)double_list[i] == key_num)
                    count += 1;
                else break;
            }
            //判断是否>=3个
            if(count >= 3) return true;
            return false;
        }*/
        List<JObject> extend_param_with1op(JObject param1, JObject uitree1, int min_iter_num, int window_record_index, ref int window_tobe_record) {
            if (param1 == null || uitree1 == null || min_iter_num <= 0) {
                return new List<JObject>();
            }
            //构造结果：待完善
            List<JObject> res = new List<JObject>();

            /// case1：element
            if (param1.ContainsKey("element") && param1["element"] != null 
                && param1["element"]["autoids"] != null) {
                var ret = param_element((JObject)param1["element"], uitree1, min_iter_num);
                if (ret != null) {
                    for (int i = 0; i < ret.Count; i++) {
                        var element = new JObject();
                        element.Add("element", ret[i]);
                        res.Add(element);
                    }
                }
            } else if (param1.ContainsKey("to_element")
                    && param1.ContainsKey("from_element") ) {
                var ret_to = param_element((JObject)param1["to_element"], uitree1, min_iter_num);
                var ret_from = param_element((JObject)param1["from_element"], uitree1, min_iter_num);
                if (ret_to != null && ret_from != null && ret_to.Count == ret_from.Count) {
                    for (int i = 0; i < ret_to.Count; i++) {
                        var element = new JObject();
                        element.Add("from_element", ret_from[i]);
                        element.Add("to_element", ret_to[i]);
                        res.Add(element);
                    }
                }
            }
            /// case2: window
            else if (param1.ContainsKey("window") && param1["window"] != null 
                && ((JObject)param1["window"]).ContainsKey("handle") ) {
                Console.WriteLine("Extend Param: window");
                int cur_window_index = topwindow_loop1_list.Count - 1;
                while (cur_window_index >= 0) { //依次向前找,寻找相同window
                    if (topwindow_loop1_list[cur_window_index] != null && ((JObject)topwindow_loop1_list[cur_window_index]).ContainsKey("handle")
                        && param1["window"]["handle"].ToString() == topwindow_loop1_list[cur_window_index]["handle"].ToString()) {
                        //找到top_window：param1=loop1则进行参数迭代
                        for (int i = 0; i < min_iter_num; i++) {
                            JObject window = new JObject();
                            JObject cur_window = new JObject();
                            cur_window.Add("type", "record");
                            cur_window.Add("index", window_record_index + i);
                            window.Add("window", cur_window);
                            res.Add(window);
                        }
                        window_tobe_record = cur_window_index;
                        break;
                    }
                    cur_window_index -= 1;
                }
            }

            //最终结果
            return res;
        }


        void print(string str)
        {
            System.Diagnostics.Debug.WriteLine(str);
        }

        /// <summary>
        /// 参数迭代的新方法：输入两个op的情况，迭代出更多参数
        /// </summary>
        List<JObject> extend_param_with2op(JObject param1, JObject param2, JObject uitree1, JObject uitree2, int min_iter_num, int window_record_index, ref int window_tobe_record){
             //数据不全，直接返回
            if (param1 == null || param2 == null || uitree1 == null || uitree2 == null || min_iter_num <= 0) {
                return new List<JObject>();
            }
            //构造结果：待完善
            List<JObject> res = new List<JObject>();
            /// case1：element
            if (param1.ContainsKey("element") && param2.ContainsKey("element") && param1["element"] != null && param2["element"] != null
                && param1["element"]["autoids"] != null && param2["element"]["autoids"] != null)
            {
                var ret = param_element((JObject)param1["element"], (JObject)param2["element"], uitree1, uitree2, min_iter_num);
                if (ret != null) {
                    for (int i = 0; i < ret.Count; i++) {
                        var element = new JObject();
                        element.Add("element", ret[i]);
                        element.Add("op_event_index1", param1["event_index"]);
                        element.Add("op_event_index2", param2["event_index"]);
                        res.Add(element);
                    }
                }
            }
            else if (param1.ContainsKey("to_element") && param2.ContainsKey("to_element")
                  && param1.ContainsKey("from_element") && param2.ContainsKey("from_element"))
            {
                var ret_to = param_element((JObject)param1["to_element"], (JObject)param2["to_element"], uitree1, uitree2, min_iter_num);
                var ret_from = param_element((JObject)param1["from_element"], (JObject)param2["from_element"], uitree1, uitree2, min_iter_num);
                if (ret_to != null && ret_from != null && ret_to.Count == ret_from.Count) {
                    for (int i = 0; i < ret_to.Count; i++) {
                        var element = new JObject();
                        element.Add("from_element", ret_from[i]);
                        element.Add("to_element", ret_to[i]);
                        element.Add("op_event_index1", param1["event_index"]);
                        element.Add("op_event_index2", param2["event_index"]);
                        res.Add(element);
                    }
                }
            }
            else if (param1.ContainsKey("element_chrome") && param2.ContainsKey("element_chrome")) {

                var ret = param_element_dom(param1, param2, uitree1, uitree2, min_iter_num);
                if (ret != null && ret.Count > 0) {
                    for (int i = 0; i < ret.Count; i++) {
                        var element = new JObject();
                        element.Add("element_chrome", ret[i]);
                        element.Add("op_event_index1", param1["event_index"]);
                        element.Add("op_event_index2", param2["event_index"]);
                        res.Add(element);
                    }
                } else {
                    //Console.WriteLine("extend failed");
                }


            }
            /// case2: window
            else if (param1.ContainsKey("window") && param2.ContainsKey("window") && param1["window"]!=null && param2["window"]!=null
                && ((JObject)param1["window"]).ContainsKey("handle") && ((JObject)param2["window"]).ContainsKey("handle")) 
            {
                /*
                //case1:window1==window2
                if(param1["window"]["handle"].ToString() == param2["window"]["handle"].ToString()){
                    JObject cur_window = new JObject();
                    cur_window.Add("type","autoids");
                    cur_window.Add("autoids",param1["window"]["autoids"]);
                    for(int i=0; i<min_iter_num; i++) { 
                        res[i].Add("window",cur_window);
                    }
                }
                */
                //case2:window1!=window2
                //type:record
                if (param1["window"]["handle"].ToString() != param2["window"]["handle"].ToString())
                {
                    Console.WriteLine("Extend Param: window");
                    int cur_window_index =  topwindow_loop1_list.Count - 1;
                    while (cur_window_index >= 0) { //依次向前找,寻找相同window
                        if(topwindow_loop1_list[cur_window_index] != null && ((JObject)topwindow_loop1_list[cur_window_index]).ContainsKey("handle")
                            && topwindow_loop2_list[cur_window_index] != null && ((JObject)topwindow_loop2_list[cur_window_index]).ContainsKey("handle")
                            && param1["window"]["handle"].ToString() == topwindow_loop1_list[cur_window_index]["handle"].ToString() && param2["window"]["handle"].ToString() == topwindow_loop2_list[cur_window_index]["handle"].ToString()){
                            //找到top_window：param1=loop1；param2=loop2，则进行参数迭代
                            for (int i=0; i<min_iter_num; i++) {
                                JObject window = new JObject();
                                JObject cur_window = new JObject();
                                cur_window.Add("type", "record");
                                cur_window.Add("index", window_record_index+i);
                                window.Add("window",cur_window);
                                res.Add(window);
                            }
                            window_tobe_record = cur_window_index;
                            break;
                        }
                        cur_window_index -= 1;
                    }
                }
            }
            
            //最终结果
            return res;
        }

        public List<JObject> param_element(JObject element1, JObject uitree1, int min_iter_num) {
            Console.WriteLine("Extend Param: element");
            List<JObject> extended_elements = new List<JObject>();
            List<JObject> check_res_list1 = check_list_or_table((JObject)element1.DeepClone(), uitree1);
            //找两个element的最深可迭代元素，并找到parent
            JArray ele1_autoids = new JArray();
            JObject cur_ele1 = new JObject();
            JObject parent1 = new JObject();
            JArray path1 = new JArray();
            for (int i = 0; i < check_res_list1.Count; i++) {
                if (check_res_list1[i]["type"].ToString() != "none") {
                    foreach (JObject ele in (JArray)element1["autoids"])
                        ele1_autoids.Add(ele);
                    for (int j = 0; j < i; j++)
                        ele1_autoids.RemoveAt(0);
                    cur_ele1 = UITree.tryFindElementByAutoIds(ele1_autoids, uitree1);
                    if (cur_ele1 != null) Console.WriteLine(cur_ele1["name"]);
                    else {
                        Console.WriteLine("cur_ele1 is null");
                        //Console.WriteLine(ele1_autoids);
                        //Console.WriteLine(uitree1);
                    }
                    parent1 = UITree.get_parent(cur_ele1);

                    JObject original_ele1 = UITree.tryFindElementByAutoIds((JArray)element1["autoids"], uitree1);
                    path1 = UITree.get_path(original_ele1, cur_ele1);
                    break;
                }
            }
            if (parent1 != null) Console.WriteLine(parent1["name"]); else Console.WriteLine("parent 1 is null");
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
                Console.WriteLine("index1 = " + index1);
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
                        JArray cur_child_autoids = UITree.getAutoIds(cur_child, uitree1);
                        JObject cur_element = new JObject();

                        cur_element.Add("index", iter_time * interval + index1); //在sibling中的index
                        cur_element.Add("autoids", cur_child_autoids);
                        cur_element.Add("parent", parent_autoids);
                        cur_element.Add("path", path1);
                        cur_element.Add("type", "uitree");
                        cur_element.Add("bottom", cur_child["bottom"]);
                        cur_element.Add("top", cur_child["top"]);
                        cur_element.Add("left", cur_child["left"]);
                        cur_element.Add("right", cur_child["right"]);
                        cur_element.Add("event_index", uitree1["event_index"]);


                        extended_elements.Add(cur_element);
                        iter_time += 1;
                    }
                    Console.WriteLine("extended elements: " + extended_elements.Count);
                    //if (extended_elements.Count == min_iter_num) {
                    return extended_elements;
                    //}
                }
            }
            return null;
        }

        public List<JObject> param_element(JObject element1, JObject element2, JObject uitree1, JObject uitree2, int min_iter_num) {
            Console.WriteLine("Extend Param: element");
            List<JObject> extended_elements = new List<JObject>();
            List<JObject> check_res_list1 = check_list_or_table((JObject)element1.DeepClone(), uitree1);
            List<JObject> check_res_list2 = check_list_or_table((JObject)element2.DeepClone(), uitree2);
            //找两个element的最深可迭代元素，并找到parent
            JArray ele1_autoids = new JArray();
            JArray ele2_autoids = new JArray();
            JObject cur_ele1 = new JObject();
            JObject cur_ele2 = new JObject();
            JObject parent1 = new JObject();
            JObject parent2 = new JObject();
            JArray path1 = new JArray();
            JArray path2 = new JArray();
            for (int i = 0; i < check_res_list1.Count; i++) {
                if (check_res_list1[i]["type"].ToString() != "none") {
                    foreach (JObject ele in (JArray)element1["autoids"])
                        ele1_autoids.Add(ele);
                    for (int j = 0; j < i; j++)
                        ele1_autoids.RemoveAt(0);
                    cur_ele1 = UITree.tryFindElementByAutoIds(ele1_autoids, uitree1);
                    if (cur_ele1 != null) Console.WriteLine(cur_ele1["name"]);
                    else {
                        Console.WriteLine("cur_ele1 is null");
                        //Console.WriteLine(ele1_autoids);
                        //Console.WriteLine(uitree1);
                    }
                    parent1 = UITree.get_parent(cur_ele1);
                   
                    JObject original_ele1 = UITree.tryFindElementByAutoIds((JArray)element1["autoids"], uitree1);
                    path1 = UITree.get_path(original_ele1, cur_ele1);
                    break;
                }
            }
            for (int i = 0; i < check_res_list2.Count; i++) {
                if (check_res_list2[i]["type"].ToString() != "none") {
                    foreach (JObject ele in (JArray)element2["autoids"])
                        ele2_autoids.Add(ele);
                    for (int j = 0; j < i; j++)
                        ele2_autoids.RemoveAt(0);
                    cur_ele2 = UITree.tryFindElementByAutoIds(ele2_autoids, uitree2);
                    if (cur_ele2 != null) Console.WriteLine(cur_ele2["name"]); else Console.WriteLine("cur_ele2 is null");
                    parent2 = UITree.get_parent(cur_ele2);

                    JObject original_ele2 = UITree.tryFindElementByAutoIds((JArray)element2["autoids"], uitree2);
                    path2 = UITree.get_path(original_ele2, cur_ele2);
                    break;
                }
            }
            if (parent1 != null) Console.WriteLine(parent1["name"]); else Console.WriteLine("parent 1 is null");
            if (parent2 != null) Console.WriteLine(parent2["name"]); else Console.WriteLine("parent 2 is null");
            //两个parent相同，才进行参数迭代
            if (parent1 != null && parent2 != null && UITree.equals(parent1, parent2)) {
                Console.WriteLine("parent is same");
                int index1 = 0;
                int index2 = 0;
                bool flag1 = false; //是否在parent中找到cur_ele1，位于index1
                bool flag2 = false; //是否在parent中找到cur_ele2，位于index2
                JObject cur_child = UITree.get_fisrt_child(parent1);
                while (cur_child != null) {
                    if (UITree.equals(cur_ele1, cur_child)) flag1 = true;
                    if (UITree.equals(cur_ele2, cur_child)) flag2 = true;
                    if (flag1 && flag2) break;
                    if (!flag1) index1 += 1;
                    if (!flag2) index2 += 1;
                    cur_child = UITree.get_next_sibling(cur_child);
                }
                Console.WriteLine("index1 = " + index1 + " index2 = " + index2);
                //找到cur_ele1/2，才能迭代
                if (flag1 && flag2) {
                    //传递parent参数
                    JArray parent_autoids = UITree.getAutoIds(parent1, uitree1);
                    //迭代
                    int index_small = (index1 > index2 ? index2 : index1);
                    int index_big = (index1 < index2 ? index2 : index1);
                    int interval = index_big - index_small;
                    if (interval == 0) return null;
                    cur_child = UITree.get_fisrt_child(parent1);
                    for (int i = 0; i < index_big; i++)
                        cur_child = UITree.get_next_sibling(cur_child);
                    //每次向后找interval个
                    int iter_time = 1;
                    while (iter_time <= min_iter_num) {
                        for (int j = 0; j < interval; j++) {
                            if (cur_child != null)
                                cur_child = UITree.get_next_sibling(cur_child);
                        }
                        if (cur_child == null) break;
                        JArray cur_child_autoids = UITree.getAutoIds(cur_child, uitree1);
                        JObject cur_element = new JObject();
                        cur_element.Add("index", iter_time * interval + index_big); //在sibling中的index
                        cur_element.Add("autoids", cur_child_autoids);
                        cur_element.Add("parent", parent_autoids);
                        cur_element.Add("path", path1);
                        cur_element.Add("type", "uitree");
                        cur_element.Add("bottom", cur_child["bottom"]);
                        cur_element.Add("top", cur_child["top"]);
                        cur_element.Add("left", cur_child["left"]);
                        cur_element.Add("right", cur_child["right"]);
                        cur_element.Add("event_index", uitree1["event_index"]);
                        extended_elements.Add(cur_element);
                        iter_time += 1;
                    }
                    Console.WriteLine("extended elements: " + extended_elements.Count);
                    //if (extended_elements.Count == min_iter_num) {
                    return extended_elements;
                    //}
                }
            }
            return null;
        }

        public List<JObject> param_element_dom(JObject element1, JObject element2, JObject uitree1, JObject uitree2, int min_iter_num) {
            Console.WriteLine("Extend Param: element of DOM");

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
                Console.WriteLine("original elements not found");
            }


            





            return extended_elements;

        }


        public void build_executable_json_single() {
            Console.WriteLine("build json");
            op_list_extend = new JArray();
            /// 每次迭代
            for (int iter = 0; iter < min_iter_num; iter++) {
                Console.WriteLine("iter=" + iter);
                /// 每个操作
                for (int i = 0; i < ops_single.Count; i++) {
                    int loop1 = ops_single[i];
                    JObject op = new JObject();
                    op["type"] = optype_list[loop1];
                    op["top_window"] = op_list_origin[loop1]["top_window"];
                    if (iter_params[i].Count > 0) {
                        op["param"] = iter_params[i][iter];
                    } else {
                        op["param"] = op_list_origin[loop1]["param"];
                    }
                    op_list_extend.Add(op);
                }
            }
            Global.write_json(Global.log_dir + "gen.json", op_list_extend);
        }

        public void build_executable_json() {
            Console.WriteLine("build json");
            op_list_extend = new JArray();
            /// 每次迭代
            for (int iter = 0; iter < min_iter_num; iter++) {
                Console.WriteLine("iter=" + iter);
                /// 每个操作
                for (int i = 0; i < all_pairs.Count; i++) {
                    int loop1 = all_pairs[i].Item1;
                    int loop2 = all_pairs[i].Item2;
                    JObject op = new JObject();
                    op["type"] = optype_list[loop1];
                    op["top_window"] = op_list_origin[loop1]["top_window"];
                    if (iter_params[i].Count > 0) {
                        op["param"] = iter_params[i][iter];
                    } else {
                        op["param"] = op_list_origin[loop1]["param"];
                    }
                    op_list_extend.Add(op);
                }
            }
            Global.write_json(Global.log_dir + "gen.json", op_list_extend);
        }

        public void build_executable_json_test(List<int> op_index, List<List<JObject>> test_iter_param)
        {
            Console.WriteLine("build json");
            /*
            for(int i = 0; i < op_index.Count; i++) {
                print(op_index[i].ToString());
            }
            for(int j = 0; j < test_iter_param.Count; j++)
            {
                for(int k = 0; k < test_iter_param[j].Count; k++)
                {
                    print(test_iter_param[j][k].ToString());
                }
            }
            */
            op_list_extend = new JArray();
            /// 每次迭代
            for (int iter = 0; iter < min_iter_num; iter++)
            {
                //Console.WriteLine("iter=" + iter);
                /// 每个操作
                for (int i = 0; i < all_pairs.Count; i++)
                {
                    int loop1 = all_pairs[op_index[i]].Item1;
                    int loop2 = all_pairs[op_index[i]].Item2;
                    JObject op = new JObject();
                    op["type"] = optype_list[loop1];
                    op["top_window"] = op_list_origin[loop1]["top_window"];
                    if (iter_params[op_index[i]].Count > 0)
                    {
                        if(op_index[i] < test_iter_param.Count && iter < test_iter_param[op_index[i]].Count)
                            op["param"] = test_iter_param[op_index[i]][iter];
                    }
                    else
                    {
                        op["param"] = op_list_origin[loop1]["param"];
                    }
                    //if (op_index[i] < test_iter_param.Count && iter < test_iter_param[op_index[i]].Count)
                        op_list_extend.Add(op);
                }
            }
            Global.write_json(Global.log_dir + "gen.json", op_list_extend);
        }

        public JObject get_uitree_from_loopindex(int loop1)
        {
            string loop1_type = optype_list[loop1];
            JObject loop1_data = opdata_list[loop1];
            //尽量使用下一个操作记录的top_window
            JObject loop1_topwindow;
            if (loop1_type != "WindowOpen" && loop1 < optype_list.Count - 1)
                loop1_topwindow = optopwindow_list[loop1 + 1];
            else
                loop1_topwindow = optopwindow_list[loop1];

            JObject uitree1;
            //TODO1:记录event index
            uitree1 = get_uitree((JObject)op_list_origin[loop1], loop1_topwindow);//(JObject)op_list_origin[loop1]["top_window"]["uitree"];
            return uitree1;
        }

        public JObject get_element_from_uitree(int loop1, JObject uitree1)
        {
            JObject param1 = opdata_list[loop1];
            JObject element1;
            if (param1.ContainsKey("element"))
                element1 = (JObject)param1["element"];
            else
                return null;
            Console.WriteLine("Extend Param: element");
            List<JObject> extended_elements = new List<JObject>();
            List<JObject> check_res_list1 = check_list_or_table((JObject)element1.DeepClone(), uitree1);
            //找两个element的最深可迭代元素，并找到parent
            JArray ele1_autoids = new JArray();
            JObject cur_ele1 = new JObject();
            JObject parent1 = new JObject();
            JArray path1 = new JArray();
            for (int i = 0; i < check_res_list1.Count; i++)
            {
                if (check_res_list1[i]["type"].ToString() != "none")
                {
                    foreach (JObject ele in (JArray)element1["autoids"])
                        ele1_autoids.Add(ele);
                    for (int j = 0; j < i; j++)
                        ele1_autoids.RemoveAt(0);
                    cur_ele1 = UITree.tryFindElementByAutoIds(ele1_autoids, uitree1);
                    if (cur_ele1 != null) Console.WriteLine(cur_ele1["name"]);
                    else
                    {
                        Console.WriteLine("cur_ele1 is null");
                    }
                    parent1 = UITree.get_parent(cur_ele1);

                    JObject original_ele1 = UITree.tryFindElementByAutoIds((JArray)element1["autoids"], uitree1);
                    path1 = UITree.get_path(original_ele1, cur_ele1);
                    break;
                }
            }
            if (parent1 != null) Console.WriteLine(parent1["name"]); else Console.WriteLine("parent 1 is null");
            // 找到parent，进行参数迭代
            if (parent1 != null)
            {
                int index1 = 0;
                bool flag1 = false; //是否在parent中找到cur_ele1，位于index1
                JObject cur_child = UITree.get_fisrt_child(parent1);
                while (cur_child != null)
                {
                    if (UITree.equals(cur_ele1, cur_child)) flag1 = true;
                    if (flag1) break;
                    if (!flag1) index1 += 1;
                    cur_child = UITree.get_next_sibling(cur_child);
                }
                Console.WriteLine("index1 = " + index1);
                //找到cur_ele1，才能迭代
                if (flag1)
                {
                    //传递parent参数
                    JArray parent_autoids = UITree.getAutoIds(parent1, uitree1);
                    //迭代
                    int interval = 1;
                    cur_child = UITree.get_fisrt_child(parent1);
                    for (int i = 0; i < index1; i++)
                        cur_child = UITree.get_next_sibling(cur_child);
                    //每次向后找interval个
                    int iter_time = 1;
                    while (iter_time <= min_iter_num)
                    {
                        for (int j = 0; j < interval; j++)
                        {
                            if (cur_child != null)
                                cur_child = UITree.get_next_sibling(cur_child);
                        }
                        if (cur_child == null) break;
                        JArray cur_child_autoids = UITree.getAutoIds(cur_child, uitree1);
                        JObject cur_element = new JObject();

                        cur_element.Add("index", iter_time * interval + index1); //在sibling中的index
                        cur_element.Add("autoids", cur_child_autoids);
                        cur_element.Add("parent", parent_autoids);
                        cur_element.Add("path", path1);
                        cur_element.Add("type", "uitree");
                        cur_element.Add("bottom", cur_child["bottom"]);
                        cur_element.Add("top", cur_child["top"]);
                        cur_element.Add("left", cur_child["left"]);
                        cur_element.Add("right", cur_child["right"]);
                        cur_element.Add("event_index", uitree1["event_index"]);
                        return cur_element;
                    }
                    Console.WriteLine("extended elements: " + extended_elements.Count);
                    //if (extended_elements.Count == min_iter_num) {
                }
            }
            return null;
        }


        public bool extract_loop_single() {
            /// 1.生成op+data列表
            optype_list = new List<string>();
            opdata_list = new List<JObject>();
            optopwindow_list = new List<JObject>();
            for (int i = 0; i < op_list_origin.Count; i++) {
                JObject op_obj = (JObject)op_list_origin[i];
                /// 提取op类型
                string op_name = op_obj["type"].ToString();
                if (op_obj.ContainsKey("operation")) {
                    op_name = op_obj["operation"].ToString();
                }
                /// 提取op data
                JObject data;
                if (op_obj.ContainsKey("param")) {
                    data = (JObject)op_obj["param"];
                    if (data["event_index"] == null)
                        data.Add("event_index", op_obj["event_index"].ToString());
                    else
                        data["event_index"] = op_obj["event_index"].ToString();
                } else {
                    data = new JObject();
                    if (data["event_index"] == null)
                        data.Add("event_index", op_obj["event_index"].ToString());
                    else
                        data["event_index"] = op_obj["event_index"].ToString();
                }

                /// 提取topwindow
                JObject top_window;
                if (op_obj.ContainsKey("top_window")) {
                    top_window = (JObject)op_obj["top_window"];
                    if (top_window["event_index"] == null)
                        top_window.Add("event_index", op_obj["event_index"].ToString());
                    else
                        top_window["event_index"] = op_obj["event_index"].ToString();
                } else {
                    top_window = new JObject();
                    if (top_window["event_index"] == null)
                        top_window.Add("event_index", op_obj["event_index"].ToString());
                    else
                        top_window["event_index"] = op_obj["event_index"].ToString();
                }

                /// 记录
                optype_list.Add(op_name);
                opdata_list.Add(data);
                optopwindow_list.Add(top_window);
                Console.WriteLine(i.ToString() + " " + op_name);
            }
            ops_single = new List<int>();
            // todo: 提取有效操作
            for (int i = 1; i < optype_list.Count - 1; i++) {
                ops_single.Add(i);
            }
            return true;
        }

        public void show_loop_single() {
            int window_record_index = 0;
            for (int i = 0; i < ops_single.Count; i++) {
                int loop1 = ops_single[i];
                string loop1_type = optype_list[loop1];
                JObject loop1_data = opdata_list[loop1];

                Console.WriteLine("第" + i + " / " + (ops_single.Count - 1) + "个操作: " + loop1_type);

                //尽量使用下一个操作记录的top_window
                JObject loop1_topwindow;
                if (loop1_type != "WindowOpen" && loop1 < optype_list.Count - 1)
                    loop1_topwindow = optopwindow_list[loop1 + 1];
                else
                    loop1_topwindow = optopwindow_list[loop1];
                JObject uitree1 = get_uitree((JObject)op_list_origin[loop1], loop1_topwindow);//(JObject)op_list_origin[loop1]["top_window"]["uitree"];
                if (uitree1 != null) {
                    Console.WriteLine("found tree 1:" + uitree1["name"].ToString());
                } else {
                    Console.WriteLine("tree 1 not found");
                }

                if (if_data_enough(loop1_data, uitree1)) {
                    Console.WriteLine("uitree data enough");

                    int window_tobe_record = -1; //复现时需要记录的窗口在topwindow_loop1_list的index，-1表示没有
                    //List<JObject> iter_element = ParamSpace.extend_param(loop1_data, loop2_data, loop1_topwindow, loop2_topwindow, uitree1, uitree2, min_iter_num, topwindow_loop1_list, topwindow_loop2_list, window_record_index, ref window_tobe_record);
                    List<JObject> iter_element = extend_param_with1op(loop1_data, uitree1, min_iter_num, window_record_index, ref window_tobe_record);
                    if (iter_element.Count > 0
                        && !iter_element[0].ContainsKey("element")
                        && !iter_element[0].ContainsKey("from_element")
                        && !iter_element[0].ContainsKey("window")
                        && !iter_element[0].ContainsKey("text")) {
                        iter_element.Clear();
                    }
                    iter_params.Add(iter_element);
                    topwindow_loop1_list.Add(loop1_topwindow);
                    //参数列表记录对需要record window的操作进行标记
                    if (window_tobe_record != -1) {
                        for (int j = 0; j < min_iter_num; j++) {
                            iter_params[window_tobe_record][j].Add("record_window", window_record_index + j);
                        }
                        window_record_index += min_iter_num;
                        Console.WriteLine("try record window " + (window_tobe_record).ToString());
                    }
                    //显示迭代的参数
                    if (iter_element.Count > 0) {
                        Console.WriteLine("found iteration: " + iter_element.Count);
                        if (iter_element.Count < min_iter_num) {
                            min_iter_num = iter_element.Count;
                        }
                        foreach (JObject iter in iter_element) {
                            if (iter != null) {
                                //Console.WriteLine("found one of iteration" + iter);
                            }
                        }
                    }
                } else {
                    Console.WriteLine("uitree not found or data not enough");
                    topwindow_loop1_list.Add(loop1_topwindow);
                    //找到截图路径
                    string screen_cap_1 = Global.log_dir + "cap_" + op_list_origin[loop1]["event_index"].ToString() + ".jpg";
                    string event_index = op_list_origin[loop1]["event_index"].ToString();
                    //判断list/table并保存
                    if (((JObject)op_list_origin[loop1]).ContainsKey("x")) {
                        List<Rectangle> loop1_x_sibling = new List<Rectangle>();
                        List<Rectangle> loop1_y_sibling = new List<Rectangle>();
                        int loop1_index_x = 0;
                        int loop1_index_y = 0;
                        //分别判断两个元素是否在list中
                        int type1 = ImageRecognition.check_list(screen_cap_1, (int)op_list_origin[loop1]["x"], (int)op_list_origin[loop1]["y"],
                                    ref loop1_x_sibling, ref loop1_y_sibling, ref loop1_index_x, ref loop1_index_y);
                        Console.WriteLine("type1 = " + type1);
                        if (type1 == 1)
                            Console.WriteLine("image1 :  " + "horizontal list, " + loop1_index_y.ToString() + " of " + loop1_y_sibling.Count.ToString());
                        else if (type1 == 2)
                            Console.WriteLine("image1 :  " + "vertical list, " + loop1_index_x.ToString() + " of " + loop1_x_sibling.Count.ToString());
                        else if (type1 == 3)
                            Console.WriteLine("image1 :  " + "table, " + loop1_index_y.ToString() + " of " + loop1_y_sibling.Count.ToString() + " & " + loop1_index_x.ToString() + " of " + loop1_x_sibling.Count.ToString());
                        //进行参数迭代
                        //迭代竖直方向x_sibling
                        if ((type1 == 2 || type1 == 3)) {
                            if (true) {
                                int index_1 = ImageRecognition.check_element_in_list(loop1_x_sibling[loop1_index_x], loop1_x_sibling, screen_cap_1, screen_cap_1);
                                Console.WriteLine("竖直列表中，index1=" + index_1.ToString());
                                //进行参数迭代
                                List<JObject> iter_element = new List<JObject>();
                                int interval = 1;
                                Console.WriteLine("竖直方向迭代:");
                                for (int j = 1; j <= min_iter_num; j++) {
                                    int cur_index = index_1 + interval * j;
                                    //iter_time在范围内
                                    if (cur_index < loop1_x_sibling.Count) {
                                        Console.WriteLine("index " + j.ToString() + " = " + cur_index.ToString());
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        cur_ele.Add("type", "image");
                                        cur_ele.Add("index", cur_index);
                                        cur_ele.Add("image_path", screen_cap_1);
                                        cur_ele.Add("top", loop1_x_sibling[cur_index].Top);
                                        cur_ele.Add("bottom", loop1_x_sibling[cur_index].Bottom);
                                        cur_ele.Add("left", loop1_x_sibling[cur_index].Left);
                                        cur_ele.Add("right", loop1_x_sibling[cur_index].Right);
                                        cur_ele.Add("op_event_index1", event_index);
                                        cur_ele.Add("op_event_index2", event_index);
                                        var element = new JObject();
                                        element.Add("element", cur_ele);

                                        iter_element.Add(element);
                                    }
                                    //iter_time超出范围
                                    else {
                                        min_iter_num = j - 1;
                                        break;
                                        Console.WriteLine("index " + j.ToString() + " overflow");
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        var element = new JObject();
                                        element.Add("element", cur_ele);
                                        iter_element.Add(element);
                                    }
                                }
                                iter_params.Add(iter_element);

                                //画出sibling（暂时用于测试）
                                Image img = Image.FromFile(screen_cap_1);
                                using (var g = Graphics.FromImage(img)) {
                                    foreach (Rectangle rect in loop1_x_sibling) {
                                        g.DrawRectangle(new System.Drawing.Pen(Color.Blue, 3), rect);
                                    }
                                    g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), loop1_x_sibling[loop1_index_x]);
                                    img.Save(Global.log_dir + "merged_x_sibling_" + i.ToString() + ".jpg");
                                }
                            }
                        } else if (type1 == 1 || type1 == 3)
                        //迭代水平方向y_sibling
                        {
                            if (true) {
                                //找到新list中的index1和index2
                                int index_1 = ImageRecognition.check_element_in_list(loop1_y_sibling[loop1_index_y], loop1_y_sibling, screen_cap_1, screen_cap_1);
                                Console.WriteLine("水平列表中，index1=" + index_1.ToString());
                                //进行参数迭代
                                List<JObject> iter_element = new List<JObject>();
                                int interval = 1;
                                Console.WriteLine("水平方向迭代:");
                                for (int j = 1; j <= min_iter_num; j++) {
                                    int cur_index = index_1 + interval * j;
                                    //iter_time在范围内
                                    if (cur_index < loop1_y_sibling.Count) {
                                        Console.WriteLine("index " + j.ToString() + " = " + cur_index.ToString());
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        cur_ele.Add("type", "image");
                                        cur_ele.Add("index", cur_index);
                                        cur_ele.Add("image_path", screen_cap_1);
                                        cur_ele.Add("top", loop1_y_sibling[cur_index].Top);
                                        cur_ele.Add("bottom", loop1_y_sibling[cur_index].Bottom);
                                        cur_ele.Add("left", loop1_y_sibling[cur_index].Left);
                                        cur_ele.Add("right", loop1_y_sibling[cur_index].Right);
                                        cur_ele.Add("op_event_index1", event_index);
                                        cur_ele.Add("op_event_index2", event_index);

                                        var element = new JObject();
                                        element.Add("element", cur_ele);

                                        iter_element.Add(element);
                                    }
                                    //iter_time超出范围
                                    else {
                                        min_iter_num = j - 1;
                                        break;
                                        Console.WriteLine("index " + j.ToString() + " overflow");
                                        //记录新参数
                                        var cur_ele = new JObject();
                                        var element = new JObject();
                                        element.Add("element", cur_ele);
                                        iter_element.Add(element);
                                    }
                                }
                                iter_params.Add(iter_element);

                                //画出sibling（暂时用于测试）
                                Image img = Image.FromFile(screen_cap_1);
                                using (var g = Graphics.FromImage(img)) {
                                    foreach (Rectangle rect in loop1_y_sibling) {
                                        g.DrawRectangle(new System.Drawing.Pen(Color.Blue, 3), rect);
                                    }
                                    g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), loop1_y_sibling[loop1_index_y]);
                                    img.Save(Global.log_dir + "merged_y_sibling_" + i.ToString() + ".jpg");
                                }
                            }
                        } else {
                            iter_params.Add(new List<JObject>());
                        }

                    } else {
                        iter_params.Add(new List<JObject>());
                    }
                }
            }
        }
    }

}
