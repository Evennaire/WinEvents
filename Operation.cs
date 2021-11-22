using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WinEvents {
    enum Operation { Event, Copy, Paste }
    class OperationList {
        public JArray op_list = null;
        public OperationList() {
            op_list = new JArray();
        }

        public bool new_event(JObject current_event) {
            JObject op_object = new JObject();
            op_object.Add("type", Operation.Event.ToString());
            op_object.Add("data", current_event);
            op_list.Add(op_object);
            check_merge();
            return true;
        }

        private bool check_merge() {
            JObject current_op = (JObject)op_list.Last();
            JObject last_op_1 = (JObject)op_list.Last().Previous;
            //JObject last_op_2 = (JObject)op_list.Last.Previous.Previous;

            /// 判断Copy
            /// 检查此次操作是否为单击"复制",
            if (current_op["type"].ToString() == Operation.Event.ToString() && 
                (current_op["data"]["element"].ToString().Contains("复制") || current_op["data"]["element"].ToString().Contains("Copy"))) {
                /// 上次单击是否为右键按下，
                if (last_op_1["data"]["type"].ToString() == "mouse" && last_op_1["data"]["button"].ToString() == "Right") {
                    /// 如果是则记录为一次“copy”操作
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.Copy.ToString());
                    op_object.Add("data", "todo");
                    op_list.Add(op_object);
                    return true;
                }
            }
            return true;
        }

    }


}
