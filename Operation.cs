<<<<<<< HEAD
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

using System.Threading;

namespace WinEvents {
    enum Operation { Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MulitSelect, Drag, Move }
    class OperationList {
        public List<JObject> op_list = null;
        public readonly List<JObject> event_list = null;
        public Thread thread = null;
        public int event_num = -1;
        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        int buffer_len = 100; //每buffer_len个item清空一次
        int safe_len = 50; // 过safe_len个item后前面的不再改动
        Form1 form = null;

        public OperationList(Form1 _form, ref List<JObject> _event_list, String _op_file_path) {
            form = _form;
            op_sw = File.CreateText(_op_file_path);
            op_json = new JsonTextWriter(op_sw);
            op_json.Formatting = Formatting.Indented;
            op_list = new List<JObject>();

            event_list = _event_list;
            thread = new Thread(run);
            thread.Start();
        }

        public void run() {
            int tail = 0;
            op_json.WriteStartArray();
            while (event_num == -1 || tail < event_num) {
                // check eventlist
                if (event_list.Count > tail && ((JObject)event_list[tail]).ContainsKey("uncomplete") && (int)event_list[tail]["uncomplete"] == 0) {
                    if (event_list[tail]["type"].ToString() == "mouse" || event_list[tail]["type"].ToString() == "mouse_up")
                        new_event(event_list, tail);
                    else if (event_list[tail]["type"].ToString() == "keyboard") {
                        new_event_keyboard(event_list, tail);
                    }
                    tail += 1;
                

                    //Console.WriteLine(op_list.Count);

                    if (op_list.Count > buffer_len + safe_len) {
                        for (int i = 0; i < buffer_len; i++) {
                            if (op_list[i]["type"].ToString() != Operation.Event.ToString()) {
                                op_list[i].WriteTo(op_json);
                                op_json.Flush();
                            }
                            
                        }
                        List<JObject> rest = new List<JObject>();
                        for (int i = buffer_len; i < op_list.Count; i++) {
                            rest.Add(op_list[i]);
                        }
                        op_list.Clear();
                        op_list = rest;
                    }
                }

                Thread.Sleep(50);
                
            }
            //Clear();
            //op_list.WriteTo(op_json);
            //op_json.Flush();
            for (int i = 0; i < op_list.Count; i++) {
                if (op_list[i]["type"].ToString() != Operation.Event.ToString()) {
                    op_list[i].WriteTo(op_json);
                    op_json.Flush();
                }
            }
            op_json.WriteEndArray();
            op_sw.Close();
        }

        public bool remove_last() {
            op_list.Remove(op_list.Last());
            return true;
        }

        public void Clear() {
            List<JObject> new_list = new List<JObject>();
            foreach (JObject obj in op_list) {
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
            //op_list[i].AddAfterSelf(new_op);
            op_list.Insert(i+1, new_op);

            return true;
        }

        public void new_event(List<JObject> event_list, int tail) {
            if (event_list == null) return;

            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;

            JObject last_event = null;
            if (tail > 1)
                last_event = (JObject)event_list[tail - 1];

            JObject op_object = new JObject();
            op_object.Add("type", Operation.Event.ToString());
            op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
            op_object.Add("data", current_event);

            if (last_event != null) {
                // 判断topwindow是否变化
                 if(current_event["top_window"]!= null && last_event["top_window"]!= null && current_event["top_window"]["handle"] != null 
                    && last_event["top_window"]["handle"] != null && current_event["top_window"]["handle"].ToString()!= last_event["top_window"]["handle"].ToString())
                    {
                        ((JObject)op_object["data"]["top_window"])["changed"]="true";
                    }
                    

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
            return;
        }

        //获取上一条textInput中element的text内容
        //目前只在new_event_edit中使用
        //根据autoids判断是否为同一个编辑栏
        public string get_last_text(JObject element_obj)
        {
            string data = "";
            var preceded_op = op_list.Last();
            if((JObject)preceded_op != null) { 
                JObject tem = (JObject)preceded_op;
                string autoID = "";
                
                //获取当前element的autoID
                if (element_obj.Property("window") != null)
                {
                    //Console.WriteLine("Has window!");
                    if (element_obj["window"]["name"] != null
                        && (element_obj["window"]["name"].ToString().Contains(".xlsx - Excel")
                        || element_obj["window"]["name"].ToString().Contains(".xls - Excel")))
                    {
                        autoID = element_obj["window"]["element"].ToString();
                    }
                    else
                        autoID = element_obj["autoids"].ToString();
                }
                else
                    autoID = element_obj["autoids"].ToString();


                if(tem["type"].ToString() == Operation.TextInput.ToString() 
                    && tem["element"]["autoids"].ToString() == autoID)
                {
                    //如果和前一个op的autoID相同同时也是textinput事件，则沿用前一个的data
                    data = (string)tem["element"]["data"];
                }
                else
                {
                    //向前找前一个和它autoID相同的textinput的记录下来的内容
                    int ptr = op_list.Count - 1;
                    bool tem_judge = true;
                    while(tem["type"].ToString() != Operation.TextInput.ToString() 
                        || tem["element"]["autoids"].ToString() != autoID)
                    {
                        ptr -= 1;
                        if(ptr >= 0) {
                            tem = op_list[ptr];
                            tem_judge = false;
                            break; 
                        }
                    }
                    if(tem_judge)
                        data = (string)tem["element"]["text"];
                    else
                        data = "";
                }
            }
            return data;
        }
        
        ///新增event时判断alt-tab切换窗口
        /*public bool check_alt_tab(JArray event_list, int tail)
        {   
            if(event_list.Count < 2 || tail < 1)
               return false;
            JObject current_event = (JObject)event_list[tail];
            JObject last_event = (JObject)event_list[tail - 1];
            if(current_event == null || last_event == null) 
                return false;
            ///判断窗口切换
            if((current_event["type"].ToString() != "keyboard" || current_event["keydata"].ToString() != "Tab") 
                && last_event["type"].ToString() == "keyboard" && last_event["keydata"].ToString() == "Tab")//判断当前不是tab,上一次是tab
            {
                 for(int i = tail - 1; i >= 0; i --){
                     JObject cur_event = (JObject)event_list[i];
                    //跳过所有tab
                     if(cur_event["type"].ToString() == "keyboard" && cur_event["keydata"].ToString() == "Tab"){ 
                          continue;
                     }
                     if(cur_event["type"].ToString() == "keyboard" && cur_event["keydata"].ToString() == "LMenu" && i > 0 
                        && event_list[i-1]!= null && event_list[i-1]["top_window"] !=null && event_list[i-1]["top_window"]["autoids"] !=null
                        && current_event["top_window"] !=null &&  current_event["top_window"]["autoids"] !=null
                        && event_list[i-1]["top_window"]["autoids"] !=  current_event["top_window"]["autoids"]){
                        //找到了alt,比较两次topwindow不同
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", event_list[i-1]["timestamp_ms"]);
                        op_object.Add("data", current_event["top_window"]["autoids"]);     //切换后的窗口
                        op_object.Add("top_window", event_list[i-1]["top_window"]);
                        op_object.Add("context", event_list[i-1]["context"]);
                        op_object.Add("focused_element", event_list[i - 1]["focused_element"]);
                        this.insert(op_object);
                        return true;                       
                     } 
                     else
                        break;
                 }
            }
            return false;
        }*/

        /// <summary>
        /// 键盘事件单独处理？
        /// </summary>
        /// <param name="event_list"></param>
        /// <returns></returns>
        public void new_event_keyboard(List<JObject> event_list, int tail) {
            
            if (event_list == null) return;
            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;
            JObject last_event = null;
            if (tail > 0)
                last_event = (JObject)event_list[tail - 1];

            //System.Diagnostics.Debug.WriteLine(current_event["keydata"].ToString());

            ///判断windowopen和windowclose
            if (last_event != null && current_event["context"]!= null && current_event["context"]["windows_cnt"] != null && last_event["context"] != null && last_event["context"]["windows_cnt"] != null){
                 int last_cnt = int.Parse( last_event["context"]["windows_cnt"].ToString());
                 int cur_cnt = int.Parse( current_event["context"]["windows_cnt"].ToString());
                 if(last_cnt < cur_cnt)
                 {///windowopen
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowOpen.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("data", current_event["context"]);     //打开后的窗口
                    ((JObject)op_object["data"])["changed"]="add";
                    op_object.Add("top_window", last_event["top_window"]);
                    op_object.Add("context", last_event["context"]);
                    op_object.Add("focused_element", last_event["focused_element"]);
                    //操作的参数
                    JObject param = new JObject();
                    for (int i=0; i< ((JArray)current_event["context"]["windows_list"]).Count; i++){
                        if(! ((JArray)last_event["context"]["windows_list"]).Contains(current_event["context"]["windows_list"][i])){
                            param.Add("window", current_event["context"]["windows_list"][i]);
                            break;
                        }
                    }
                    op_object.Add("param", param);
                    //
                    this.insert(op_object);
                 }    
                else if(last_cnt > cur_cnt) {///windowclose
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowClose.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("data", current_event["context"]);     //关闭后的窗口
                    ((JObject)op_object["data"])["changed"]="subtract";
                    op_object.Add("top_window", last_event["top_window"]);
                    op_object.Add("context", last_event["context"]);
                    op_object.Add("focused_element", last_event["focused_element"]);
                    this.insert(op_object);
                }
            }
            // 判断topwindow是否变化
            if (last_event != null && current_event["top_window"]!= null && last_event["top_window"]!= null && current_event["top_window"]["handle"] != null 
            && last_event["top_window"]["handle"] != null && current_event["top_window"]["handle"].ToString()!= last_event["top_window"]["handle"].ToString())
            {
                ((JObject)current_event["top_window"])["changed"]="true";
            }

            if (current_event["keydata"].ToString() == "Tab" || current_event["keydata"].ToString() == "Capital" || current_event["keydata"].ToString() == "LShiftKey" || current_event["keydata"].ToString() == "LControlKey" || current_event["keydata"].ToString() == "LWin" || current_event["keydata"].ToString() == "LMenu" || current_event["keydata"].ToString() == "RMenu" || current_event["keydata"].ToString() == "RControlKey" || current_event["keydata"].ToString() == "RWin" || current_event["keydata"].ToString() == "Left" || current_event["keydata"].ToString() == "Up" || current_event["keydata"].ToString() == "Down" || current_event["keydata"].ToString() == "Right" || current_event["keydata"].ToString() == "RShiftKey" || current_event["keydata"].ToString() == "Back" || current_event["keydata"].ToString() == "Delete" || current_event["keydata"].ToString() == "F1" || current_event["keydata"].ToString() == "F2" || current_event["keydata"].ToString() == "F3" || current_event["keydata"].ToString() == "F4" || current_event["keydata"].ToString() == "F5" || current_event["keydata"].ToString() == "F6" || current_event["keydata"].ToString() == "F7" || current_event["keydata"].ToString() == "F8" || current_event["keydata"].ToString() == "F9" || current_event["keydata"].ToString() == "F10" || current_event["keydata"].ToString() == "F11" || current_event["keydata"].ToString() == "F12")
            {
                JObject op_object = new JObject();
                op_object.Add("type", Operation.FunctionKey.ToString());
                op_object.Add("keydata", current_event["keydata"]);
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                 //操作的参数
                JObject param = new JObject();
                if(current_event["focused_element"]!= null)
                    param.Add("focused_element", current_event["focused_element"]);
                else
                     param.Add("focused_element", new JObject());
                op_object.Add("param", param);
                //
                this.insert(op_object);
            }
            else if (current_event["keydata"].ToString() == "C" && current_event["keys"].ToString().Contains("Control")) {
                // 复制
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                //操作的参数
                JObject param = new JObject();
                 if(current_event["focused_element"]!=null)
                    param.Add("element", current_event["focused_element"]);
                else
                     param.Add("element", new JObject());
                param.Add("text", current_event["focused_element"]["text"]);
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } 
            else if (current_event["keydata"].ToString() == "V" && current_event["keys"].ToString().Contains("Control")) {
                // 粘贴
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("element", (JObject)current_event["focused_element"]);
                // 获取粘贴内容
                string paste_data = "";
                JArray clipboard = (JArray)current_event["clipboard"];
                if (clipboard != null && clipboard.Count > 0) {
                    paste_data = clipboard[0].ToString();
                }
                op_object.Add("data", paste_data);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                 //操作的参数
                JObject param = new JObject();
                 if(current_event["focused_element"]!=null)
                    param.Add("element", current_event["focused_element"]);
                else
                     param.Add("element", new JObject());
                param.Add("text", paste_data);
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } 
            else if (current_event["keydata"].ToString() == "S" && current_event["keys"].ToString().Contains("Control")) {
                // 保存
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Save.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                 //操作的参数
                JObject param = new JObject();
                if(current_event["top_window"]!=null && current_event["top_window"]["autoids"]!=null && ((JArray)current_event["top_window"]["autoids"]).Count > 0)
                    param.Add("window", current_event["top_window"]["autoids"][0]);
                else
                     param.Add("window", new JObject());
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } 
            else if (current_event["keydata"].ToString() == "Return") { 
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
                op_object.Add("focused_element", current_event["focused_element"]);
                this.insert(op_object);
            } 
            else if (current_event["text_edited"] != null) { // 暂时无视enter换行键
                JObject text_edited = (JObject)current_event["text_edited"];
                if (text_edited.Property("original_text") != null) {
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.TextInput.ToString());
                    op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                    JObject element = new JObject();

                    //string data = get_last_text();
                    string data = get_last_text((JObject)current_event["text_edited"]);

                    element.Add("data", data);
                    element.Add("text", text_edited["text"]);
                    //element.Add("text", current_event["text_edited"]["text"]);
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
                    op_object.Add("focused_element", current_event["focused_element"]);
                     //操作的参数
                    JObject param = new JObject();
                     if(element!=null)
                        param.Add("element", element);
                    else
                         param.Add("element", new JObject());
                    param.Add("text", text_edited["text"]);
                    op_object.Add("param", param);
                    //
                    this.insert(op_object);
                    //Console.WriteLine("new_event_edit: {0}", element_obj["text"].ToString());
                }
                
            }
            check_merge();
            return;
        }

        /// <summary>
        /// 检查一下有没有可以merge成operation的event
        /// </summary>
        /// <returns></returns>
        private bool check_merge() {
            JObject current_op = op_list.Last();
            if (current_op == null) return true;
            JObject last_op_1 = null;
            if (op_list.Count > 1)
                last_op_1 = op_list[op_list.Count - 2];
            //JObject last_op_2 = (JObject)op_list.Last.Previous.Previous;

            /// 补充上一个TextInput的内容
            if (last_op_1 != null && last_op_1["type"].ToString() == Operation.TextInput.ToString() && current_op["type"].ToString() != Operation.TextInput.ToString()) {
                if (current_op["type"].ToString() == Operation.Event.ToString()) {
                    last_op_1["data"] = current_op["data"]["focused_element"]["text"];
                } else {
                    last_op_1["data"] = current_op["focused_element"]["text"];
                }
            }

            /// 判断Copy
            /// 检查此次操作是否为单击"复制",
            if (current_op["type"].ToString() == Operation.Event.ToString() &&  current_op["data"]["element"] != null &&  current_op["data"]["element"]["text"] != null &&
                (current_op["data"]["element"]["text"].ToString().Contains("复制") || current_op["data"]["element"]["text"].ToString().Contains("Copy"))) {
                /// 上次单击是否为右键按下，
                if (last_op_1 != null && last_op_1["type"].ToString() == Operation.RightClick.ToString()) {
                    /// 如果是则记录为一次“copy”操作
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.Copy.ToString());
                    op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                    op_object.Add("element", last_op_1["focused_element"]);
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                    //操作的参数
                    JObject param = new JObject();
                     if(last_op_1["focused_element"]!=null)
                        param.Add("element", last_op_1["focused_element"]);
                    else
                         param.Add("element", new JObject());
                    param.Add("text", last_op_1["focused_element"]["text"]);
                    op_object.Add("param", param);
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    this.insert(op_object);
                    return true;
                }
            }
            if (current_op["type"].ToString() == Operation.Copy.ToString() || current_op["type"].ToString() == Operation.Save.ToString() ||
                current_op["type"].ToString() == Operation.Paste.ToString())
                if (last_op_1 != null && last_op_1["type"].ToString() == Operation.FunctionKey.ToString() &&
                    (last_op_1["keydata"].ToString() == "LControlKey" || last_op_1["keydata"].ToString() == "LControlKey"))
                {
                    op_list.Remove(last_op_1);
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
                    string paste_data = "";
                    JArray clipboard = (JArray)last_op_1["clipboard"];
                    if (clipboard != null && clipboard.Count > 0) {
                        paste_data = clipboard[0].ToString();
                    }
                    op_object.Add("data", paste_data);
                    op_object.Add("element", last_op_1["focused_element"]);
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                     //操作的参数
                    JObject param = new JObject();
                     if(last_op_1["focused_element"]!=null)
                        param.Add("element", last_op_1["focused_element"]);
                    else
                         param.Add("element", new JObject());
                    param.Add("text", paste_data);
                    op_object.Add("param", param);
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    this.insert(op_object);
                    return true;
                }
            }

            ///判断WindowOpen（对倒数第二个操作处理）
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["context"] != null && last_op_1 != null) {
                if (current_op["data"]["context"]["changed"].ToString() == "add" && last_op_1["type"].ToString() == Operation.DoubleClick.ToString()) {
                    if (last_op_1.ContainsKey("operation")) {
                        last_op_1["operation"] = Operation.WindowOpen.ToString();
                    } else {
                        last_op_1.Add("operation", Operation.WindowOpen.ToString());
                    }
                    /*
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowOpen.ToString());
                    op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                    op_object.Add("data", current_op["data"]["context"]);     //打开后的窗口
                    if (last_op_1["type"].ToString() == Operation.Event.ToString()) { 
                        op_object.Add("top_window", last_op_1["data"]["top_window"]); //打开前的topwindow、context
                        op_object.Add("context", last_op_1["data"]["context"]);  
                    } else {
                        op_object.Add("top_window", last_op_1["top_window"]);
                        op_object.Add("context", last_op_1["context"]);
                    }
                    /// 替换倒数第二次操作
                    op_list.Remove(last_op_1);
                    this.insert(op_object);
                    */
                }
                ///判断focuschange（鼠标事件记录的）
                if (current_op["data"]["top_window"]["changed"].ToString() == "true" && current_op["data"]["context"]["changed"].ToString() == "false" && last_op_1["type"].ToString() != Operation.WindowFocusChange.ToString()) {
                    //特判：点击任务栏，直接type改为focuschange
                    if(last_op_1["type"].ToString() == Operation.Click.ToString() && ((JArray)last_op_1["element"]["autoids"]).Count>1 
                        && last_op_1["element"]["autoids"][1]["classname"].ToString() == "MSTaskListWClass" && last_op_1["element"]["autoids"][1]["controltype"].ToString() == "50021"){
                        last_op_1["type"]=Operation.WindowFocusChange.ToString();
                        try{
                             last_op_1["top_window"]["changed"] = "false";
                        }
                        catch { }   
                    }
                    //一般情况：新插入一个focuschange操作
                    else{
                         JObject op_object = new JObject();
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                        op_object.Add("data", last_op_1["data"]);
                        op_object.Add("element", last_op_1["element"]);
                        op_object.Add("top_window", last_op_1["top_window"]);
                        try{
                             op_object["top_window"]["changed"] = "false";
                        }
                        catch { }   
                        op_object.Add("context", last_op_1["context"]);
                        op_object.Add("focused_element", last_op_1["focused_element"]);
                        this.insert(op_object);
                    }
                }
            }

            ///判断focuschange（键盘事件记录的）
            if (current_op["type"].ToString() != Operation.Event.ToString()){
                if (current_op["top_window"]["changed"].ToString() == "true" && current_op["context"]["changed"].ToString() == "false") {
                     JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowFocusChange.ToString());
                    op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                    op_object.Add("data", last_op_1["data"]);
                    op_object.Add("element", last_op_1["element"]);
                    op_object.Add("top_window", last_op_1["top_window"]);
                    try{
                        op_object["top_window"]["changed"] = "false";
                    }
                    catch { }   
                    op_object.Add("context", last_op_1["context"]);
                    op_object.Add("focused_element", last_op_1["focused_element"]);
                    this.insert(op_object);
                }
            }

            ///合并alt-tab
            if (last_op_1!= null && last_op_1["type"].ToString() == Operation.FunctionKey.ToString() && last_op_1["keydata"].ToString() == "Tab" 
                && !(current_op["type"].ToString() == Operation.FunctionKey.ToString() && current_op["keydata"].ToString() == "Tab") ) { 
                //判断当前不是tab,上一次是tab
                //如果前面有连续的tab，删掉前面操作的focuschange
                int del_count =0;//需要删除的操作个数
                for(int i = op_list.Count() - 3; i >= 0; i --){
                    JObject this_event = (JObject)op_list[i];
                    //跳过所有tab和focuschange
                    if(this_event!=null && this_event["type"].ToString() == Operation.FunctionKey.ToString() && this_event["keydata"].ToString() == "Tab"){
                        del_count++;
                        continue;
                    }
                    if(this_event!=null && this_event["type"].ToString() == Operation.WindowFocusChange.ToString()){
                        del_count++;
                        continue;
                    }
                     //找到了alt,比较两次topwindow不同,则插入focuschange
                    if(this_event != null && this_event["type"].ToString()==Operation.FunctionKey.ToString() && this_event["keydata"].ToString() == "LMenu" 
                        && this_event["top_window"] !=null && this_event["top_window"]["autoids"] !=null){
                        del_count++;
                        if (current_op["type"].ToString() != Operation.Event.ToString()){
                            if(current_op["top_window"] !=null &&  current_op["top_window"]["autoids"] !=null && this_event["top_window"]["autoids"] != current_op["top_window"]["autoids"]){
                                 JObject op_object = new JObject();
                                 op_object.Add("type", Operation.WindowFocusChange.ToString());
                                 op_object.Add("timestamp_ms", this_event["timestamp_ms"]);
                                 op_object.Add("data", current_op["top_window"]);     //切换后的窗口
                                 op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                 op_object.Add("context", this_event["context"]);
                                 this.insert(op_object);
                                //删除之前alt、所有tab和focuschange
                                 for(int j = 0;j< del_count+1;j++)
                                 {
                                       op_list.Remove((JObject)op_list[i]);
                                 }
                                 op_list.Remove(last_op_1);
                            }
                        }
                        else{
                            if(current_op["data"]["top_window"] !=null &&  current_op["data"]["top_window"]["autoids"] !=null && this_event["top_window"]["autoids"] != current_op["data"]["top_window"]["autoids"]){
                                 JObject op_object = new JObject();
                                 op_object.Add("type", Operation.WindowFocusChange.ToString());
                                 op_object.Add("timestamp_ms", this_event["timestamp_ms"]);
                                 op_object.Add("data", current_op["data"]["top_window"]);     //切换后的窗口
                                 op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                 op_object.Add("context", this_event["context"]);
                                 this.insert(op_object);
                                 //删除之前alt、所有tab和focuschange
                                 for(int j = 0;j< del_count+1; j++)
                                 {
                                        op_list.Remove((JObject)op_list[i]);
                                 }
                                 op_list.Remove(last_op_1);
                            }
                        }
                    }
                }
            }

            /// 判断Click
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" && current_op["data"]["button"].ToString() == "Left") {
                /// Left Click 单击
                if (current_op["data"]["clicks"].ToString() == "1") {
                    /// 检查此次操作元素非空
                    if (current_op["data"]["element"].HasValues && current_op["data"]["element"]["text"] != null) {
                        if (current_op["data"]["element"]["text"].ToString().Contains("关闭") || current_op["data"]["element"]["text"].ToString().Contains("Close")) {
                            /// WindowClose
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.Click.ToString());
                            current_op.Add("operation", Operation.WindowClose.ToString());
                            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                            op_object.Add("data", new JObject());
                            op_object.Add("element", current_op["data"]["element"]);
                            op_object.Add("top_window", current_op["data"]["top_window"]);
                            op_object.Add("context", current_op["data"]["context"]);
                            op_object.Add("focused_element", current_op["data"]["focused_element"]);
                            op_list.Remove(current_op);
                            this.insert(op_object);
                            return true;
                        } else {
                            /// Click
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.Click.ToString());
                            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                            //bool isDesktop = false;
                            if (current_op["data"]["element"]["path"] != null) {
                                string path = current_op["data"]["element"]["path"].ToString();
                                if (path == "Desktop") { //桌面文件的路径
                                    //isDesktop=true;
                                    //op_object.Add("element", current_op["data"]["focused_element"]);
                                    if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text")) {
                                        path = current_op["data"]["focused_element"]["text"].ToString();
                                    } else path = "";
                                }
                                op_object.Add("data", path);
                            } else op_object.Add("data", new JObject());
                            //if (!isDesktop){
                            op_object.Add("element", current_op["data"]["element"]);
                            //}  
                            op_object.Add("top_window", current_op["data"]["top_window"]);
                            op_object.Add("context", current_op["data"]["context"]);
                            op_object.Add("focused_element", current_op["data"]["focused_element"]);
                            op_object.Add("x", current_op["data"]["x"]);
                            op_object.Add("y", current_op["data"]["y"]);

                            op_list.Remove(current_op);
                            //操作的参数
                            JObject param = new JObject();
                             if(current_op["data"]["element"]!=null)
                                param.Add("element", current_op["data"]["element"]);
                            else
                                param.Add("element", new JObject());
                            op_object.Add("param", param);
                            //
                            this.insert(op_object);
                            return true;
                        }
                    }
                } else if (current_op["data"]["clicks"].ToString() == "2") { 
                    /// Double Click
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.DoubleClick.ToString());
                    op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                    ///bool isDesktop = false;
                    if (current_op["data"]["element"]["path"] != null) {
                        string path = current_op["data"]["element"]["path"].ToString();
                        if (path == "Desktop") { //桌面文件的路径
                            //isDesktop=true;
                            //op_object.Add("element", current_op["data"]["focused_element"]);
                            if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text")) {
                                path = current_op["data"]["focused_element"]["text"].ToString();
                            } else path = "";
                        }
                        op_object.Add("data", path);
                    } else
                        op_object.Add("data", new JObject());
                    //if (!isDesktop){
                    op_object.Add("element", current_op["data"]["element"]);
                    //}  
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                    //操作的参数
                    JObject param = new JObject();
                    if(current_op["data"]["element"]!=null)
                        param.Add("element", current_op["data"]["element"]);
                    else
                        param.Add("element", new JObject());
                    op_object.Add("param", param);
                    //
                    op_list.Remove(current_op);
                    this.remove_last();
                    this.insert(op_object);
                    return true;
                }
            }

            /// 判断TextInput
            /// 检查此次操作和上次操作均为TextInput
            form.append_info(current_op["type"].ToString() +", "+ last_op_1["type"].ToString());
            if (last_op_1 != null && current_op["type"].ToString() == Operation.TextInput.ToString() && last_op_1["type"].ToString() == Operation.TextInput.ToString()) {
                //Console.WriteLine("merge textinput");
                form.append_info("merge textinput");
                // Excel中的特殊情况？
                //if (current_op["autoids"][0]["name"].ToString() == "编辑项目" 
                //    && current_op["autoids"][0]["autoid"].ToString() == "")
                //    op_list.Remove(current_op);
                //else
                bool flag = true;
                /*
                if (current_op["element"]["autoids"].HasValues && last_op_1["element"]["autoids"].HasValues) {
                    JObject current_autoids = new JObject();
                    JObject last_autoids = new JObject();
                    current_autoids = (JObject)current_op["element"]["autoids"][0];
                    last_autoids = (JObject)last_op_1["element"]["autoids"][0];
                    while (current_autoids != null && last_autoids != null) {
                        if ((current_autoids["autoid"].ToString() == last_autoids["autoid"].ToString())
                            && (current_autoids["name"].ToString().Trim(new char[] { '*' }) == last_autoids["name"].ToString().Trim(new char[] { '*' }))
                            && (current_autoids["classname"].ToString() == last_autoids["classname"].ToString())) {
                            //文件名不能包含*
                            //Console.WriteLine("compare: {0}, {1}", current_autoids["autoid"].ToString(), last_autoids["autoid"].ToString());
                            current_autoids = (JObject)current_autoids.Next;
                            last_autoids = (JObject)last_autoids.Next;
                        } else { flag = false; break; }
                    }

                } else flag = false;
                */
                if (flag) {
                    //Console.WriteLine("remove edit: 0{0}, 1{1}", last_op_1["element"]["text"].ToString(),current_op["element"]["text"].ToString());
                    current_op["element"] = last_op_1["element"];
                    op_list.Remove(last_op_1);
                }
                return true;
            }

            ///判断RightClick
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Right"){
                JObject op_object = new JObject();
                op_object.Add("type", Operation.RightClick.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("element", current_op["data"]["element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                op_object.Add("clipboard", current_op["data"]["clipboard"]);
                op_object.Add("focused_element", current_op["data"]["focused_element"]);
                if (current_op["data"]["element"]["path"] != null)
                {//桌面元素data记录路径，若找不到则为""
                    string path=current_op["data"]["element"]["path"].ToString();
                    if (path == "Desktop"){ 
                        if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text") && current_op["data"]["focused_element"]["text"].ToString()!=""){
                            path = current_op["data"]["focused_element"]["text"].ToString(); 
                        }  
                        else path="";
                    }
                    op_object.Add("data",path);
                } 
                else
                    op_object.Add("data", new JObject());
                //操作的参数
                JObject param = new JObject();
                if(current_op["data"]["element"]!=null)
                    param.Add("element", current_op["data"]["element"]);
                else
                    param.Add("element", new JObject());
                op_object.Add("param", param);
                //
                op_list.Remove(current_op);
                this.insert(op_object);
            }

            //判断MiddleClick
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Middle"){
                JObject op_object = new JObject();
                op_object.Add("type", Operation.MiddleClick.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("element", current_op["data"]["element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                op_object.Add("clipboard", current_op["data"]["clipboard"]);
                op_object.Add("delta", current_op["data"]["delta"]);
                if (current_op["data"]["element"]["path"] != null)
                {//桌面元素data记录路径，若找不到则为""
                    string path=current_op["data"]["element"]["path"].ToString();
                    if (path == "Desktop"){ 
                        if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text") && current_op["data"]["focused_element"]["text"].ToString()!=""){
                            path = current_op["data"]["focused_element"]["text"].ToString(); 
                        }  
                        else path="";
                    }
                    op_object.Add("data",path);
                } 
                else
                    op_object.Add("data", new JObject());
                op_list.Remove(current_op);
                this.insert(op_object);
            }

            //根据鼠标抬起判断多选
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse_up" && current_op["data"]["button"].ToString() == "Left") {
                //while (!(last_op_1["type"].ToString() == Operation.Event.ToString() && last_op_1["data"]["type"].ToString() == "mouse" && last_op_1["data"]["button"].ToString() == "Left"))
                if (op_list.Count > 1)
                    last_op_1 = op_list[op_list.Count - 2];
                //if (last_op_1 != null && last_op_1["x"] != null && last_op_1["y"] != null) {
                    //if ((last_op_1["x"].ToString() != current_op["data"]["x"].ToString()) || (last_op_1["y"].ToString() != current_op["data"]["y"].ToString())) {
                        JObject op_object = new JObject();
                        //TODO 划分三种语义 MulitSelect Drag Move
                        if (current_op["data"]["element"]["path"].ToString() == last_op_1["element"]["path"].ToString() && last_op_1["element"]["path"].ToString() != "")
                            op_object.Add("type", Operation.MulitSelect.ToString());
=======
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

using System.Threading;

namespace WinEvents {
    enum Operation { Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MulitSelect, Drag, Move }
    class OperationList {
        public List<JObject> op_list = null;
        public readonly List<JObject> event_list = null;
        public Thread thread = null;
        public int event_num = -1;
        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        int buffer_len = 100; //每buffer_len个item清空一次
        int safe_len = 50; // 过safe_len个item后前面的不再改动
        Form1 form = null;

        public OperationList(Form1 _form, ref List<JObject> _event_list, String _op_file_path) {
            form = _form;
            op_sw = File.CreateText(_op_file_path);
            op_json = new JsonTextWriter(op_sw);
            op_json.Formatting = Formatting.Indented;
            op_list = new List<JObject>();

            event_list = _event_list;
            thread = new Thread(run);
            thread.Start();
        }

        public void run() {
            int tail = 0;
            op_json.WriteStartArray();
            while (event_num == -1 || tail < event_num) {
                // check eventlist
                if (event_list.Count > tail && ((JObject)event_list[tail]).ContainsKey("uncomplete") && (int)event_list[tail]["uncomplete"] == 0) {
                    if (event_list[tail]["type"].ToString() == "mouse" || event_list[tail]["type"].ToString() == "mouse_up")
                        new_event(event_list, tail);
                    else if (event_list[tail]["type"].ToString() == "keyboard") {
                        new_event_keyboard(event_list, tail);
                    }
                    tail += 1;
                

                    //Console.WriteLine(op_list.Count);

                    if (op_list.Count > buffer_len + safe_len) {
                        for (int i = 0; i < buffer_len; i++) {
                            if (op_list[i]["type"].ToString() != Operation.Event.ToString()) {
                                op_list[i].WriteTo(op_json);
                                op_json.Flush();
                            }
                            
                        }
                        List<JObject> rest = new List<JObject>();
                        for (int i = buffer_len; i < op_list.Count; i++) {
                            rest.Add(op_list[i]);
                        }
                        op_list.Clear();
                        op_list = rest;
                    }
                }

                Thread.Sleep(50);
                
            }
            //Clear();
            //op_list.WriteTo(op_json);
            //op_json.Flush();
            for (int i = 0; i < op_list.Count; i++) {
                if (op_list[i]["type"].ToString() != Operation.Event.ToString()) {
                    op_list[i].WriteTo(op_json);
                    op_json.Flush();
                }
            }
            op_json.WriteEndArray();
            op_sw.Close();
        }

        public bool remove_last() {
            op_list.Remove(op_list.Last());
            return true;
        }

        public void Clear() {
            List<JObject> new_list = new List<JObject>();
            foreach (JObject obj in op_list) {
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
            //op_list[i].AddAfterSelf(new_op);
            op_list.Insert(i+1, new_op);

            return true;
        }

        public void new_event(List<JObject> event_list, int tail) {
            if (event_list == null) return;

            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;

            JObject last_event = null;
            if (tail > 1)
                last_event = (JObject)event_list[tail - 1];

            JObject op_object = new JObject();
            op_object.Add("type", Operation.Event.ToString());
            op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
            op_object.Add("data", current_event);

            if (last_event != null) {
                // 判断topwindow是否变化
                 if(current_event["top_window"]!= null && last_event["top_window"]!= null && current_event["top_window"]["handle"] != null 
                    && last_event["top_window"]["handle"] != null && current_event["top_window"]["handle"].ToString()!= last_event["top_window"]["handle"].ToString())
                    {
                        ((JObject)op_object["data"]["top_window"])["changed"]="true";
                    }
                    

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
            return;
        }

        //获取上一条textInput中element的text内容
        //目前只在new_event_edit中使用
        //根据autoids判断是否为同一个编辑栏
        public string get_last_text(JObject element_obj)
        {
            string data = "";
            var preceded_op = op_list.Last();
            if((JObject)preceded_op != null) { 
                JObject tem = (JObject)preceded_op;
                string autoID = "";
                
                //获取当前element的autoID
                if (element_obj.Property("window") != null)
                {
                    //Console.WriteLine("Has window!");
                    if (element_obj["window"]["name"] != null
                        && (element_obj["window"]["name"].ToString().Contains(".xlsx - Excel")
                        || element_obj["window"]["name"].ToString().Contains(".xls - Excel")))
                    {
                        autoID = element_obj["window"]["element"].ToString();
                    }
                    else
                        autoID = element_obj["autoids"].ToString();
                }
                else
                    autoID = element_obj["autoids"].ToString();


                if(tem["type"].ToString() == Operation.TextInput.ToString() 
                    && tem["element"]["autoids"].ToString() == autoID)
                {
                    //如果和前一个op的autoID相同同时也是textinput事件，则沿用前一个的data
                    data = (string)tem["element"]["data"];
                }
                else
                {
                    //向前找前一个和它autoID相同的textinput的记录下来的内容
                    int ptr = op_list.Count - 1;
                    bool tem_judge = true;
                    while(tem["type"].ToString() != Operation.TextInput.ToString() 
                        || tem["element"]["autoids"].ToString() != autoID)
                    {
                        ptr -= 1;
                        if(ptr >= 0) {
                            tem = op_list[ptr];
                            tem_judge = false;
                            break; 
                        }
                    }
                    if(tem_judge)
                        data = (string)tem["element"]["text"];
                    else
                        data = "";
                }
            }
            return data;
        }
        
        ///新增event时判断alt-tab切换窗口
        /*public bool check_alt_tab(JArray event_list, int tail)
        {   
            if(event_list.Count < 2 || tail < 1)
               return false;
            JObject current_event = (JObject)event_list[tail];
            JObject last_event = (JObject)event_list[tail - 1];
            if(current_event == null || last_event == null) 
                return false;
            ///判断窗口切换
            if((current_event["type"].ToString() != "keyboard" || current_event["keydata"].ToString() != "Tab") 
                && last_event["type"].ToString() == "keyboard" && last_event["keydata"].ToString() == "Tab")//判断当前不是tab,上一次是tab
            {
                 for(int i = tail - 1; i >= 0; i --){
                     JObject cur_event = (JObject)event_list[i];
                    //跳过所有tab
                     if(cur_event["type"].ToString() == "keyboard" && cur_event["keydata"].ToString() == "Tab"){ 
                          continue;
                     }
                     if(cur_event["type"].ToString() == "keyboard" && cur_event["keydata"].ToString() == "LMenu" && i > 0 
                        && event_list[i-1]!= null && event_list[i-1]["top_window"] !=null && event_list[i-1]["top_window"]["autoids"] !=null
                        && current_event["top_window"] !=null &&  current_event["top_window"]["autoids"] !=null
                        && event_list[i-1]["top_window"]["autoids"] !=  current_event["top_window"]["autoids"]){
                        //找到了alt,比较两次topwindow不同
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", event_list[i-1]["timestamp_ms"]);
                        op_object.Add("data", current_event["top_window"]["autoids"]);     //切换后的窗口
                        op_object.Add("top_window", event_list[i-1]["top_window"]);
                        op_object.Add("context", event_list[i-1]["context"]);
                        op_object.Add("focused_element", event_list[i - 1]["focused_element"]);
                        this.insert(op_object);
                        return true;                       
                     } 
                     else
                        break;
                 }
            }
            return false;
        }*/

        /// <summary>
        /// 键盘事件单独处理？
        /// </summary>
        /// <param name="event_list"></param>
        /// <returns></returns>
        public void new_event_keyboard(List<JObject> event_list, int tail) {
            
            if (event_list == null) return;
            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;
            JObject last_event = null;
            if (tail > 0)
                last_event = (JObject)event_list[tail - 1];

            //System.Diagnostics.Debug.WriteLine(current_event["keydata"].ToString());

            ///判断windowopen和windowclose
            if (last_event != null && current_event["context"]!= null && current_event["context"]["windows_cnt"] != null && last_event["context"] != null && last_event["context"]["windows_cnt"] != null){
                 int last_cnt = int.Parse( last_event["context"]["windows_cnt"].ToString());
                 int cur_cnt = int.Parse( current_event["context"]["windows_cnt"].ToString());
                 if(last_cnt < cur_cnt)
                 {///windowopen
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowOpen.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("data", current_event["context"]);     //打开后的窗口
                    ((JObject)op_object["data"])["changed"]="add";
                    op_object.Add("top_window", last_event["top_window"]);
                    op_object.Add("context", last_event["context"]);
                    op_object.Add("focused_element", last_event["focused_element"]);
                    //操作的参数
                    JObject param = new JObject();
                    for (int i=0; i< ((JArray)current_event["context"]["windows_list"]).Count; i++){
                        if(! ((JArray)last_event["context"]["windows_list"]).Contains(current_event["context"]["windows_list"][i])){
                            param.Add("window", current_event["context"]["windows_list"][i]);
                            break;
                        }
                    }
                    op_object.Add("param", param);
                    //
                    this.insert(op_object);
                 }    
                else if(last_cnt > cur_cnt) {///windowclose
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowClose.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("data", current_event["context"]);     //关闭后的窗口
                    ((JObject)op_object["data"])["changed"]="subtract";
                    op_object.Add("top_window", last_event["top_window"]);
                    op_object.Add("context", last_event["context"]);
                    op_object.Add("focused_element", last_event["focused_element"]);
                    this.insert(op_object);
                }
            }
            // 判断topwindow是否变化
            if (last_event != null && current_event["top_window"]!= null && last_event["top_window"]!= null && current_event["top_window"]["handle"] != null 
            && last_event["top_window"]["handle"] != null && current_event["top_window"]["handle"].ToString()!= last_event["top_window"]["handle"].ToString())
            {
                ((JObject)current_event["top_window"])["changed"]="true";
            }

            if (current_event["keydata"].ToString() == "Tab" || current_event["keydata"].ToString() == "Capital" || current_event["keydata"].ToString() == "LShiftKey" || current_event["keydata"].ToString() == "LControlKey" || current_event["keydata"].ToString() == "LWin" || current_event["keydata"].ToString() == "LMenu" || current_event["keydata"].ToString() == "RMenu" || current_event["keydata"].ToString() == "RControlKey" || current_event["keydata"].ToString() == "RWin" || current_event["keydata"].ToString() == "Left" || current_event["keydata"].ToString() == "Up" || current_event["keydata"].ToString() == "Down" || current_event["keydata"].ToString() == "Right" || current_event["keydata"].ToString() == "RShiftKey" || current_event["keydata"].ToString() == "Back" || current_event["keydata"].ToString() == "Delete" || current_event["keydata"].ToString() == "F1" || current_event["keydata"].ToString() == "F2" || current_event["keydata"].ToString() == "F3" || current_event["keydata"].ToString() == "F4" || current_event["keydata"].ToString() == "F5" || current_event["keydata"].ToString() == "F6" || current_event["keydata"].ToString() == "F7" || current_event["keydata"].ToString() == "F8" || current_event["keydata"].ToString() == "F9" || current_event["keydata"].ToString() == "F10" || current_event["keydata"].ToString() == "F11" || current_event["keydata"].ToString() == "F12")
            {
                JObject op_object = new JObject();
                op_object.Add("type", Operation.FunctionKey.ToString());
                op_object.Add("keydata", current_event["keydata"]);
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                 //操作的参数
                JObject param = new JObject();
                if(current_event["focused_element"]!= null)
                    param.Add("focused_element", current_event["focused_element"]);
                else
                     param.Add("focused_element", new JObject());
                op_object.Add("param", param);
                //
                this.insert(op_object);
            }
            else if (current_event["keydata"].ToString() == "C" && current_event["keys"].ToString().Contains("Control")) {
                // 复制
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                //操作的参数
                JObject param = new JObject();
                 if(current_event["focused_element"]!=null)
                    param.Add("element", current_event["focused_element"]);
                else
                     param.Add("element", new JObject());
                param.Add("text", current_event["focused_element"]["text"]);
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } 
            else if (current_event["keydata"].ToString() == "V" && current_event["keys"].ToString().Contains("Control")) {
                // 粘贴
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("element", (JObject)current_event["focused_element"]);
                // 获取粘贴内容
                string paste_data = "";
                JArray clipboard = (JArray)current_event["clipboard"];
                if (clipboard != null && clipboard.Count > 0) {
                    paste_data = clipboard[0].ToString();
                }
                op_object.Add("data", paste_data);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                 //操作的参数
                JObject param = new JObject();
                 if(current_event["focused_element"]!=null)
                    param.Add("element", current_event["focused_element"]);
                else
                     param.Add("element", new JObject());
                param.Add("text", paste_data);
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } 
            else if (current_event["keydata"].ToString() == "S" && current_event["keys"].ToString().Contains("Control")) {
                // 保存
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Save.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                 //操作的参数
                JObject param = new JObject();
                if(current_event["top_window"]!=null && current_event["top_window"]["autoids"]!=null && ((JArray)current_event["top_window"]["autoids"]).Count > 0)
                    param.Add("window", current_event["top_window"]["autoids"][0]);
                else
                     param.Add("window", new JObject());
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } 
            else if (current_event["keydata"].ToString() == "Return") { 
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
                op_object.Add("focused_element", current_event["focused_element"]);
                this.insert(op_object);
            } 
            else if (current_event["text_edited"] != null) { // 暂时无视enter换行键
                JObject text_edited = (JObject)current_event["text_edited"];
                if (text_edited.Property("original_text") != null) {
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.TextInput.ToString());
                    op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                    JObject element = new JObject();

                    //string data = get_last_text();
                    string data = get_last_text((JObject)current_event["text_edited"]);

                    element.Add("data", data);
                    element.Add("text", text_edited["text"]);
                    //element.Add("text", current_event["text_edited"]["text"]);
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
                    op_object.Add("focused_element", current_event["focused_element"]);
                     //操作的参数
                    JObject param = new JObject();
                     if(element!=null)
                        param.Add("element", element);
                    else
                         param.Add("element", new JObject());
                    param.Add("text", text_edited["text"]);
                    op_object.Add("param", param);
                    //
                    this.insert(op_object);
                    //Console.WriteLine("new_event_edit: {0}", element_obj["text"].ToString());
                }
                
            }
            check_merge();
            return;
        }

        /// <summary>
        /// 检查一下有没有可以merge成operation的event
        /// </summary>
        /// <returns></returns>
        private bool check_merge() {
            JObject current_op = op_list.Last();
            if (current_op == null) return true;
            JObject last_op_1 = null;
            if (op_list.Count > 1)
                last_op_1 = op_list[op_list.Count - 2];
            //JObject last_op_2 = (JObject)op_list.Last.Previous.Previous;

            /// 补充上一个TextInput的内容
            if (last_op_1 != null && last_op_1["type"].ToString() == Operation.TextInput.ToString() && current_op["type"].ToString() != Operation.TextInput.ToString()) {
                if (current_op["type"].ToString() == Operation.Event.ToString()) {
                    last_op_1["data"] = current_op["data"]["focused_element"]["text"];
                } else {
                    last_op_1["data"] = current_op["focused_element"]["text"];
                }
            }

            /// 判断Copy
            /// 检查此次操作是否为单击"复制",
            if (current_op["type"].ToString() == Operation.Event.ToString() &&  current_op["data"]["element"] != null &&  current_op["data"]["element"]["text"] != null &&
                (current_op["data"]["element"]["text"].ToString().Contains("复制") || current_op["data"]["element"]["text"].ToString().Contains("Copy"))) {
                /// 上次单击是否为右键按下，
                if (last_op_1 != null && last_op_1["type"].ToString() == Operation.RightClick.ToString()) {
                    /// 如果是则记录为一次“copy”操作
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.Copy.ToString());
                    op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                    op_object.Add("element", last_op_1["focused_element"]);
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                    //操作的参数
                    JObject param = new JObject();
                     if(last_op_1["focused_element"]!=null)
                        param.Add("element", last_op_1["focused_element"]);
                    else
                         param.Add("element", new JObject());
                    param.Add("text", last_op_1["focused_element"]["text"]);
                    op_object.Add("param", param);
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    this.insert(op_object);
                    return true;
                }
            }
            if (current_op["type"].ToString() == Operation.Copy.ToString() || current_op["type"].ToString() == Operation.Save.ToString() ||
                current_op["type"].ToString() == Operation.Paste.ToString())
                if (last_op_1 != null && last_op_1["type"].ToString() == Operation.FunctionKey.ToString() &&
                    (last_op_1["keydata"].ToString() == "LControlKey" || last_op_1["keydata"].ToString() == "LControlKey"))
                {
                    op_list.Remove(last_op_1);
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
                    string paste_data = "";
                    JArray clipboard = (JArray)last_op_1["clipboard"];
                    if (clipboard != null && clipboard.Count > 0) {
                        paste_data = clipboard[0].ToString();
                    }
                    op_object.Add("data", paste_data);
                    op_object.Add("element", last_op_1["focused_element"]);
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                     //操作的参数
                    JObject param = new JObject();
                     if(last_op_1["focused_element"]!=null)
                        param.Add("element", last_op_1["focused_element"]);
                    else
                         param.Add("element", new JObject());
                    param.Add("text", paste_data);
                    op_object.Add("param", param);
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    this.insert(op_object);
                    return true;
                }
            }

            ///判断WindowOpen（对倒数第二个操作处理）
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["context"] != null && last_op_1 != null) {
                if (current_op["data"]["context"]["changed"].ToString() == "add") {
                    if (last_op_1.ContainsKey("operation")) {
                        last_op_1["operation"] = Operation.WindowOpen.ToString();
                    } else {
                        last_op_1.Add("operation", Operation.WindowOpen.ToString());
                    }
                    /*
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowOpen.ToString());
                    op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                    op_object.Add("data", current_op["data"]["context"]);     //打开后的窗口
                    if (last_op_1["type"].ToString() == Operation.Event.ToString()) { 
                        op_object.Add("top_window", last_op_1["data"]["top_window"]); //打开前的topwindow、context
                        op_object.Add("context", last_op_1["data"]["context"]);  
                    } else {
                        op_object.Add("top_window", last_op_1["top_window"]);
                        op_object.Add("context", last_op_1["context"]);
                    }
                    /// 替换倒数第二次操作
                    op_list.Remove(last_op_1);
                    this.insert(op_object);
                    */
                }
                ///判断focuschange（鼠标事件记录的）
                if (current_op["data"]["top_window"]["changed"].ToString() == "true" && current_op["data"]["context"]["changed"].ToString() == "false" && last_op_1["type"].ToString() != Operation.WindowFocusChange.ToString()) {
                    //特判：点击任务栏，直接type改为focuschange
                    if(last_op_1["type"].ToString() == Operation.Click.ToString() && ((JArray)last_op_1["element"]["autoids"]).Count>1 
                        && last_op_1["element"]["autoids"][1]["classname"].ToString() == "MSTaskListWClass" && last_op_1["element"]["autoids"][1]["controltype"].ToString() == "50021"){
                        last_op_1["type"]=Operation.WindowFocusChange.ToString();
                        try{
                             last_op_1["top_window"]["changed"] = "false";
                        }
                        catch { }   
                    }
                    //一般情况：新插入一个focuschange操作
                    else{
                        if(last_op_1["type"].ToString() == Operation.Event.ToString()){
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.WindowFocusChange.ToString());
                            op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                            if(last_op_1["data"]["element"]!=null && last_op_1["data"]["element"]["path"]!=null && last_op_1["data"]["element"]["path"].ToString() == "Desktop")
                                 op_object.Add("data", "Desktop");   //桌面特殊记录
                            else
                                op_object.Add("data", current_op["data"]["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                            op_object.Add("element", last_op_1["data"]["element"]);
                            op_object.Add("top_window", last_op_1["data"]["top_window"]);
                            try{
                                if(op_object["data"]["top_window"] != null && ((JObject)op_object["data"]["top_window"]).ContainsKey("changed"))
                                    op_object["data"]["top_window"]["changed"] = "false";
                            }
                            catch { }   
                            op_object.Add("context", last_op_1["data"]["context"]);
                            op_object.Add("focused_element", last_op_1["data"]["focused_element"]);
                             //操作的参数
                            JObject param = new JObject();
                            param.Add("window",current_op["data"]["top_window"]);
                            op_object.Add("param", param);
                            this.insert(op_object);
                        }
                        else{
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.WindowFocusChange.ToString());
                            op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                             if(last_op_1["element"]!=null && last_op_1["element"]["path"]!=null && last_op_1["element"]["path"].ToString() == "Desktop")
                                 op_object.Add("data", "Desktop");   //桌面特殊记录
                            else
                                op_object.Add("data", current_op["data"]["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                            op_object.Add("element", last_op_1["element"]);
                            op_object.Add("top_window", last_op_1["top_window"]);
                            try{
                                 op_object["top_window"]["changed"] = "false";
                            }
                            catch { }   
                            op_object.Add("context", last_op_1["context"]);
                            op_object.Add("focused_element", last_op_1["focused_element"]);
                             //操作的参数
                            JObject param = new JObject();
                            param.Add("window",current_op["data"]["top_window"]);
                            op_object.Add("param", param);
                            this.insert(op_object);
                        }
                         
                    }
                }
            }

            ///判断focuschange（键盘事件记录的）
            if (current_op["type"].ToString() != Operation.Event.ToString()){
                if (current_op["top_window"]["changed"].ToString() == "true" && current_op["context"]["changed"].ToString() == "false") {
                     if(last_op_1["type"].ToString() == Operation.Event.ToString()){
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                        if(last_op_1["data"]["element"]!=null && last_op_1["data"]["element"]["path"]!=null && last_op_1["data"]["element"]["path"].ToString() == "Desktop")
                            op_object.Add("data", "Desktop");   //桌面特殊记录
                        else
                            op_object.Add("data", current_op["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                        op_object.Add("element", last_op_1["data"]["element"]);
                        op_object.Add("top_window", last_op_1["data"]["top_window"]);
                        try{
                             if(op_object["data"]["top_window"] != null && ((JObject)op_object["data"]["top_window"]).ContainsKey("changed"))
                                op_object["data"]["top_window"]["changed"] = "false";
                        }
                        catch { }   
                        op_object.Add("context", last_op_1["data"]["context"]);
                        op_object.Add("focused_element", last_op_1["data"]["focused_element"]);
                         //操作的参数
                        JObject param = new JObject();
                        param.Add("window",current_op["top_window"]);
                        op_object.Add("param", param);
                        this.insert(op_object);
                     }
                    else{
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                        if(last_op_1["element"] != null && last_op_1["element"]["path"]!= null && last_op_1["element"]["path"].ToString() == "Desktop")
                            op_object.Add("data", "Desktop");   //桌面特殊记录
                        else
                            op_object.Add("data", current_op["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                        op_object.Add("element", last_op_1["element"]);
                        op_object.Add("top_window", last_op_1["top_window"]);
                        try{
                            op_object["top_window"]["changed"] = "false";
                        }
                        catch { }   
                        op_object.Add("context", last_op_1["context"]);
                        op_object.Add("focused_element", last_op_1["focused_element"]);
                         //操作的参数
                        JObject param = new JObject();
                        param.Add("window",current_op["top_window"]);
                        op_object.Add("param", param);
                        this.insert(op_object);
                    }
                }
            }

            ///合并alt-tab
            if (last_op_1!= null && last_op_1["type"].ToString() == Operation.FunctionKey.ToString() && last_op_1["keydata"].ToString() == "Tab" 
                && !(current_op["type"].ToString() == Operation.FunctionKey.ToString() && current_op["keydata"].ToString() == "Tab") ) { 
                //判断当前不是tab,上一次是tab
                //如果前面有连续的tab，删掉前面操作的focuschange
                int del_count =0;//需要删除的操作个数
                for(int i = op_list.Count() - 3; i >= 0; i --){
                    JObject this_event = (JObject)op_list[i];
                    //跳过所有tab和focuschange
                    if(this_event!=null && this_event["type"].ToString() == Operation.FunctionKey.ToString() && this_event["keydata"].ToString() == "Tab"){
                        del_count++;
                        continue;
                    }
                    if(this_event!=null && this_event["type"].ToString() == Operation.WindowFocusChange.ToString()){
                        del_count++;
                        continue;
                    }
                     //找到了alt,比较两次topwindow不同,则插入focuschange
                    if(this_event != null && this_event["type"].ToString()==Operation.FunctionKey.ToString() && this_event["keydata"].ToString() == "LMenu" 
                        && this_event["top_window"] !=null && this_event["top_window"]["autoids"] !=null){
                        del_count++;
                        if (current_op["type"].ToString() != Operation.Event.ToString()){
                            if(current_op["top_window"] !=null &&  current_op["top_window"]["autoids"] !=null && this_event["top_window"]["autoids"] != current_op["top_window"]["autoids"]){
                                 JObject op_object = new JObject();
                                 op_object.Add("type", Operation.WindowFocusChange.ToString());
                                 op_object.Add("timestamp_ms", this_event["timestamp_ms"]);
                                 op_object.Add("data", current_op["top_window"]["autoids"]);     //切换后的窗口
                                 op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                 op_object.Add("context", this_event["context"]);
                                 //操作的参数
                                JObject param = new JObject();
                                param.Add("window",current_op["top_window"]);
                                op_object.Add("param", param);
                                 this.insert(op_object);
                                //删除之前alt、所有tab和focuschange
                                 for(int j = 0;j< del_count+1;j++)
                                 {
                                       op_list.Remove((JObject)op_list[i]);
                                 }
                                 op_list.Remove(last_op_1);
                            }
                        }
                        else{
                            if(current_op["data"]["top_window"] !=null &&  current_op["data"]["top_window"]["autoids"] !=null && this_event["top_window"]["autoids"] != current_op["data"]["top_window"]["autoids"]){
                                 JObject op_object = new JObject();
                                 op_object.Add("type", Operation.WindowFocusChange.ToString());
                                 op_object.Add("timestamp_ms", this_event["timestamp_ms"]);
                                 op_object.Add("data", current_op["data"]["top_window"]["autoids"]);     //切换后的窗口
                                 op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                 op_object.Add("context", this_event["context"]);
                                 //操作的参数
                                 JObject param = new JObject();
                                 param.Add("window",current_op["data"]["top_window"]);
                                 op_object.Add("param", param);
                                 this.insert(op_object);
                                 //删除之前alt、所有tab和focuschange
                                 for(int j = 0;j< del_count+1; j++)
                                 {
                                        op_list.Remove((JObject)op_list[i]);
                                 }
                                 op_list.Remove(last_op_1);
                            }
                        }
                    }
                }
            }

            /// 判断Click
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" && current_op["data"]["button"].ToString() == "Left") {
                /// Left Click 单击
                if (current_op["data"]["clicks"].ToString() == "1") {
                    /// 检查此次操作元素非空
                    if (current_op["data"]["element"].HasValues && current_op["data"]["element"]["text"] != null) {
                        if (current_op["data"]["element"]["text"].ToString().Contains("关闭") || current_op["data"]["element"]["text"].ToString().Contains("Close")) {
                            /// WindowClose
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.Click.ToString());
                            current_op.Add("operation", Operation.WindowClose.ToString());
                            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                            op_object.Add("data", new JObject());
                            op_object.Add("element", current_op["data"]["element"]);
                            op_object.Add("top_window", current_op["data"]["top_window"]);
                            op_object.Add("context", current_op["data"]["context"]);
                            op_object.Add("focused_element", current_op["data"]["focused_element"]);
                            op_list.Remove(current_op);
                            this.insert(op_object);
                            return true;
                        } else {
                            /// Click
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.Click.ToString());
                            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                            //bool isDesktop = false;
                            if (current_op["data"]["element"]["path"] != null) {
                                string path = current_op["data"]["element"]["path"].ToString();
                                if (path == "Desktop") { //桌面文件的路径
                                    //isDesktop=true;
                                    //op_object.Add("element", current_op["data"]["focused_element"]);
                                    if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text")) {
                                        path = current_op["data"]["focused_element"]["text"].ToString();
                                    } else path = "";
                                }
                                op_object.Add("data", path);
                            } else op_object.Add("data", new JObject());
                            //if (!isDesktop){
                            op_object.Add("element", current_op["data"]["element"]);
                            //}  
                            op_object.Add("top_window", current_op["data"]["top_window"]);
                            op_object.Add("context", current_op["data"]["context"]);
                            op_object.Add("focused_element", current_op["data"]["focused_element"]);
                            op_object.Add("x", current_op["data"]["x"]);
                            op_object.Add("y", current_op["data"]["y"]);

                            op_list.Remove(current_op);
                            //操作的参数
                            JObject param = new JObject();
                             if(current_op["data"]["element"]!=null)
                                param.Add("element", current_op["data"]["element"]);
                            else
                                param.Add("element", new JObject());
                            op_object.Add("param", param);
                            //
                            this.insert(op_object);
                            return true;
                        }
                    }
                } else if (current_op["data"]["clicks"].ToString() == "2") { 
                    /// Double Click
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.DoubleClick.ToString());
                    op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                    ///bool isDesktop = false;
                    if (current_op["data"]["element"]["path"] != null) {
                        string path = current_op["data"]["element"]["path"].ToString();
                        if (path == "Desktop") { //桌面文件的路径
                            //isDesktop=true;
                            //op_object.Add("element", current_op["data"]["focused_element"]);
                            if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text")) {
                                path = current_op["data"]["focused_element"]["text"].ToString();
                            } else path = "";
                        }
                        op_object.Add("data", path);
                    } else
                        op_object.Add("data", new JObject());
                    //if (!isDesktop){
                    op_object.Add("element", current_op["data"]["element"]);
                    //}  
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                    if(((JObject)current_op["data"]).ContainsKey("operation"))
                         op_object.Add("operation", current_op["data"]["operation"]);
                    //操作的参数
                    JObject param = new JObject();
                    if(current_op["data"]["element"]!=null)
                        param.Add("element", current_op["data"]["element"]);
                    else
                        param.Add("element", new JObject());
                    op_object.Add("param", param);
                    //
                    op_list.Remove(current_op);
                    this.remove_last();
                    this.insert(op_object);
                    return true;
                }
            }

            /// 判断TextInput
            /// 检查此次操作和上次操作均为TextInput
            form.append_info(current_op["type"].ToString() +", "+ last_op_1["type"].ToString());
            if (last_op_1 != null && current_op["type"].ToString() == Operation.TextInput.ToString() && last_op_1["type"].ToString() == Operation.TextInput.ToString()) {
                //Console.WriteLine("merge textinput");
                form.append_info("merge textinput");
                // Excel中的特殊情况？
                //if (current_op["autoids"][0]["name"].ToString() == "编辑项目" 
                //    && current_op["autoids"][0]["autoid"].ToString() == "")
                //    op_list.Remove(current_op);
                //else
                bool flag = true;
                /*
                if (current_op["element"]["autoids"].HasValues && last_op_1["element"]["autoids"].HasValues) {
                    JObject current_autoids = new JObject();
                    JObject last_autoids = new JObject();
                    current_autoids = (JObject)current_op["element"]["autoids"][0];
                    last_autoids = (JObject)last_op_1["element"]["autoids"][0];
                    while (current_autoids != null && last_autoids != null) {
                        if ((current_autoids["autoid"].ToString() == last_autoids["autoid"].ToString())
                            && (current_autoids["name"].ToString().Trim(new char[] { '*' }) == last_autoids["name"].ToString().Trim(new char[] { '*' }))
                            && (current_autoids["classname"].ToString() == last_autoids["classname"].ToString())) {
                            //文件名不能包含*
                            //Console.WriteLine("compare: {0}, {1}", current_autoids["autoid"].ToString(), last_autoids["autoid"].ToString());
                            current_autoids = (JObject)current_autoids.Next;
                            last_autoids = (JObject)last_autoids.Next;
                        } else { flag = false; break; }
                    }

                } else flag = false;
                */
                if (flag) {
                    //Console.WriteLine("remove edit: 0{0}, 1{1}", last_op_1["element"]["text"].ToString(),current_op["element"]["text"].ToString());
                    current_op["element"] = last_op_1["element"];
                    op_list.Remove(last_op_1);
                }
                return true;
            }

            ///判断RightClick
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Right"){
                JObject op_object = new JObject();
                op_object.Add("type", Operation.RightClick.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("element", current_op["data"]["element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                op_object.Add("clipboard", current_op["data"]["clipboard"]);
                op_object.Add("focused_element", current_op["data"]["focused_element"]);
                if (current_op["data"]["element"]["path"] != null)
                {//桌面元素data记录路径，若找不到则为""
                    string path=current_op["data"]["element"]["path"].ToString();
                    if (path == "Desktop"){ 
                        if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text") && current_op["data"]["focused_element"]["text"].ToString()!=""){
                            path = current_op["data"]["focused_element"]["text"].ToString(); 
                        }  
                        else path="";
                    }
                    op_object.Add("data",path);
                } 
                else
                    op_object.Add("data", new JObject());
                //操作的参数
                JObject param = new JObject();
                if(current_op["data"]["element"]!=null)
                    param.Add("element", current_op["data"]["element"]);
                else
                    param.Add("element", new JObject());
                op_object.Add("param", param);
                //
                op_list.Remove(current_op);
                this.insert(op_object);
            }

            //判断MiddleClick
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Middle"){
                JObject op_object = new JObject();
                op_object.Add("type", Operation.MiddleClick.ToString());
                op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                op_object.Add("element", current_op["data"]["element"]);
                op_object.Add("top_window", current_op["data"]["top_window"]);
                op_object.Add("context", current_op["data"]["context"]);
                op_object.Add("clipboard", current_op["data"]["clipboard"]);
                op_object.Add("delta", current_op["data"]["delta"]);
                if (current_op["data"]["element"]["path"] != null)
                {//桌面元素data记录路径，若找不到则为""
                    string path=current_op["data"]["element"]["path"].ToString();
                    if (path == "Desktop"){ 
                        if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text") && current_op["data"]["focused_element"]["text"].ToString()!=""){
                            path = current_op["data"]["focused_element"]["text"].ToString(); 
                        }  
                        else path="";
                    }
                    op_object.Add("data",path);
                } 
                else
                    op_object.Add("data", new JObject());
                op_list.Remove(current_op);
                this.insert(op_object);
            }

            //根据鼠标抬起判断多选
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse_up" && current_op["data"]["button"].ToString() == "Left") {
                //while (!(last_op_1["type"].ToString() == Operation.Event.ToString() && last_op_1["data"]["type"].ToString() == "mouse" && last_op_1["data"]["button"].ToString() == "Left"))
                if (op_list.Count > 1)
                    last_op_1 = op_list[op_list.Count - 2];
                if (last_op_1 != null && last_op_1["x"] != null && last_op_1["y"] != null) {
                    if ((last_op_1["x"].ToString() != current_op["data"]["x"].ToString()) || (last_op_1["y"].ToString() != current_op["data"]["y"].ToString())) {
                        JObject op_object = new JObject();
                        //TODO 划分三种语义 MulitSelect Drag Move
                        if (current_op["data"]["element"]["path"].ToString() == last_op_1["element"]["path"].ToString() && last_op_1["element"]["path"].ToString() != "")
                            op_object.Add("type", Operation.MulitSelect.ToString());
>>>>>>> meiyu
                        else
                        {
                            if(current_op["data"]["element"]["autoids"][1]["autoid"].ToString() == "Grid")
                                op_object.Add("type", Operation.MulitSelect.ToString());
                            else
                                op_object.Add("type", Operation.Drag.ToString());
                        }
                        op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                        op_object.Add("to_element", current_op["data"]["element"]);
                        op_object.Add("top_window", current_op["data"]["top_window"]);
                        op_object.Add("context", current_op["data"]["context"]);
                        op_object.Add("clipboard", current_op["data"]["clipboard"]);
                        op_object.Add("focused_element", current_op["data"]["focused_element"]);

                        op_object.Add("from_element", last_op_1["element"]);
                        op_object.Add("from_x", last_op_1["x"]);
                        op_object.Add("from_y", last_op_1["y"]);
                        op_object.Add("to_x", current_op["data"]["x"]);
                        op_object.Add("to_y", current_op["data"]["y"]);

                        if (current_op["data"]["element"]["path"] != null) {//桌面元素data记录路径，若找不到则为""
                            string path = current_op["data"]["element"]["path"].ToString();
                            if (path == "Desktop") {
                                if (current_op != null && ((JObject)current_op["data"]).ContainsKey("focused_element") && current_op["data"]["focused_element"] != null && ((JObject)current_op["data"]["focused_element"]).ContainsKey("text") && current_op["data"]["focused_element"]["text"].ToString() != "") {
                                    path = current_op["data"]["focused_element"]["text"].ToString();
                                } else path = "";
                            }
                            op_object.Add("data", path);
                        } else
                            op_object.Add("data", new JObject());
                        //操作的参数
                        JObject param = new JObject();
                        if (current_op["data"]["element"] != null && current_op["data"]["element"]["autoids"] != null && ((JArray)current_op["data"]["element"]["autoids"]).Count > 0)
                            param.Add("element", current_op["data"]["element"]["autoids"][0]);
                        else
                            param.Add("element", new JObject());
                        op_object.Add("param", param);
                        //
                        op_list.Remove(current_op);
                        this.remove_last();
                        this.insert(op_object);
                    //}
                //}
            }

            return true;
        }

    }


}
