using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace WinEvents {
    enum Operation { Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, TextInput, RightClick, Enter }
    class OperationList {
        public JArray op_list = null;
        
        public OperationList() {
            op_list = new JArray();
        }

        public bool remove_last() {
            op_list.Remove(op_list.Last());
            return true;
        }

        public void Clear() {
            JArray new_list = new JArray();
            foreach (JToken obj in op_list) {
                if (obj["type"].ToString() != Operation.Event.ToString()) {
                    new_list.Add(obj);
                }
            }
            op_list = new_list;
        }

        /// <summary>
        /// 根据Opreation的timestamp插入到合适的位置
        /// </summary>
        /// <param name="new_op"></param>
        /// <returns></returns>
        public bool insert(JObject new_op) {
            //Console.WriteLine(new_op.ToString());
            if (op_list.Count == 0) {
                op_list.Add(new_op);
                return true;
            }
            int i = op_list.Count - 1;
            while (i >= 0 && (long)op_list[i]["timestamp_ms"] >= (long)new_op["timestamp_ms"]) {
                i--;
            }
            if (i < 0) {
                return false;
            }
            op_list[i].AddAfterSelf(new_op);
            return true;
        }


        public bool new_event(JArray event_list) {
        
            if(event_list == null) return false;
            JObject current_event = (JObject)event_list.Last();
            if(current_event == null) return false;
            JObject last_event = new JObject();
            if(event_list.Count>1)
                last_event = (JObject)event_list.Last().Previous;
            JObject op_object = new JObject();
            op_object.Add("type", Operation.Event.ToString());
            op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
            op_object.Add("data", current_event);
            if(last_event != null)
            {
                // 判断topwindow是否变化
                 if(current_event["top_window"]!= null && last_event["top_window"]!= null && current_event["top_window"]["autoids"] != null && last_event["top_window"]["autoids"] != null && current_event["top_window"]["autoids"]!= last_event["top_window"]["autoids"])
                    ((JObject)op_object["data"]["top_window"])["changed"]="true";

                //判断窗口数量是否变化
                if(current_event["context"]!=null && current_event["context"]["windows_cnt"]!=null && last_event["context"]!=null && last_event["context"]["windows_cnt"] != null) { 
                    int last_cnt=int.Parse( last_event["context"]["windows_cnt"].ToString());
                    int cur_cnt=int.Parse( current_event["context"]["windows_cnt"].ToString());
                    if(last_cnt < cur_cnt) 
                        ((JObject)op_object["data"]["context"])["changed"]="add";
                    else if(last_cnt > cur_cnt)
                        ((JObject)op_object["data"]["context"])["changed"]="subtract";
                }
            }
            this.insert(op_object);
            check_merge();
            return true;
        }

        //获取上一条textInput中element的text内容
        //目前只在new_event_edit中使用
        public string get_last_text()
        {
            string data = "";
            var preceded_op = op_list.Last();
                if((JObject)preceded_op != null) { 
                    JObject tem = (JObject)preceded_op;
                    if(tem["type"].ToString() == Operation.TextInput.ToString())
                    {
                        data = (string)tem["element"]["data"];
                    }
                    else
                    {
                        bool tem_judge = true;
                        while(tem["type"].ToString() != Operation.TextInput.ToString())
                        {
                            preceded_op = preceded_op.Previous;
                            tem = (JObject)preceded_op;
                            if(tem == null)
                            {
                                tem_judge = false;
                                break;
                            }
                        }
                        if(tem_judge)
                            data = (string)tem["element"]["text"];
                    }
                }
                return data;
        }



        /// <summary>
        /// 键盘事件单独处理？
        /// </summary>
        /// <param name="current_event"></param>
        /// <returns></returns>
        public bool new_event_keyboard(JArray event_list) {
            if(event_list == null) return false;
            JObject current_event = (JObject)event_list.Last();
            if(current_event == null) return false;
            JObject last_event = new JObject();
            if(event_list.Count>1)
                last_event = (JObject)event_list.Last().Previous;
            JObject last_last_event = new JObject();
            if(event_list.Count>2)
                last_last_event= (JObject)event_list.Last().Previous.Previous;

            ///判断windowopen和windowclose
            if( last_event!=null && current_event["context"]!= null && current_event["context"]["windows_cnt"]!=null && last_event["context"]!= null && last_event["context"]["windows_cnt"] != null){
                 int last_cnt=int.Parse( last_event["context"]["windows_cnt"].ToString());
                 int cur_cnt=int.Parse( current_event["context"]["windows_cnt"].ToString());
                 if(last_cnt < cur_cnt)
                 {///windowopen
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowOpen.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("data", current_event["context"]);     //打开后的窗口
                    ((JObject)op_object["data"])["changed"]="add";
                     op_object.Add("top_window", last_event["top_window"]);
                     op_object.Add("context", last_event["context"]);
                     this.insert(op_object);
                 }    
                  else if(last_cnt > cur_cnt)
                  {///windowclose
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowClose.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("data", current_event["context"]);     //关闭后的窗口
                    ((JObject)op_object["data"])["changed"]="subtract";
                     op_object.Add("top_window", last_event["top_window"]);
                     op_object.Add("context", last_event["context"]);
                     this.insert(op_object);
                  }
                       
            }
            ///判断窗口切换
            for(int i=event_list.Count-2; i>=0; i--){
                 JObject cur_event = (JObject)event_list[i];
                //跳过所有tab
                 if(cur_event["type"].ToString()=="keyboard" && cur_event["keydata"].ToString() == "Tab"){
                      continue;
                 }
                 if(cur_event["type"].ToString()=="keyboard" && cur_event["keydata"].ToString() == "LMenu" && i > 0 
                    && event_list[i-1]!= null && event_list[i-1]["top_window"] !=null && event_list[i-1]["top_window"]["autoids"] !=null
                    && event_list[event_list.Count-2]["top_window"] !=null && event_list[event_list.Count-2]["top_window"]["autoids"] !=null
                    && event_list[i-1]["top_window"]["autoids"] != event_list[event_list.Count - 2]["top_window"]["autoids"]){
                    //找到了alt,比较两次topwindow不同
                     JObject op_object = new JObject();
                     op_object.Add("type", Operation.WindowFocusChange.ToString());
                     op_object.Add("timestamp_ms", event_list[i-1]["timestamp_ms"]);
                     op_object.Add("data", event_list[event_list.Count - 2]["top_window"]["autoids"]);     //切换后的窗口
                      op_object.Add("top_window", event_list[i-1]["top_window"]);
                     ((JObject)op_object["top_window"])["changed"]="true";
                      op_object.Add("context", event_list[i-1]["context"]);
                      this.insert(op_object);
                    } 
                 else
                    break;
            }
            if (current_event["keydata"].ToString() == "C" && current_event["keys"].ToString().Contains("LControlKey")) {
                // 复制
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("data", get_clickboard());
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                this.insert(op_object);

            } else if (current_event["keydata"].ToString() == "V" && current_event["keys"].ToString().Contains("LControlKey")) {
                // 粘贴
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                JArray element= new JArray();
                /*if (last_last_event["window"] != null && last_last_event["window"].HasValues && ((JObject)last_last_event["window"]).ContainsKey("selected") && last_last_event["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                    position += last_last_event["window"]["selected"]["pos"].ToString();
                }*/
                if (last_last_event["window"] != null && last_last_event["window"].HasValues && last_last_event["window"]["type"]!= null && last_last_event["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                    element=(JArray)last_last_event["window"]["element"];
                }
                //op_object.Add("position", position);
                op_object.Add("element", element);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                this.insert(op_object);
            } else if (current_event["keydata"].ToString() == "S" && current_event["keys"].ToString().Contains("LControlKey")) {
                // 保存
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Save.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                string data = "";
                if (((JObject)current_event["window"]).ContainsKey("name")) {
                    data = current_event["window"]["name"].ToString();
                }
                op_object.Add("data", data);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                this.insert(op_object);
            } else if (current_event["keydata"].ToString() == "Return" ) { 
                    //&& current_event["focused_element"] != null
                    //&& current_event["focused_element"]["type"] != null
                    //&& current_event["focused_element"]["type"].ToString() == "Button") {
                // 焦点在Button上的Enter键 = Click // todo:回车键
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Enter.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                this.insert(op_object);
            } else if (current_event["text_edited"].ToString() != "") { // 暂时无视enter换行键
                JObject text_edited = (JObject)current_event["text_edited"];
                if (text_edited.Property("original_text") != null) {
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.TextInput.ToString());
                    op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                    JObject element = new JObject();

                    string data = get_last_text();

                    element.Add("data", data);
                    element.Add("text", text_edited["text"]);
                    //element.Add("time", element_obj["time"]);

                    if (current_event.Property("window") != null) {
                        //Console.WriteLine("Has window!");
                        if (current_event["window"]["name"] != null
                            && (current_event["window"]["name"].ToString().Contains(".xlsx - Excel")
                            || current_event["window"]["name"].ToString().Contains(".xls - Excel"))) {
                            //Console.WriteLine("Excel!");
                            //op_object.Add("autoids", element_obj["window"]["element"]);
                            element.Add("autoids", current_event["window"]["element"]);
                        } else
                            element.Add("autoids", text_edited["autoids"]);
                    } else
                        element.Add("autoids", text_edited["autoids"]);
                    op_object.Add("data", text_edited["text"]);
                    op_object.Add("element", element);
                    op_object.Add("window", current_event["window"]);
                    op_object.Add("top_window", current_event["top_window"]);
                    op_object.Add("context", current_event["context"]);
                    this.insert(op_object);
                    //Console.WriteLine("new_event_edit: {0}", element_obj["text"].ToString());
                    check_merge();
                }
            }
            return true;
        }

        /*public bool window_focus_changed(JObject element_info, long timestamp_ms) {
            return true;
            if (op_list.HasValues) { 
                // 如果上一事件是WindowOpen就忽略
                JObject current_op = (JObject)op_list.Last();
                if (current_op["type"].ToString() == Operation.WindowOpen.ToString()) {
                    return true;
                }
                // 删除一次左键点击
                if (current_op["type"].ToString() == Operation.Click.ToString() ) {
                    op_list.Remove(current_op);
                }
                if (current_op["timestamp_ms"] != null)
                    timestamp_ms = (long)current_op["timestamp_ms"];
            }
            // 替换成切换窗口
            JObject op_object = new JObject();
            op_object.Add("type", Operation.WindowFocusChange.ToString());
            op_object.Add("timestamp_ms", timestamp_ms);
            op_object.Add("data", new JObject());
            JObject element = new JObject();
            JArray autoids = new JArray();
            autoids.Add(element_info);
            element.Add("autoids", autoids);
            op_object.Add("element", element);
            op_object.Add("top_window", current_op["data"]["top_window"]);
            op_object.Add("context", current_op["data"]["context"]);
            this.insert(op_object);
            return true;
        }*/

        /*public bool window_opened(JArray autoids,long timestamp_ms) {
            return true;
            JObject current_op = null;
            if (op_list.HasValues) {
                current_op = (JObject)op_list.Last();
                timestamp_ms = (long)current_op["timestamp_ms"];
            }
            JObject last_op_1 = null;
            if (current_op != null) {
                last_op_1 = (JObject)current_op.Previous;
            }

            JObject op_object = new JObject();
            op_object.Add("type", Operation.WindowOpen.ToString());
            op_object.Add("timestamp_ms", timestamp_ms);
            string path = "";
            Console.WriteLine(current_op);
            //记录path：双击方式
            if (current_op != null &&
            current_op["type"].ToString() == Operation.Event.ToString() &&
            current_op["data"]["type"].ToString() == "mouse" &&
            current_op["data"]["button"].ToString() == "Left" &&
            current_op["data"]["clicks"].ToString() == "2"){
            if (((JObject)current_op["data"]).ContainsKey("element") &&
                current_op["data"]["element"] != null &&
                ((JObject)current_op["data"]["element"]).ContainsKey("path")) { 
                path = current_op["data"]["element"]["path"].ToString(); //文件夹文件的路径
                if (path == "Desktop"){ //桌面文件的路径
                    if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text")){
                        path = path+"\\"+ current_op["data"]["focused_element"]["text"].ToString(); 
                    }
                    else path = "";
                }
            }
            }
            //记录path：单机+回车方式
            else if (current_op != null && current_op["type"].ToString() == Operation.Enter.ToString()
                && last_op_1 != null && last_op_1["type"].ToString() == Operation.Click.ToString()) {
            if (last_op_1["data"] != null) {
                path = last_op_1["data"].ToString(); //文件夹文件路径 & 桌面文件的路径
            }
            }
            else {
            return false; // 不符合规则
            }
            op_object.Add("data", path);
            JObject element = new JObject();
            element.Add("autoids", autoids);
            op_object.Add("element", element);

            // 删除重复的open
            if (current_op != null && 
                current_op["type"].ToString() == Operation.WindowOpen.ToString() &&
                current_op["data"].ToString() == op_object["data"].ToString() &&
                (Convert.ToInt64(current_op["timestamp_ms"]) - Convert.ToInt64(op_object["timestamp_ms"])) < 5000) {
                op_list.Remove(current_op);
                current_op = (JObject)op_list.Last();
            } else 
            // 如果上一事件是focuschanged也删掉上一次
            if (current_op != null &&
                current_op["type"].ToString() == Operation.WindowFocusChange.ToString() &&
                current_op["data"].ToString() == op_object["data"].ToString()) {
                op_list.Remove(current_op);
                current_op = (JObject)op_list.Last();
            }
            // 删除“正在打开”的WindowOpen操作
            if (current_op != null &&
                current_op["type"].ToString() == Operation.WindowOpen.ToString() &&
                current_op["data"].ToString().Contains("正在打开") &&
                (Convert.ToInt64(current_op["timestamp_ms"]) - Convert.ToInt64(op_object["timestamp_ms"])) < 5000)
            {
                op_list.Remove(current_op);
                current_op = (JObject)op_list.Last();
            }
            // 删除一次双击
            if (current_op != null &&
                current_op["type"].ToString() == Operation.Event.ToString() &&
                current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Left" &&
                current_op["data"]["clicks"].ToString() == "2")
            {
                op_list.Remove(current_op);
            }
            // 删除“打开方式”，删除“单击+回车”打开操作或“打开方式”打开操作中的“单击”
            else if (current_op != null &&
                     current_op["type"].ToString() == Operation.Click.ToString()) {
                if(autoids != null && autoids.Count > 0)
                {

                    JObject element_info = (JObject)autoids[0];
                    string data = element_info["name"].ToString();
                    // Console.WriteLine("name: {0}  {1}", data, current_op["autoids"][1]["name"].ToString());
                    //if (current_op["autoids"][1]["name"].ToString().Contains("打开方式")) {
                    //    while (current_op["autoids"][1]["name"].ToString().Contains("打开方式") 
                    //        || current_op["autoids"][0]["name"].ToString().Contains("打开方式"))
                    //    {
                    //        Console.WriteLine("000");
                    //        op_list.Remove(current_op);
                    //        if (op_list.HasValues)
                    //            current_op = (JObject)op_list.Last();
                    //        else
                    //            break;
                    //        if (current_op["type"].ToString() != Operation.Click.ToString() || !(current_op["autoids"].HasValues))    
                    //            break;
                    //    } 
                    //}
                    //if (current_op["autoids"].HasValues)
                    if (current_op.ContainsKey("element")
                        && ((JObject)current_op["element"]).ContainsKey("autoids")
                        && current_op["element"]["autoids"].Count() > 1
                        && data.Contains(current_op["element"]["autoids"][1]["name"].ToString()))
                    {
                        op_list.Remove(current_op);
                    }
                }
                
            }

            this.insert(op_object);
            return true;
        }
        */

        /*
        public bool window_closed(string window_info)
        {
            JObject current_op = null;
            if (op_list.HasValues) {
                current_op = (JObject)op_list.Last();
            }
            // 删除一次单击关闭?
            if (current_op != null &&
                current_op["type"].ToString() == Operation.Event.ToString() &&
                current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Left" &&
                current_op["data"]["clicks"].ToString() == "1" && 
                current_op["data"]["text"].ToString() == "关闭") {
                op_list.Remove(current_op);
            }

            JObject op_object = new JObject();
            op_object.Add("type", Operation.WindowClose.ToString());
            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
            op_object.Add("data", window_info);

            // 如果上一事件是focuschanged也删掉上一次
            //if (current_op != null &&
            //    current_op["type"].ToString() == Operation.WindowFocusChange.ToString() &&
            //    current_op["data"].ToString() == op_object["data"].ToString()) {
            //    op_list.Remove(current_op);
            //}

            this.insert(op_object);
            return true;
        }
        */

        /// <summary>
        /// 检查一下有没有可以merge成operation的event
        /// </summary>
        /// <returns></returns>
        private bool check_merge() {
            //Console.WriteLine(op_list);
            //try {
                JObject current_op = (JObject)op_list.Last();
                if (current_op == null) return true;
                JObject last_op_1 = new JObject();
                if(op_list.Count>1)
                   last_op_1 = (JObject)op_list.Last().Previous;
                //JObject last_op_2 = (JObject)op_list.Last.Previous.Previous;

                /// 判断Copy
                /// 检查此次操作是否为单击"复制",
                if (current_op["type"].ToString() == Operation.Event.ToString() &&  current_op["data"]["element"]!=null &&  current_op["data"]["element"]["text"]!=null &&
                    (current_op["data"]["element"]["text"].ToString().Contains("复制") || current_op["data"]["element"]["text"].ToString().Contains("Copy"))) {
                    /// 上次单击是否为右键按下，
                    if (last_op_1 != null && last_op_1["type"].ToString() == Operation.RightClick.ToString()) {
                        /// 如果是则记录为一次“copy”操作
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.Copy.ToString());
                        op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                        /// 获取复制内容
                        string data = "";
                        /*
                        if (last_op_1["data"]["window"]["type"].ToString() == "txt") {// || last_op_1["data"]["window"]["type"] == "word"
                            copy_data = last_op_1["data"]["window"]["selected"].ToString();
                        } else if (last_op_1["data"]["window"].HasValues && last_op_1["data"]["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                            copy_data = last_op_1["data"]["window"]["selected"]["value"].ToString();
                        }
                        */
                        data = get_clickboard();
                        op_object.Add("data", data);
                        op_object.Add("top_window", current_op["data"]["top_window"]);
                        op_object.Add("context", current_op["data"]["context"]);
                        /// 且删除前两次操作
                        op_list.Remove(current_op);
                        op_list.Remove(last_op_1);
                        this.insert(op_object);
                        return true;
                    }
                }

                /// 判断Paste
                /// 检查此次操作是否为单击"粘贴",
                if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"]!=null &&current_op["data"]["type"].ToString() == "mouse" && current_op["data"]["element"]!=null
                    && current_op["data"]["element"]["text"]!=null && (current_op["data"]["element"]["text"].ToString().Contains("粘贴") || current_op["data"]["element"]["text"].ToString().Contains("Paste"))) {
                /// 上次单击是否为右键按下，
                    if (last_op_1 != null && last_op_1["type"].ToString() == Operation.RightClick.ToString()) {
                        /// 如果是则记录为一次“paste”操作
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.Paste.ToString());
                        op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                        /// 获取复制内容
                        string paste_data = "";
                        /*
                        if (last_op_1["data"]["window"]["type"].ToString() == "txt") {// || last_op_1["data"]["window"]["type"] == "word"
                            paste_data = last_op_1["data"]["window"]["selected"].ToString();
                        }
                        */
                        if (last_op_1["data"]["window"].HasValues && last_op_1["data"]["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                            paste_data = last_op_1["data"]["window"]["selected"]["pos"].ToString();
                        }
                        op_object.Add("data", paste_data);
                        op_object.Add("top_window", current_op["data"]["top_window"]);
                        op_object.Add("context", current_op["data"]["context"]);
                        /// 且删除前两次操作
                        op_list.Remove(current_op);
                        op_list.Remove(last_op_1);
                        this.insert(op_object);
                        return true;
                    }
                }

                /// 判断DoubleClick
                /// 检查此次操作元素非空
                /*
                if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                    current_op["data"]["button"].ToString() == "Left" && current_op["data"]["clicks"].ToString() == "2") {
                    if (current_op["data"]["element"].ToString() != "") {
                    
                    }
                }*/

                ///判断WindowOpen
                if(current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["context"]!=null)
                {
                    if(current_op["data"]["context"]["changed"].ToString() == "add")
                    {
                         JObject op_object = new JObject();
                         op_object.Add("type", Operation.WindowOpen.ToString());
                         op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                         op_object.Add("data", current_op["data"]["context"]);     //打开后的窗口
                         if(last_op_1["type"].ToString() == Operation.Event.ToString()) { 
                             op_object.Add("top_window", last_op_1["data"]["top_window"]); //打开前的topwindow、context
                             op_object.Add("context", last_op_1["data"]["context"]);  
                         }
                        else{
                                op_object.Add("top_window", last_op_1["top_window"]);
                                op_object.Add("context", last_op_1["context"]);
                        }
                         //删除倒数第二次操作
                         op_list.Remove(last_op_1);
                         this.insert(op_object);
                         return true;
                    }    
                }

                ///判断WindowFocusChanged
                ///click导致的WindowFocusChanged
                if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                    current_op["data"]["button"].ToString() == "Left" && current_op["data"]["clicks"].ToString() == "1")
                {
                    if (current_op["data"]["top_window"]["changed"].ToString() == "true" && current_op["data"]["context"]["changed"].ToString() == "false")
                    {
                         JObject op_object = new JObject();
                         op_object.Add("type", Operation.WindowFocusChange.ToString());
                         op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                         op_object.Add("data", current_op["data"]["top_window"]["autoids"]);
                         op_object.Add("top_window", current_op["data"]["top_window"]);
                         op_object.Add("context", current_op["data"]["context"]);
                         op_list.Remove(current_op);
                         this.insert(op_object);
                         return true;
                    }
                }


                /// 判断Click
                if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                    current_op["data"]["button"].ToString() == "Left" && current_op["data"]["clicks"].ToString() == "1") {
                    /// 检查此次操作元素非空
                    if (current_op["data"]["element"].HasValues && current_op["data"]["element"]["text"]!=null) {
                        if (current_op["data"]["element"]["text"].ToString().Contains("关闭") || current_op["data"]["element"]["text"].ToString().Contains("Close")) {
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.WindowClose.ToString());
                            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                            op_object.Add("data", new JObject());
                            JObject element = new JObject();
                            JArray autoids = new JArray();
                            if(current_op["data"]!= null && current_op["data"]["window"]!= null && current_op["data"]["window"]["autoids"]!= null)
                            {
                                autoids.Add(current_op["data"]["window"]["autoids"]);
                                element.Add("autoids", autoids);
                            }
                            op_object.Add("element",element);
                            op_list.Remove(current_op);
                            op_object.Add("top_window", current_op["data"]["top_window"]);
                            op_object.Add("context", current_op["data"]["context"]);
                            this.insert(op_object);
                            return true;
                        } else {
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.Click.ToString());
                            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                            if (current_op["data"]["element"]["path"] != null)
                            {
                                string path=current_op["data"]["element"]["path"].ToString();
                                if (path == "Desktop"){ //桌面文件的路径
                                    if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text")){
                                        path =current_op["data"]["focused_element"]["text"].ToString(); 
                                    }  
                                    else path=""; 
                                }
                                op_object.Add("data",path);
                            } 
                            else   
                                op_object.Add("data", new JObject());
                            if (current_op["data"]["element"]["autoids"].HasValues) {
                                JObject element = new JObject();
                                element.Add("autoids", current_op["data"]["element"]["autoids"]);
                                op_object.Add("element", element);
                            }
                            op_list.Remove(current_op);
                            op_object.Add("top_window", current_op["data"]["top_window"]);
                            op_object.Add("context", current_op["data"]["context"]);
                            this.insert(op_object);
                            return true;
                        }
                    }
                }

                /// 判断Edit
                /// 检查此次操作和上次操作均为Edit
                if (current_op["type"].ToString() == Operation.TextInput.ToString() && last_op_1["type"].ToString() == Operation.TextInput.ToString()) {
                    // Excel中的特殊情况？
                    //if (current_op["autoids"][0]["name"].ToString() == "编辑项目" 
                    //    && current_op["autoids"][0]["autoid"].ToString() == "")
                    //    op_list.Remove(current_op);
                    //else
                    bool flag = true;
                    if (current_op["element"]["autoids"].HasValues && last_op_1["element"]["autoids"].HasValues) {
                        JObject current_autoids = new JObject();
                        JObject last_autoids = new JObject();
                        current_autoids = (JObject)current_op["element"]["autoids"][0];
                        last_autoids = (JObject)last_op_1["element"]["autoids"][0];
                        while (current_autoids != null && last_autoids != null) {
                            if ((current_autoids["autoid"].ToString() == last_autoids["autoid"].ToString())
                                && (current_autoids["name"].ToString() == last_autoids["name"].ToString())
                                && (current_autoids["classname"].ToString() == last_autoids["classname"].ToString())) {
                                //Console.WriteLine("compare: {0}, {1}", current_autoids["autoid"].ToString(), last_autoids["autoid"].ToString());
                                current_autoids = (JObject)current_autoids.Next;
                                last_autoids = (JObject)last_autoids.Next;
                            } else { flag = false; break; }
                        }

                    } else flag = false;
                    if (flag) {
                        //Console.WriteLine("remove edit: 0{0}, 1{1}", last_op_1["element"]["text"].ToString(),current_op["element"]["text"].ToString());
                        op_list.Remove(last_op_1);
                    }
                    return true;
                }

                ///判断RightClick
                if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                    current_op["data"]["button"].ToString() == "Right")
                {
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.RightClick.ToString());
                    op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    if (current_op["data"]["element"]["autoids"].HasValues && current_op["data"]["element"]["path"].ToString()!="Desktop") {
                    //非桌面元素使用element的autoids
                        JObject element = new JObject();
                        element.Add("autoids", current_op["data"]["element"]["autoids"]);
                        op_object.Add("element", element);
                        op_object.Add("data", new JObject());
                    }
                   else if (current_op["data"]["element"]["path"] != null)
                   {//桌面元素使用路径，若找不到则为""
                        string path=current_op["data"]["element"]["path"].ToString();
                        if (path == "Desktop"){ 
                            if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text") && current_op["data"]["focused_element"]["text"].ToString()!=""){
                                path = current_op["data"]["focused_element"]["text"].ToString(); 
                            }  
                            else path="";
                        }
                        op_object.Add("data",path);
                        op_object.Add("element", new JObject());
                   } 
                    op_list.Remove(current_op);
                    this.insert(op_object);
                }
            //} catch (InvalidOperationException) { }
            return true;
        }


        //重命名时的处理
        public void OnRenamed(Object source, FileSystemEventArgs e) {
            // 过滤无关文件（如日志文件）
            // 获取rename文件所在文件夹路径
            
            string[] tmp = e.FullPath.Split('\\');
            tmp[tmp.Length - 1] = "";
            string file_dir = string.Join("\\", tmp);
            //Console.WriteLine(file_dir);

            //获取当前操作所在文件夹路径（向前找3个operation）
            string current_dir = null;
            JObject current_op = null;
            if (op_list.Count > 0) current_op = (JObject)op_list.Last();
            JObject last_op_1 = null;
            if (op_list.Count > 1) last_op_1 = (JObject)current_op.Previous;
            JObject last_op_2 = null;
            if (op_list.Count > 2) last_op_2 = (JObject)last_op_1.Previous;
            if (current_op != null && current_op.ContainsKey("window") && current_op["window"].HasValues && (string)current_op["window"]["path"] != "null") {
                current_dir = (string)current_op["window"]["path"];
            } else if (last_op_1 != null && last_op_1.ContainsKey("window") && last_op_1["window"].HasValues && (string)last_op_1["window"]["path"] != "null") {
                current_dir = (string)last_op_1["window"]["path"];
            } else if (last_op_2 != null && last_op_2.ContainsKey("window") && last_op_2["window"].HasValues && (string)last_op_2["window"]["path"] != "null") {
                current_dir = (string)last_op_2["window"]["path"];
            }
            current_dir += '\\';
            //Console.WriteLine(current_dir);
            
            // 如果不一致就过滤
            if (current_dir == null || current_dir != file_dir) return;

            
            /*

            /// 上次单击空白或者回车
            if ((current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["element"].ToString().Contains("") ) 
                || (current_op["type"].ToString() == Operation.Return.ToString()))
            {
                /// 上次操作是否为重命名
                if (last_op_1["type"].ToString() == Operation.Rename.ToString())
                {
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    this.insert(op_object);
                }
                /// 上次操作是否为两次单击
                else if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                (current_op["data"]["clicks"].ToString().Contains("2")))
                {
                    ;
                }
            }
            */

            // 添加op_object
            JObject op_object = new JObject();
            op_object.Add("type", Operation.Rename.ToString());
            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
            op_object.Add("data", e.FullPath);
            op_object.Add("top_window", current_op["data"]["top_window"]);
            op_object.Add("context", current_op["data"]["context"]);
            this.insert(op_object);
        }


        string get_clickboard() {
            // GetDataObject获取当前剪贴板上的数据
            IDataObject data = Clipboard.GetDataObject();
            string text = "";
            // 将数据与指定的格式进行匹配，返回bool
            if (data.GetDataPresent(DataFormats.Text)) {
                // GetData检索数据并指定一个格式
                text = (string)data.GetData(DataFormats.Text);
            }
            return text;
            /*
            else if (data.GetDataPresent(typeof(Bitmap))) {
                Bitmap map = (Bitmap)data.GetData(typeof(Bitmap));//将图片数据存到位图中
                //this.pictureBox1.Image = map;//显示
                map.Save(@"C:\a.bmp");//保存图片
            }
            */

        }

    }


}
