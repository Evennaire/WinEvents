using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinEvents {
    internal class LoopTask {
        List<string> optype_list = null;
        List<string> opdata_list = null;
        int start;
        int loop_end;
        int end;
        public void extract_loop(JArray op_list) {
            /// 1.生成op+data列表，统计各op出现次数
            Dictionary<string, int> op_cnt = new Dictionary<string, int>();
            optype_list = new List<string>();
            opdata_list = new List<string>();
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
                string data = "";
                if (op_obj.ContainsKey("data") && op_obj["data"].ToString() != "") {
                    data = op_obj["data"].ToString();
                } else if (op_obj.ContainsKey("element") && ((JObject)op_obj["element"]).ContainsKey("text")) {
                    data = ((JObject)op_obj["element"])["text"].ToString();
                }
                /// 记录
                optype_list.Add(op_name);
                opdata_list.Add(data);
                Console.WriteLine(i.ToString() + " " + op_name + " " + data);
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
            //right_len = loop_end - loop1_top;
            this.end = loop2_top + right_len;

            Console.WriteLine(start.ToString() + " " + loop_end.ToString() + " " + end.ToString());

            
                
        }

        



        private int same_cnt(int start, int loop_end, int end) {
            /// compare obj: optype_list, opdata_list
            /// list1: start:loop_end
            /// list2: loop_end:end
            int cnt = 0;
            for (int i = start; i < loop_end; i++) {
                string target_type = optype_list[i];
                string target_data = opdata_list[i];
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

        public void show_loop(TextBox textbox) {
            /// 比较两个循环的不同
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

        }

    }



}
