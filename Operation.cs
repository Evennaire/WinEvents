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
using System.Windows.Automation;

using System.Threading;
using System.Drawing.Imaging;

namespace WinEvents {
    enum Operation { Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, 
                     Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MultiSelect, Drag, Move, Cut, 
                     NewTab, UpdateTab, CloseTab, SwitchTab, SelectText }
    public class OperationList {
        public List<JObject> op_list = null;
        public readonly List<JObject> event_list = null;
        public Thread thread = null;
        public int event_num = -1;
        JsonWriter op_json = null;
        StreamWriter op_sw = null;
        int buffer_len = 100; //每buffer_len个item清空一次
        int safe_len = 50; // 过safe_len个item后前面的不再改动
        Form1 form = null;
        public LoopTask extraction = null;

        //public LoopTask extraction = null;


        // 主线程通信
        public delegate void ThreadCallBackDelegate(int msg);
        //委托声明
        public ThreadCallBackDelegate callback;

        public OperationList(List<JObject> _event_list) {
            op_list = new List<JObject>();
            event_list = _event_list;
        }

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


        public OperationList(string _event_file_path, string _op_file_path) {
            form = null;
            op_sw = File.CreateText(_op_file_path);
            op_json = new JsonTextWriter(op_sw);
            op_json.Formatting = Formatting.Indented;
            op_list = new List<JObject>();

            // from event path to event list
            JArray jarray = (JArray)Global.read_json(_event_file_path);
            List<JObject> list = new List<JObject>();
            foreach (JObject obj in jarray) {
                list.Add(obj);
            }

            event_list = list;
            Console.WriteLine("total events: " + list.Count.ToString());
            event_num = list.Count;

            int tail = 0;
            op_json.WriteStartArray();
            while (event_num == -1 || tail < event_num) {
                // check eventlist
                if (event_list.Count > tail && ((JObject)event_list[tail]).ContainsKey("uncomplete") && (int)event_list[tail]["uncomplete"] == 0) {
                    if (event_list[tail]["type"].ToString() == "mouse" || event_list[tail]["type"].ToString() == "mouse_up")
                        new_event(event_list, tail);
                    else if (event_list[tail]["type"].ToString() == "keyboard") {
                        new_event_keyboard(event_list, tail);
                    } else if (event_list[tail]["type"].ToString() == "chrome") {
                        new_event_chrome(event_list, tail);
                    } else {
                        Debug.WriteLine("undefined event type: " + event_list[tail]["type"].ToString());
                    }

                    //extraction = new LoopTask(Global.List2JArray(op_list), Global.List2JArray(form.ui_list));
                    //int res = extraction.extract_loop_online();
                    //if (callback != null) callback(res);

                    tail += 1;

                }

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

        public List<JObject> execute() {
            int tail = 0;
            op_json.WriteStartArray();
            while (event_num == -1 || tail < event_num)
            {
                // check eventlist
                if (event_list.Count > tail && ((JObject)event_list[tail]).ContainsKey("uncomplete") && (int)event_list[tail]["uncomplete"] == 0)
                {
                    if (event_list[tail]["type"].ToString() == "mouse" || event_list[tail]["type"].ToString() == "mouse_up")
                        new_event(event_list, tail);
                    else if (event_list[tail]["type"].ToString() == "keyboard")
                    {
                        new_event_keyboard(event_list, tail);
                    }
                    else if (event_list[tail]["type"].ToString() == "chrome")
                    {
                        new_event_chrome(event_list, tail);
                    }
                    else
                    {
                        Debug.WriteLine("undefined event type: " + event_list[tail]["type"].ToString());
                    }

                    //extraction = new LoopTask(Global.List2JArray(op_list), Global.List2JArray(form.ui_list));
                    //int res = extraction.extract_loop_online();
                    //if (callback != null) callback(res);

                    tail += 1;


                    //Console.WriteLine(op_list.Count);

                    if (op_list.Count > buffer_len + safe_len)
                    {
                        for (int i = 0; i < buffer_len; i++)
                        {
                            if (op_list[i]["type"].ToString() != Operation.Event.ToString())
                            {
                                op_list[i].WriteTo(op_json);
                                op_json.Flush();
                            }

                        }
                        List<JObject> rest = new List<JObject>();
                        for (int i = buffer_len; i < op_list.Count; i++)
                        {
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
            List<JObject> result = new List<JObject>();
            for (int i = 0; i < op_list.Count; i++)
            {
                if (op_list[i]["type"].ToString() != Operation.Event.ToString())
                {
                    result.Add(op_list[i]);
                }
            }
            return result;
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
                    } else if (event_list[tail]["type"].ToString() == "chrome") {
                        new_event_chrome(event_list, tail);
                    } else {
                        Debug.WriteLine("undefined event type: " + event_list[tail]["type"].ToString());
                    }

                    //extraction = new LoopTask(Global.List2JArray(op_list), Global.List2JArray(form.ui_list));
                    //int res = extraction.extract_loop_online();
                    //if (callback != null) callback(res);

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
        /// 根据new opreation的timestamp插入到合适的位置，返回前一个operation
        /// </summary>
        /// <param name="new_op"></param>
        /// <returns></returns>
        public JObject insert(JObject new_op) {
            if (op_list.Count == 0) {
                op_list.Add(new_op);
                return null;
            }

            int i = op_list.Count - 1;
            while (i >= 0 && (long)op_list[i]["timestamp_ms"] >= (long)new_op["timestamp_ms"]) {
                i--;
            }
            if (i + 1 >= 0) {
                op_list.Insert(i + 1, new_op);
                if (i >= 0) {
                    return (JObject)op_list[i];
                } else {
                    return null;
                }

            }

            return null;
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
            op_object.Add("event_index", current_event["event_index"]);
            op_object.Add("data", current_event);

            if (last_event != null) {
                // 判断topwindow是否变化
                if (current_event["top_window"] != null && last_event["top_window"] != null && current_event["top_window"]["handle"] != null
                   && last_event["top_window"]["handle"] != null && current_event["top_window"]["handle"].ToString() != last_event["top_window"]["handle"].ToString()) {
                    ((JObject)op_object["data"]["top_window"])["changed"] = "true";
                }

                //判断窗口数量是否变化
                if (current_event["context"] != null && current_event["context"] is JObject && current_event["context"]["windows_cnt"] != null
                    && last_event["context"] != null && last_event["context"] is JObject && last_event["context"]["windows_cnt"] != null)
                {
                    int last_cnt = int.Parse(last_event["context"]["windows_cnt"].ToString());
                    int cur_cnt = int.Parse(current_event["context"]["windows_cnt"].ToString());
                    if (last_cnt < cur_cnt)
                        ((JObject)op_object["data"]["context"])["changed"] = "add";
                    else if (last_cnt > cur_cnt)
                        ((JObject)op_object["data"]["context"])["changed"] = "subtract";
                }
            } else {
                ((JObject)op_object["data"]["top_window"])["changed"] = "true";
            }

            this.insert(op_object);
            check_merge();
            //auto_merge_unintended();
            //check_intended(op_list.Count - 1);
            return;
        }


        public static bool IsFunctionalKey(string inputStr) {
            string[] functionalKeys = {
                "Tab", "LControlKey", "LWin", "LMenu", "RMenu", "RControlKey", 
                "RWin", "Delete", "Escape", //"Space", "Back", "Left", "Up", "Down", "Right","RShiftKey","Capital", "LShiftKey",
                "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12" };
            return Array.IndexOf(functionalKeys, inputStr) != -1;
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
            if (current_event["context"] != null && current_event["context"] is JObject && current_event["context"]["windows_cnt"] != null
                    && last_event["context"] != null && last_event["context"] is JObject && last_event["context"]["windows_cnt"] != null)
            {
                int last_cnt = int.Parse(last_event["context"]["windows_cnt"].ToString());
                int cur_cnt = int.Parse(current_event["context"]["windows_cnt"].ToString());
                if (last_cnt < cur_cnt) {///windowopen
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowOpen.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("event_index", last_event["event_index"]);
                    op_object.Add("data", current_event["context"]);     //打开后的窗口
                    ((JObject)op_object["data"])["changed"] = "add";
                    op_object.Add("top_window", last_event["top_window"]);
                    op_object.Add("context", last_event["context"]);
                    op_object.Add("focused_element", last_event["focused_element"]);
                    //操作的参数
                    JObject param = new JObject();
                    for (int i = 0; i < ((JArray)current_event["context"]["windows_list"]).Count; i++) {
                        if (!((JArray)last_event["context"]["windows_list"]).Contains(current_event["context"]["windows_list"][i])) {
                            param.Add("window", current_event["context"]["windows_list"][i]);
                            break;
                        }
                    }
                    param.Add("element", last_event["element"]);
                    op_object.Add("param", param);
                    //
                    this.insert(op_object);
                } else if (last_cnt > cur_cnt) {///windowclose
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.WindowClose.ToString());
                    op_object.Add("timestamp_ms", last_event["timestamp_ms"]);
                    op_object.Add("event_index", last_event["event_index"]);
                    op_object.Add("data", current_event["context"]);     //关闭后的窗口
                    ((JObject)op_object["data"])["changed"] = "subtract";
                    op_object.Add("top_window", last_event["top_window"]);
                    op_object.Add("context", last_event["context"]);
                    op_object.Add("focused_element", last_event["focused_element"]);
                    this.insert(op_object);
                }
                //check_intended(op_list.Count - 1);
            }
            // 判断topwindow是否变化
            if (last_event != null && current_event["top_window"] != null && last_event["top_window"] != null && current_event["top_window"]["handle"] != null
            && last_event["top_window"]["handle"] != null && current_event["top_window"]["handle"].ToString() != last_event["top_window"]["handle"].ToString()) {
                ((JObject)current_event["top_window"])["changed"] = "true";
            }

            if (IsFunctionalKey(current_event["keydata"].ToString())) {
                JObject op_object = new JObject();
                op_object.Add("type", Operation.FunctionKey.ToString());
                op_object.Add("keydata", current_event["keydata"]);
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                //操作的参数
                JObject param = new JObject();
                param.Add("keydata", current_event["keydata"]);
                if (current_event["focused_element"] != null)
                    param.Add("element", current_event["focused_element"]);
                else
                    param.Add("element", new JObject());
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } else if (current_event["keydata"].ToString() == "C" && current_event["keys"].ToString().Contains("Control")) {
                // 复制
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                //操作的参数
                JObject param = new JObject();
                if (current_event["focused_element"] != null)
                    param.Add("element", current_event["focused_element"]);
                else
                    param.Add("element", new JObject());
                param.Add("text", current_event["focused_element"]["text"]);
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } else if (current_event["keydata"].ToString() == "V" && current_event["keys"].ToString().Contains("Control")) {
                // 粘贴
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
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
                if (current_event["focused_element"] != null)
                    param.Add("element", current_event["focused_element"]);
                else
                    param.Add("element", new JObject());
                param.Add("text", paste_data);
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } else if (current_event["keydata"].ToString() == "S" && current_event["keys"].ToString().Contains("Control")) {
                // 保存
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Save.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                //操作的参数
                JObject param = new JObject();
                /*
                if(current_event["top_window"]!=null && current_event["top_window"]["autoids"]!=null && ((JArray)current_event["top_window"]["autoids"]).Count > 0)
                    param.Add("window", current_event["top_window"]["autoids"][0]);
                else
                     param.Add("window", new JObject());
                */
                op_object.Add("param", param);
                //
                this.insert(op_object);
            } else if (current_event["keydata"].ToString() == "Return") {
                //&& (current_event["text_edited"] == null || current_event["text_edited"]["input_lang"].ToString() != "zh-CN")) {
                //&& current_event["focused_element"] != null
                //&& current_event["focused_element"]["type"] != null
                //&& current_event["focused_element"]["type"].ToString() == "Button") {
                // 焦点在Button上的Enter键 = Click // todo:回车键
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Enter.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("param", new JObject());
                this.insert(op_object);
            } else { // 剩下的都是textinput // todo: 暂时Space和back都作为textinput的一部分（实际上退格和空格都可能有别的功能）

                JObject op_object = new JObject();
                op_object.Add("type", Operation.TextInput.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["focused_element"]);
                op_object.Add("top_window", current_event["top_window"]);
                op_object.Add("context", current_event["context"]);
                op_object.Add("focused_element", current_event["focused_element"]);

                //操作的参数
                string text = "fake data";
                if (current_event["focused_element"] != null && current_event["focused_element"].ToString() != "" && 
                    ((JObject)current_event["focused_element"]).ContainsKey("text")) {
                    text = current_event["focused_element"]["text"].ToString();
                }
                JObject param = new JObject();
                param.Add("element", current_event["focused_element"]);
                param.Add("text", text);
                param.Add("text_before", text);
                param.Add("text_append", "");
                op_object.Add("param", param);
                this.insert(op_object);
            }
            check_merge();
            //auto_merge_unintended();
            //check_intended(op_list.Count - 1);
            return;
        }

        public void new_event_chrome(List<JObject> event_list, int tail) {
            if (event_list == null) return;

            JObject current_event = (JObject)event_list[tail];
            if (current_event == null) return;

            JObject last_event = null;
            if (tail > 1)
                last_event = (JObject)event_list[tail - 1];


            JObject op_object = new JObject();
            op_object.Add("src", "chrome");


            if (current_event["type_from_chrome"].ToString() == "click") {

                op_object.Add("type", Operation.Click.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("x", current_event["x"]);
                op_object.Add("y", current_event["y"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "dblclick") {

                op_object.Add("type", Operation.DoubleClick.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                op_object.Add("x", current_event["x"]);
                op_object.Add("y", current_event["y"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "input") {
                op_object.Add("type", Operation.TextInput.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "copy") {
                op_object.Add("type", Operation.Copy.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "paste") {
                op_object.Add("type", Operation.Paste.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "cut") {
                op_object.Add("type", Operation.Cut.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "drop") { //todo: drop事件暂时作为drag事件来处理
                op_object.Add("type", Operation.Drag.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                op_object.Add("element", current_event["element"]);
                op_object.Add("focused_element", current_event["focused_element"]);
                JObject param = new JObject();
                param.Add("element_chrome", current_event["element"]);
                param.Add("text", current_event["data"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "newTab") {
                op_object.Add("type", Operation.NewTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("url", current_event["tab_url"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "updateTab") {
                op_object.Add("type", Operation.UpdateTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("url", current_event["tab_url"]);
                op_object.Add("param", param);

            } else if (current_event["type_from_chrome"].ToString() == "closeTab") {
                op_object.Add("type", Operation.CloseTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                op_object.Add("param", param);
            } else if (current_event["type_from_chrome"].ToString() == "switchTab") {
                op_object.Add("type", Operation.SwitchTab.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("url", current_event["tab_url"]);
                op_object.Add("param", param);
            } else if (current_event["type_from_chrome"].ToString() == "selectText") {
                op_object.Add("type", Operation.SelectText.ToString());
                op_object.Add("timestamp_ms", current_event["timestamp_ms"]);
                op_object.Add("event_index", current_event["event_index"]);
                JObject param = new JObject();
                param.Add("text", current_event["text"]);
                op_object.Add("param", param);
            }

            // 增加top_window记录方便找uitree时判断是chrome类型
            JObject top_window_chrome = new JObject();
            top_window_chrome.Add("process_name", "Chrome");
            op_object.Add("top_window", top_window_chrome);

            //JObject last_op = this.insert(op_object);
            this.insert(op_object);
            int index = op_list.IndexOf(op_object);
            JObject last_op = null;
            if (index > 0) last_op = op_list[index - 1];
            JObject last_op_2 = null;
            if (index > 1) last_op_2 = op_list[index - 2];



            /// 插入WindowFocusChange（切换到Chrome）
            //JObject last_op = (JObject)inserted_op.Previous;
            if ((last_op == null || !last_op.ContainsKey("src") || last_op["src"].ToString() != "chrome")) {
                JObject new_op = new JObject();
                new_op.Add("type", Operation.WindowFocusChange.ToString());
                new_op.Add("timestamp_ms", (long)op_object["timestamp_ms"] - 1);
                new_op.Add("event_index", op_object["event_index"]);

                AutomationElement top_window = null;
                JObject top_window_info = UIElement.get_top_window(ref top_window);
                JObject param = new JObject();
                param.Add("window", top_window_info);
                new_op.Add("param", param);

                this.insert(new_op);
            }

            /// todo: 如果是doubleclick，去掉前一个click（click已经被merge了）
            if (op_object["type"].ToString() == Operation.DoubleClick.ToString() &&
                last_op != null && last_op.ContainsKey("src") && last_op["src"].ToString() == "chrome" &&
                last_op["type"].ToString() == Operation.Click.ToString()) {
                Console.WriteLine("delete");
                op_list.Remove(last_op);
                if (last_op_2 != null && last_op_2.ContainsKey("src") && last_op_2["src"].ToString() == "chrome" &&
                last_op_2["type"].ToString() == Operation.Click.ToString()) {
                    Console.WriteLine("delete2");
                    op_list.Remove(last_op_2);
                }
            }

            /// 如果前一个是paste，去掉当前textinput
            if (op_object["type"].ToString() == Operation.TextInput.ToString() &&
                last_op != null && last_op.ContainsKey("src") && last_op["src"].ToString() == "chrome" &&
                last_op["type"].ToString() == Operation.Paste.ToString()) {
                op_list.Remove(op_object);
            }

            /// 如果前一个是click，内容有复制，去掉当前copy
            if (op_object["type"].ToString() == Operation.Copy.ToString() &&
                last_op != null && last_op.ContainsKey("src") && last_op["src"].ToString() == "chrome" &&
                last_op["type"].ToString() == Operation.Click.ToString() &&
                (last_op["element"]["text"].ToString().Contains("复制") || last_op["element"]["text"].ToString().ToLower().Contains("copy")||
                (((JObject)last_op["element"]).ContainsKey("class") && last_op["element"]["class"].ToString().ToLower().Contains("copy")))) {
                op_list.Remove(op_object);
                last_op.Add("operation", Operation.Copy.ToString());
            }

            /*
            /// 合并element参数相同的相同操作
            if (last_op != null && 
                op_object["type"].ToString() == last_op["type"].ToString() &&
                op_object.ContainsKey("param") && ((JObject)op_object["param"]).ContainsKey("element_chrome") &&
                last_op.ContainsKey("param") && ((JObject)last_op["param"]).ContainsKey("element_chrome") &&
                UITree.equals((JObject)op_object["param"]["element_chrome"], (JObject)last_op["param"]["element_chrome"])) {
                op_list.Remove(last_op);
            }
            */

            check_merge();
            //auto_merge_unintended();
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
            if (op_list == null) {
                return false;
            }
            if (op_list.Count > 1)
                last_op_1 = op_list[op_list.Count - 2];

            JObject last_op_2 = null;
            if (op_list.Count > 2)
                last_op_2 = op_list[op_list.Count - 3];
            //JObject last_op_2 = (JObject)op_list.Last.Previous.Previous;


            /// chrome：切换到别的页面，增加WindowFocusChange
            if ((!current_op.ContainsKey("src") || current_op["src"].ToString() != "chrome") &&
                last_op_1 != null && last_op_1.ContainsKey("src") && last_op_1["src"].ToString() == "chrome") {
                JObject new_op = new JObject();
                new_op.Add("type", Operation.WindowFocusChange.ToString());
                new_op.Add("timestamp_ms", (long)current_op["timestamp_ms"] - 1);
                new_op.Add("event_index", current_op["event_index"]);

                AutomationElement top_window = null;
                JObject top_window_info = UIElement.get_top_window(ref top_window);
                JObject param = new JObject();
                param.Add("window", top_window_info);
                new_op.Add("param", param);

                this.insert(new_op);
            }





            // 对excel 点击两次的特殊处理：把param element（编辑项目）替换成上一个操作的element
            if (current_op["type"].ToString() == Operation.TextInput.ToString() &&
                (!current_op.ContainsKey("src") || current_op["src"].ToString() != "chrome") &&
                current_op["param"].ToString() != "" && ((JObject)current_op["param"]).ContainsKey("element") &&
                current_op["param"]["element"].ToString() != "" && ((JObject)current_op["param"]["element"]).ContainsKey("autoids") &&
                current_op["param"]["element"]["autoids"].ToString() != null && ((JArray)current_op["param"]["element"]["autoids"]).Count() > 0 &&

                current_op["param"]["element"]["autoids"][0]["classname"].ToString() == "EXCEL6" &&

                last_op_1 != null &&
                last_op_1.ContainsKey("element") &&
                last_op_1["element"].ToString() != "" && ((JObject)last_op_1["element"]).ContainsKey("autoids") &&
                last_op_1["element"]["autoids"].ToString() != null && ((JArray)last_op_1["element"]["autoids"]).Count() > 0 &&
                last_op_1["element"]["autoids"][0]["classname"].ToString() != "EXCEL6") {

                current_op["param"]["element"] = last_op_1["element"].DeepClone();
            }


            /// 补充上一个TextInput的内容、上上个TextInput的内容
            if (last_op_1 != null && last_op_1["type"].ToString() == Operation.TextInput.ToString() && 
                (!last_op_1.ContainsKey("src") || last_op_1["src"].ToString() != "chrome") &&
                current_op["type"].ToString() != Operation.TextInput.ToString()) {

                JObject focused_element;
                if (current_op["type"].ToString() == Operation.Event.ToString()) {
                    focused_element = (JObject)current_op["data"]["focused_element"];
                } else {
                    focused_element = (JObject)current_op["focused_element"];
                }

                if (focused_element.ContainsKey("text") && focused_element["text"].ToString() != "") {
                    last_op_1["param"]["text"] = focused_element["text"];
                    last_op_1["param"]["text_append"] = get_text_append(last_op_1["param"]["text_before"].ToString(), last_op_1["param"]["text"].ToString());
                }
            }

            if (last_op_2 != null && last_op_2["type"].ToString() == Operation.TextInput.ToString() && 
                (!last_op_2.ContainsKey("src") || last_op_2["src"].ToString() != "chrome") && 
                last_op_1["type"].ToString() == Operation.Enter.ToString() && current_op["type"].ToString() != Operation.TextInput.ToString()) {
                // 检查focused element是否变了
                JObject focused_element;
                if (current_op["type"].ToString() == Operation.Event.ToString()) {
                    focused_element = (JObject)current_op["data"]["focused_element"];
                } else {
                    focused_element = (JObject)current_op["focused_element"];
                }
                // 如果没变（当前的focused element和textinput的param element一样），则补充Textinput的内容
                if (((JObject)last_op_2["param"]).ContainsKey("element") &&
                    focused_element.ContainsKey("autoids") && ((JObject)last_op_2["param"]["element"]).ContainsKey("autoids") &&
                    focused_element["autoids"].ToString() == last_op_2["param"]["element"]["autoids"].ToString() &&
                    focused_element.ContainsKey("text") && focused_element["text"].ToString() != "") {
                    last_op_2["param"]["text"] = focused_element["text"];
                    last_op_2["param"]["text_append"] = get_text_append(last_op_2["param"]["text_before"].ToString(), last_op_2["param"]["text"].ToString());
                }

                // 对excel特殊处理1（当前的focused element和textinput的focused element一样）
                if (last_op_2.ContainsKey("focused_element") && last_op_2["focused_element"].ToString() != "" &&
                    focused_element.ContainsKey("autoids") && ((JObject)last_op_2["focused_element"]).ContainsKey("autoids") &&
                    focused_element["autoids"].ToString() == last_op_2["focused_element"]["autoids"].ToString() &&
                    focused_element.ContainsKey("text") && focused_element["text"].ToString() != "") {
                    last_op_2["param"]["text"] = focused_element["text"];
                    last_op_2["param"]["text_append"] = get_text_append(last_op_2["param"]["text_before"].ToString(), last_op_2["param"]["text"].ToString());
                }

               
                // 对excel特殊处理2（当前focused element和上一个enter的focused element一样
                if (focused_element != null && focused_element.ContainsKey("autoids") &&
                    focused_element["autoids"].ToString() != null && ((JArray)focused_element["autoids"]).Count() > 0 &&
                    focused_element["autoids"][0]["classname"].ToString() == "EXCEL6" &&
                    focused_element["text"].ToString() != "") 
                {
                    last_op_2["param"]["text"] = focused_element["text"];
                    last_op_2["param"]["text_append"] = get_text_append(last_op_2["param"]["text_before"].ToString(), last_op_2["param"]["text"].ToString());
                }
            }




            //todo: data is empty?
            //Console.WriteLine(current_op["data"]);
            // 修复上一个param里element为等待加载的情况（替换成当前event的focused_element）
            //Console.WriteLine(current_op["data"]);
            if (last_op_1 != null &&
                last_op_1.ContainsKey("param") &&
                last_op_1["param"].ToString() != "" &&
                ((JObject)last_op_1["param"]).ContainsKey("element") &&
                last_op_1["param"]["element"] != null &&
                last_op_1["param"]["element"].ToString() != "" &&
                ((JObject)last_op_1["param"]["element"]).ContainsKey("autoids") &&
                last_op_1["param"]["element"]["autoids"].Count() > 0 &&
                (last_op_1["param"]["element"]["autoids"][0]["autoid"].ToString() == "ThreadWaitDialogWindow" ||
                last_op_1["param"]["element"]["autoids"][0]["autoid"].ToString() == "ThreadedWaitDialogWindow") &&
                current_op.ContainsKey("data") && current_op["data"].ToString() != "" &&
                ((JObject)current_op["data"]).ContainsKey("focused_element"))
            {
                last_op_1["param"]["element"] = current_op["data"]["focused_element"];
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
                    op_object.Add("event_index", current_op["event_index"]);
                    op_object.Add("element", last_op_1["focused_element"]);
                    op_object.Add("top_window", current_op["data"]["top_window"]);
                    op_object.Add("context", current_op["data"]["context"]);
                    op_object.Add("focused_element", current_op["data"]["focused_element"]);
                    if(((JObject)current_op["data"]).ContainsKey("x"))
                        op_object.Add("x", current_op["data"]["x"]);
                    if(((JObject)current_op["data"]).ContainsKey("y"))
                        op_object.Add("y", current_op["data"]["y"]);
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
                current_op["type"].ToString() == Operation.Paste.ToString()) {
                if (last_op_1 != null && last_op_1["type"].ToString() == Operation.FunctionKey.ToString() &&
                    (last_op_1["keydata"].ToString() == "LControlKey" || last_op_1["keydata"].ToString() == "LControlKey")) {
                    op_list.Remove(last_op_1);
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
                    op_object.Add("event_index", current_op["event_index"]);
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
                    if(((JObject)current_op["data"]).ContainsKey("x"))
                        op_object.Add("x", current_op["data"]["x"]);
                    if(((JObject)current_op["data"]).ContainsKey("y"))
                        op_object.Add("y", current_op["data"]["y"]);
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
                    if(last_op_1["type"].ToString() == Operation.DoubleClick.ToString()) //当窗口增加+倒数第二个操作是双击时，判断为打开窗口
                    {
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.WindowOpen.ToString());
                        op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                        op_object.Add("event_index", last_op_1["event_index"]);
                        op_object.Add("data", current_op["data"]["context"]);     //打开后的窗口
                        op_object.Add("top_window", last_op_1["top_window"]);
                        op_object.Add("context", last_op_1["context"]);
                        if(((JObject)last_op_1).ContainsKey("x"))
                            op_object.Add("x", last_op_1["x"]);
                        if(((JObject)last_op_1).ContainsKey("y"))
                            op_object.Add("y", last_op_1["y"]);
                        JObject param = new JObject();
                         //操作的参数
                        /*
                        for (int i=0; i< ((JArray)current_op["data"]["context"]["windows_list"]).Count; i++){
                            if(! ((JArray)last_op_1["context"]["windows_list"]).Contains(current_op["data"]["context"]["windows_list"][i])){
                                param.Add("window",  current_op["data"]["context"]["windows_list"][i]);
                                break;
                            }
                        }
                        */
                        param.Add("element",last_op_1["element"]);
                        op_object.Add("param", param);
                        /// 替换倒数第二次操作
                        op_list.Remove(last_op_1);
                        this.insert(op_object);
                    }
                }

                ///判断focuschange（鼠标事件记录的）
                if (current_op["data"]["top_window"]["changed"].ToString() == "true" 
                    && current_op["data"]["context"]["changed"].ToString() == "false" 
                    && last_op_1["type"].ToString() != Operation.WindowFocusChange.ToString()) {
                    //特判：点击任务栏，直接type改为focuschange
                    if(last_op_1["type"].ToString() == Operation.Click.ToString() && ((JArray)last_op_1["element"]["autoids"]).Count>1 
                        && last_op_1["element"]["autoids"][1]["classname"].ToString() == "MSTaskListWClass" 
                        && last_op_1["element"]["autoids"][1]["control_type"].ToString() == ControlType.ToolBar.ProgrammaticName) {
                        last_op_1["type"]=Operation.WindowFocusChange.ToString();
                        last_op_1["top_window"]["changed"] = "false";

                        // 把param改成下一个操作的窗口
                        JObject param = new JObject();
                        param.Add("window", current_op["data"]["top_window"]);
                        last_op_1["param"] = param;
                    }
                    
                    //一般情况：新插入一个focuschange操作
                    else {
                        if(last_op_1["type"].ToString() == Operation.Event.ToString()){
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.WindowFocusChange.ToString());
                            op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                            op_object.Add("event_index", last_op_1["event_index"]);
                            if (last_op_1["data"]["element"]!=null && last_op_1["data"]["element"]["path"]!=null 
                                && last_op_1["data"]["element"]["path"].ToString() == "Desktop")
                                 op_object.Add("data", "Desktop");   //桌面特殊记录
                            else
                                op_object.Add("data", current_op["data"]["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                            op_object.Add("element", last_op_1["data"]["element"]);
                            op_object.Add("top_window", last_op_1["data"]["top_window"]);

                            // 设置下一个操作的changed是false
                            current_op["data"]["top_window"]["changed"] = "false";

                            op_object.Add("context", last_op_1["data"]["context"]);
                            op_object.Add("focused_element", last_op_1["data"]["focused_element"]);
                            if(((JObject)last_op_1["data"]).ContainsKey("x"))
                                op_object.Add("x", last_op_1["data"]["x"]);
                            if(((JObject)last_op_1["data"]).ContainsKey("y"))
                                op_object.Add("y", last_op_1["data"]["y"]);
                             //操作的参数
                            JObject param = new JObject();
                            param.Add("window",current_op["data"]["top_window"]);
                            op_object.Add("param", param);
                            this.insert(op_object);
                            //修改last_op_1的topwindow为切换后的window
                            op_list[op_list.Count - 2]["data"]["top_window"] = current_op["data"]["top_window"];
                        }
                        else{
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.WindowFocusChange.ToString());
                            op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                            op_object.Add("event_index", last_op_1["event_index"]);
                            if (last_op_1["element"]!=null && last_op_1["element"]["path"]!=null && last_op_1["element"]["path"].ToString() == "Desktop")
                                 op_object.Add("data", "Desktop");   //桌面特殊记录
                            else
                                op_object.Add("data", current_op["data"]["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                            op_object.Add("element", last_op_1["element"]);
                            op_object.Add("top_window", last_op_1["top_window"]);
                            if (op_object["top_window"].ToString() != "") {
                                op_object["top_window"]["changed"] = "false";
                            }
                            op_object.Add("context", last_op_1["context"]);
                            op_object.Add("focused_element", last_op_1["focused_element"]);
                            if(((JObject)last_op_1).ContainsKey("x"))
                                op_object.Add("x", last_op_1["x"]);
                            if(((JObject)last_op_1).ContainsKey("y"))
                                op_object.Add("y", last_op_1["y"]);
                             //操作的参数
                            JObject param = new JObject();
                            param.Add("window",current_op["data"]["top_window"]);
                            op_object.Add("param", param);
                            this.insert(op_object);
                            //修改last_op_1的topwindow为切换后的window
                            op_list[op_list.Count - 2]["top_window"] = current_op["data"]["top_window"];
                        }

                    }
                }
            }
            ///判断focuschange（键盘事件记录的）
            if (current_op["type"].ToString() != Operation.Event.ToString() && current_op["type"].ToString() != Operation.WindowFocusChange.ToString() && (!current_op.ContainsKey("src") || current_op["src"].ToString() != "chrome")) { //todo:去掉reserved
                if (current_op["top_window"].ToString() != "" && current_op["top_window"]["changed"].ToString() == "true" && current_op["context"]["changed"].ToString() == "false") {
                    if(last_op_1["type"].ToString() == Operation.Event.ToString()){
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.WindowFocusChange.ToString());
                        op_object.Add("timestamp_ms", last_op_1["timestamp_ms"]);
                        op_object.Add("event_index", last_op_1["event_index"]);
                        if (last_op_1["data"]["element"]!=null && last_op_1["data"]["element"]["path"]!=null && last_op_1["data"]["element"]["path"].ToString() == "Desktop")
                            op_object.Add("data", "Desktop");   //桌面特殊记录
                        else
                            op_object.Add("data", current_op["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                        op_object.Add("element", last_op_1["data"]["element"]);
                        op_object.Add("top_window", last_op_1["data"]["top_window"]);
                        if(op_object["data"]["top_window"] != null && ((JObject)op_object["data"]["top_window"]).ContainsKey("changed"))
                        op_object["data"]["top_window"]["changed"] = "false";
                        op_object.Add("context", last_op_1["data"]["context"]);
                        op_object.Add("focused_element", last_op_1["data"]["focused_element"]);
                        if(((JObject)last_op_1["data"]).ContainsKey("x"))
                            op_object.Add("x", last_op_1["data"]["x"]);
                        if(((JObject)last_op_1["data"]).ContainsKey("y"))
                            op_object.Add("y", last_op_1["data"]["y"]);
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
                        op_object.Add("event_index", last_op_1["event_index"]);
                        if (last_op_1["element"] != null && last_op_1["element"]["path"]!= null && last_op_1["element"]["path"].ToString() == "Desktop")
                            op_object.Add("data", "Desktop");   //桌面特殊记录
                        else
                            op_object.Add("data", current_op["top_window"]["autoids"]);   //data记录切换后的窗口的autoid
                        op_object.Add("element", last_op_1["element"]);
                        op_object.Add("top_window", last_op_1["top_window"]);
                        op_object["top_window"]["changed"] = "false";
                        op_object.Add("context", last_op_1["context"]);
                        op_object.Add("focused_element", last_op_1["focused_element"]);
                        if(((JObject)last_op_1).ContainsKey("x"))
                            op_object.Add("x", last_op_1["x"]);
                        if(((JObject)last_op_1).ContainsKey("y"))
                            op_object.Add("y", last_op_1["y"]);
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
                                op_object.Add("event_index", this_event["event_index"]);
                                op_object.Add("data", current_op["top_window"]["autoids"]);     //切换后的窗口
                                 op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                 op_object.Add("context", this_event["context"]);
                                 if(((JObject)this_event).ContainsKey("x"))
                                    op_object.Add("x", this_event["x"]);
                                 if(((JObject)this_event).ContainsKey("y"))
                                    op_object.Add("y", this_event["y"]);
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
                                op_object.Add("event_index", this_event["event_index"]);
                                op_object.Add("data", current_op["data"]["top_window"]["autoids"]);     //切换后的窗口
                                 op_object.Add("top_window", this_event["top_window"]);  //切换前的窗口
                                 op_object.Add("context", this_event["context"]);
                                if(((JObject)this_event).ContainsKey("x"))
                                    op_object.Add("x", this_event["x"]);
                                 if(((JObject)this_event).ContainsKey("y"))
                                    op_object.Add("y", this_event["y"]);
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
                            op_object.Add("event_index", current_op["event_index"]);
                            op_object.Add("data", new JObject());
                            op_object.Add("element", current_op["data"]["element"]);
                            op_object.Add("top_window", current_op["data"]["top_window"]);
                            op_object.Add("context", current_op["data"]["context"]);
                            op_object.Add("focused_element", current_op["data"]["focused_element"]);
                            if(((JObject)current_op["data"]).ContainsKey("x"))
                                op_object.Add("x", current_op["data"]["x"]);
                            if(((JObject)current_op["data"]).ContainsKey("y"))
                                op_object.Add("y", current_op["data"]["y"]);
                            op_list.Remove(current_op);
                            this.insert(op_object);
                            return true;
                        } else {
                            /// Click
                            JObject op_object = new JObject();
                            op_object.Add("type", Operation.Click.ToString());
                            op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                            op_object.Add("event_index", current_op["event_index"]);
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
                            if(((JObject)current_op["data"]).ContainsKey("x"))
                                op_object.Add("x", current_op["data"]["x"]);
                            if(((JObject)current_op["data"]).ContainsKey("y"))
                                op_object.Add("y", current_op["data"]["y"]);

                            op_list.Remove(current_op);
                            //操作的参数
                            JObject param = new JObject();
                            
                            if(current_op["data"]["element"]!=null) {
                                param.Add("element", current_op["data"]["element"]);
                            }
                            else
                                param.Add("element", new JObject());
                            op_object.Add("param", param);
                            //
                            this.insert(op_object);
                            return true;
                        }
                    }
                } else if (current_op["data"]["clicks"].ToString() == "2" && last_op_1 != null && last_op_1["type"].ToString() == Operation.Click.ToString()) { 
                    /// Double Click
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.DoubleClick.ToString());
                    op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                    op_object.Add("event_index", last_op_1["event_index"]);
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
                    if(((JObject)current_op["data"]).ContainsKey("x"))
                        op_object.Add("x", current_op["data"]["x"]);
                    if(((JObject)current_op["data"]).ContainsKey("y"))
                        op_object.Add("y", current_op["data"]["y"]);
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
            if (current_op != null && 
                last_op_1 != null && current_op["type"].ToString() == Operation.TextInput.ToString() && 
                (last_op_1["type"].ToString() == Operation.TextInput.ToString() || 
                    (last_op_1["type"].ToString() == Operation.FunctionKey.ToString() && last_op_1["keydata"].ToString() == "Back") ||
                    (last_op_1["type"].ToString() == Operation.FunctionKey.ToString() && last_op_1["keydata"].ToString() == "Space"))) {
                //Console.WriteLine("merge textinput");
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
                    if (!current_op.ContainsKey("src") || current_op["src"].ToString() != "chrome") { 
                        current_op["element"] = last_op_1["element"];
                        current_op["param"]["element"] = last_op_1["param"]["element"];
                        current_op["param"]["text_before"] = last_op_1["param"]["text_before"];
                    }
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
                op_object.Add("event_index", current_op["event_index"]);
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
                if(((JObject)current_op["data"]).ContainsKey("x"))
                    op_object.Add("x", current_op["data"]["x"]);
                if(((JObject)current_op["data"]).ContainsKey("y"))
                    op_object.Add("y", current_op["data"]["y"]);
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
                op_object.Add("event_index", current_op["event_index"]);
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
                if(((JObject)current_op["data"]).ContainsKey("x"))
                    op_object.Add("x", current_op["data"]["x"]);
                if(((JObject)current_op["data"]).ContainsKey("y"))
                    op_object.Add("y", current_op["data"]["y"]);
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
                        //if (((JObject)current_op["data"]["element"]).ContainsKey("path") && ((JObject)last_op_1["data"]["element"]).ContainsKey("path") &&
                        //    current_op["data"]["element"]["path"].ToString() == last_op_1["element"]["path"].ToString() && last_op_1["element"]["path"].ToString() != "")
                        //    op_object.Add("type", Operation.MultiSelect.ToString());
                        //else
                        {
                            //Console.WriteLine(current_op["data"]["element"]["autoids"].ToString());
                            if(current_op["data"]["element"]["autoids"].Count() > 1 && current_op["data"]["element"]["autoids"][1]["autoid"].ToString() == "Grid")
                                op_object.Add("type", Operation.MultiSelect.ToString());
                            else
                                op_object.Add("type", Operation.Drag.ToString());
                        }
                        op_object.Add("timestamp_ms", current_op["timestamp_ms"]);
                        op_object.Add("event_index", current_op["event_index"]);
                        JObject temp_element1 = (JObject)current_op["data"]["element"];
                        //temp_element1.Add("type", "autoids");
                        op_object.Add("to_element", temp_element1);
                        op_object.Add("top_window", current_op["data"]["top_window"]);
                        op_object.Add("context", current_op["data"]["context"]);
                        op_object.Add("clipboard", current_op["data"]["clipboard"]);
                        op_object.Add("focused_element", current_op["data"]["focused_element"]);
                        
                        JObject temp_element2 = (JObject)last_op_1["element"];
                        //temp_element2.Add("type", "autoids");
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
                        if(((JObject)current_op["data"]).ContainsKey("x"))
                            op_object.Add("x", current_op["data"]["x"]);
                        if(((JObject)current_op["data"]).ContainsKey("y"))
                            op_object.Add("y", current_op["data"]["y"]);
                        //操作的参数
                        JObject param = new JObject();
                        param.Add("from_element",last_op_1["element"]);
                        param.Add("to_element",current_op["data"]["element"]);
                        op_object.Add("param", param);
                        //
                        op_list.Remove(current_op);
                        this.remove_last();
                        this.insert(op_object);
                    //}
                //}
            }

            /// 来自chrome的operation
            if (current_op.ContainsKey("src") && current_op["src"].ToString() == "chrome") {
                /// 替代前面时间戳与其相近的操作
                long current_ts_ms = (long)current_op["timestamp_ms"];
                int i = op_list.Count - 2;
                while (i >= 0) {
                    var op_tmp = op_list[i];
                    if ((!op_tmp.ContainsKey("src") || op_tmp["src"].ToString() != "chrome") 
                        && op_tmp["type"].ToString() != Operation.WindowFocusChange.ToString() 
                        && current_ts_ms - (long)op_tmp["timestamp_ms"] < 500) 
                    {
                        op_list.Remove(op_tmp);
                    }
                    i--;
                }



                /// 合并TextInput（在前面已经合并过）
                /// 合并UpdateTab
                if (current_op["type"].ToString() == Operation.UpdateTab.ToString() &&
                    last_op_1 != null && last_op_1["type"].ToString() == Operation.UpdateTab.ToString() //&&
                    //current_op["tab_id"].ToString() == last_op_1["tab_id"].ToString()
                    ) {
                    op_list.Remove(last_op_1);
                }


            }

            return true;
        }



        public static string get_text_append(string before, string after) {
            int index = 0;
            while (index < before.Length && index < after.Length && before[index] == after[index]) {
                index++;
            }

            if (index == before.Length && index == after.Length) {
                return "";
            } else {
                return after.Substring(index);
            }
        }























        // ================ Unintentional Operation =================


        public bool auto_merge_unintended()
        {
            JObject current_op = op_list.Last();
            if (current_op == null) return true;
            JObject last_op_1 = null;
            if (op_list.Count > 1)
                last_op_1 = op_list[op_list.Count - 2];
            ///判断MultiSelect，如果两个操作均为MultiSelect则合并
            if (current_op != null && last_op_1 != null)
                if (last_op_1 != null && current_op["type"].ToString() == Operation.MultiSelect.ToString() && last_op_1["type"].ToString() == Operation.MultiSelect.ToString())
                {
                    op_list.Remove(last_op_1);
                    return true;
                }

            ///判断RightClick，如果两个操作均为RightClick则合并
            if (current_op != null && last_op_1 != null)
                if (last_op_1 != null && current_op["type"].ToString() == Operation.RightClick.ToString() && last_op_1["type"].ToString() == Operation.RightClick.ToString())
                {
                    op_list.Remove(last_op_1);
                    return true;
                }

            ///判断Drag，如果两个操作均为Drag则合并
            if (current_op != null && last_op_1 != null)
                if (last_op_1 != null && current_op["type"].ToString() == Operation.Drag.ToString() && last_op_1["type"].ToString() == Operation.Drag.ToString())
                {
                    if (compare_autoid(op_list.Count - 1, op_list.Count - 2))
                    {
                        op_list.Remove(last_op_1);
                        return true;
                    }
                }
            //1. Copy前的Copy，且中间不存在Paste
            if (current_op != null && last_op_1 != null)
            {
                if (current_op["type"].ToString() == Operation.Copy.ToString())
                {
                    for (int i = op_list.Count - 2; i >= 0; i--)
                    {
                        if (op_list[i]["type"].ToString() == Operation.Paste.ToString())
                        {
                            break;
                        }
                        else if (op_list[i]["type"].ToString() == Operation.Copy.ToString())
                        {
                            op_list.Remove(op_list[i]);
                        }
                    }
                    return true;
                }
            }
            //2.相邻的windowopen与windowclose，且保证打开和关闭的是同一个窗口 //待定
            if (current_op != null && last_op_1 != null)
            {
                if (current_op["type"].ToString() == Operation.WindowClose.ToString() && last_op_1["type"].ToString() == Operation.WindowOpen.ToString())
                {
                    //TODO:怎么判断两个是同一个窗口。
                }
            }
            //3.save只保留最后一个/文件关闭前的最后一个
            if (current_op != null && last_op_1 != null)
            {
                if (current_op["type"].ToString() == Operation.Save.ToString())
                {
                    for (int i = op_list.Count - 2; i >= 0; i--)
                    {
                        if (op_list[i]["type"].ToString() == Operation.WindowClose.ToString())
                        {
                            break;
                        }
                        else if (op_list[i]["type"].ToString() == Operation.Save.ToString())
                        {
                            op_list.Remove(op_list[i]);
                        }
                    }
                    return true;
                }
            }

            //last_ip_1.index: op_list.Count - 2
            //current_op.index: op_list.Count - 1
            if (op_list.Count > 3 && op_list[op_list.Count - 3] != null && op_list[op_list.Count - 3]["type"].ToString() == Operation.Click.ToString())
            {
                if (compare_image(op_list.Count - 3, op_list.Count - 2))
                {
                    op_list.Remove(op_list[op_list.Count - 3]);
                    Console.WriteLine(op_list[op_list.Count - 3]["event_index"] + " " + op_list[op_list.Count - 2]["event_index"] + " " + "image is similar");
                }
                else
                {
                    Console.WriteLine(op_list[op_list.Count - 3]["event_index"] + " " + op_list[op_list.Count - 2]["event_index"] + " " + "image is different");
                }
            }
            return true;

        }

        public bool check_click(int op_index)
        {
            //获取要判断的operation
            JObject current_op = op_list[op_index];
            //如果currentop 为 null或者是第一个操作
            if (current_op == null || op_index < 1)
                return false;
            //检查autoid变化
            if (compare_autoid(op_index, op_index - 1))
            {
                //检查图像变化
                if(compare_image(op_index, op_index - 1))
                {
                    return false;
                }
                else
                {
                    return true;
                }
            }
            else
            {
                //autoid不同
                return true;
            }
        }

        public JArray get_autoid_by_index(int index1)
        {
            JArray a1;
            if (op_list[index1]["type"].ToString() == Operation.Drag.ToString() )
                a1 = (JArray)op_list[index1]["from_element"]["autoids"];
            else
            {
                if (op_list[index1]["element"] != null)
                    a1 = (JArray)op_list[index1]["element"]["autoids"];
                else
                    a1 = null;
            }
            return a1;
        }

        public bool compare_image(int index1, int index2, double _similarity = 0.75)
        {
            string path1 = Global.log_dir + "cap_" + op_list[index1]["event_index"] + ".jpg";
            string path2 = Global.log_dir + "cap_" + op_list[index2]["event_index"] + ".jpg";
            Image t_img1 = null;
            FileStream fs1 = null;
            try
            {
                fs1 = new FileStream(path1, FileMode.Open, FileAccess.Read);
                t_img1 = Image.FromStream(fs1);
            }
            finally
            {
                fs1.Close();
            }
            Image t_img2 = null;
            FileStream fs2 = null;
            try
            {
                fs2 = new FileStream(path2, FileMode.Open, FileAccess.Read);
                t_img2 = Image.FromStream(fs2);
            }
            finally
            {
                fs2.Close();
            }
            // 获取uitree
            JObject uitree1;
            JObject uitree2;
            uitree1 = extraction.get_uitree((JObject)op_list[index1], (JObject)op_list[index1]["top_window"]);//(JObject)op_list_origin[loop1]["top_window"]["uitree"];
            uitree2 = extraction.get_uitree((JObject)op_list[index2], (JObject)op_list[index2]["top_window"]);//(JObject)op_list_origin[loop2]["top_window"]["uitree"];

            //Console.WriteLine(uitree1.ToString());
            //Console.WriteLine(uitree2.ToString());
            if (uitree1 != null && uitree2 != null)
            {
                int left1 = (int)uitree1["left"],
                    top1 = (int)uitree1["top"],
                    width1 = (int)uitree1["right"] - (int)uitree1["left"],
                    height1 = (int)uitree1["bottom"] - (int)uitree1["top"];
                int left2 = (int)uitree2["left"],
                    top2 = (int)uitree2["top"],
                    width2 = (int)uitree2["right"] - (int)uitree1["left"],
                    height2 = (int)uitree2["bottom"] - (int)uitree1["top"];

                t_img1 = ImageRecognition.cutImage(t_img1, new Point(left1, top1), width1, height1);
                t_img2 = ImageRecognition.cutImage(t_img2, new Point(left2, top2), width2, height2);
            }
            if (t_img1 != null && t_img2 != null)
            {
                //List<bool> iHash1 = GetHash(new Bitmap(t_img1));
                //List<bool> iHash2 = GetHash(new Bitmap(t_img2));

                //determine the number of equal pixel (x of 256)
                //int equalElements = iHash1.Zip(iHash2, (i, j) => i == j).Count(eq => eq);
                //Console.WriteLine("compare successfully!");
                //Console.WriteLine("equalElements: " + equalElements.ToString());
                MemoryStream ms1 = new MemoryStream();
                t_img1.Save(ms1, System.Drawing.Imaging.ImageFormat.Jpeg);
                string img1 = Convert.ToBase64String(ms1.ToArray());
                ms1.Close();
                MemoryStream ms2 = new MemoryStream();
                t_img2.Save(ms2, System.Drawing.Imaging.ImageFormat.Jpeg);
                string img2 = Convert.ToBase64String(ms2.ToArray());
                ms2.Close();
                t_img1.Dispose();
                t_img2.Dispose();
                //Console.WriteLine(path2);
                //Console.WriteLine(img1);
                //Console.WriteLine(img2);
                //Console.WriteLine("compare image successfully");
                double similarity = compare_string(img1, img2);
                Console.WriteLine("similarity: " + similarity.ToString());
                //return img1.Equals(img2);
                return similarity > _similarity ? true : false;
            }
            else
            {
                Console.WriteLine("compare fail!");
                t_img1.Dispose();
                t_img2.Dispose();
                //没有图片return true
                return true;
            }
        }

        public double compare_string(string s1, string s2)
        {
            int len1 = s1.Length, len2 = s2.Length, e = 0;
            for(int i = 0; i < len1 && i < len2; i++)
            {
                if (s1[i] == s2[i])
                    e += 1;
            }
            int l = len1 > len2 ? len1 : len2;
            return (double)e / (double)l; 
        }

        public double compare_string2(string a, string b)
        {
            int aLen = a.Length;
            int bLen = b.Length;

            if (aLen == 0) return aLen;
            if (bLen == 0) return bLen;
            int[,] v = new int[aLen + 1, bLen + 1];

            for (int i = 0; i <= aLen; ++i)
            {
                for (int j = 0; j <= bLen; ++j)
                {
                    if (i == 0)
                    {
                        v[i, j] = j;
                    }
                    else if (j == 0)
                    {
                        v[i, j] = i;
                    }
                    else if (a[i - 1] == b[j - 1])
                    {
                        v[i, j] = v[i - 1, j - 1];
                    }
                    else
                    {
                        v[i, j] = 1 + min(v[i - 1, j - 1], min(v[i, j - 1], v[i - 1, j]));
                    }
                }
            }
            return v[aLen, bLen];
        }

        public int min(int a, int b)
        {
            return a > b ? b : a;
        }

        public static List<bool> GetHash(Bitmap bmpSource)
        {
            List<bool> lResult = new List<bool>();
            //create new image with 16x16 pixel
            Bitmap bmpMin = new Bitmap(bmpSource, new Size(120, 90));
            for (int j = 0; j < bmpMin.Height; j++)
            {
                for (int i = 0; i < bmpMin.Width; i++)
                {
                    //reduce colors to true / false                
                    lResult.Add(bmpMin.GetPixel(i, j).GetBrightness() < 0.5f);
                }
            }
            return lResult;
        }

        

        public static Image CreateNonIndexedImage(string path)
        {
            using (var sourceImage = Image.FromFile(path))
            {
                var targetImage = new Bitmap(sourceImage.Width, sourceImage.Height,
                  PixelFormat.Format32bppArgb);
                using (var canvas = Graphics.FromImage(targetImage))
                {
                    canvas.DrawImageUnscaled(sourceImage, 0, 0);
                }
                return targetImage;
            }
        }


        public bool compare_autoid(int index1, int index2, int begin_autoid_index = 0)
        {
            JArray a1, a2;
            if (op_list[index1]["type"].ToString() == Operation.Drag.ToString() || op_list[index2]["type"].ToString() == Operation.MultiSelect.ToString())
                a1 = (JArray)op_list[index1]["from_element"]["autoids"];
            else
            {
                if (op_list[index1]["element"] != null)
                    a1 = (JArray)op_list[index1]["element"]["autoids"];
                else
                    a1 = null;
            }
            if (op_list[index2]["type"].ToString() == Operation.Drag.ToString() || op_list[index2]["type"].ToString() == Operation.MultiSelect.ToString())
                a2 = (JArray)op_list[index2]["from_element"]["autoids"];
            else
            {
                if (op_list[index2]["element"] != null)
                    a2 = (JArray)op_list[index2]["element"]["autoids"];
                else
                    a2 = null;
            }
            if (a1 != null && a2 != null)
            {
                if (a1.Count != a2.Count)
                {
                    return false;
                }
                else
                {
                    //从0开始也会区分excel中不同单元格之间focus的切换，从1开始看sheet
                    for (int i = begin_autoid_index; i < a1.Count; i++)
                    {
                        if (a1[i]["name"].ToString() != a2[i]["name"].ToString())
                        {
                            return false;
                        }
                    }
                    return true;
                }
            }
            else
                return false;
        }

        public bool check_intended(int op_index)
        {
            JObject current_op = op_list[op_index];
            if (current_op == null) return false;
            List<int> related_event_index = new List<int>();
            List<int> related_op_index = new List<int>();
            //System.Diagnostics.Debug.WriteLine(current_op.ToString());
            //Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MultiSelect, Drag, Move }
            JArray related_event_index_array;
            System.Diagnostics.Debug.WriteLine(current_op["type"].ToString());
            
            //检查uitree children
            if(form != null && op_index > 1 && op_index < op_list.Count)
            {
                if(form.ui_list != null)
                {
                    int current_event_index = (int)op_list[op_index - 1]["event_index"], ui_list_index1 = -1, ui_list_index2 = -1;
                    //System.Diagnostics.Debug.WriteLine("current_event_index: " + current_event_index.ToString());

                    for(int i = 0; i < form.ui_list.Count; i++)
                    {
                        if((int)form.ui_list[i]["event_index"] == current_event_index)
                        {
                            ui_list_index1 = i;
                        }
                        if((int)form.ui_list[i]["event_index"] == current_event_index - 1)
                        {
                            ui_list_index2 = i;
                        }
                        //System.Diagnostics.Debug.WriteLine(form.ui_list[i]["event_index"].ToString());
                    }
                    int covered_op_index = -1;
                    for(int i = 0; i < op_list.Count; i++)
                    {
                        if((int)op_list[i]["event_index"] == ui_list_index2 && op_list[i]["type"].ToString() != "WindowFocusChange")
                        {
                            covered_op_index = i;
                            break;
                        }
                    }
                    if(covered_op_index != -1) { 
                        System.Diagnostics.Debug.WriteLine("index1 and index2: " + ui_list_index1.ToString() + " " + ui_list_index2.ToString());
                    if(!compare_uitree_children(ui_list_index1, ui_list_index2))
                    {
                        System.Diagnostics.Debug.WriteLine(op_list[covered_op_index]["element"]["text"].ToString());
                        JObject op_object = op_list[covered_op_index];
                        //related_event_index.Add(114514);
                        related_event_index_array = new JArray(related_event_index);
                        //related_event_index.Remove(114514);
                        if(op_object["intended"] == null) { 
                            op_object.Add("intended", true);
                            op_object.Add("related_event_index", related_event_index_array);
                        }
                        else
                        {
                            op_object["intended"] = true;
                        }
                        op_list.Remove(op_list[covered_op_index]);
                        this.insert(op_object);
                    }
                    else
                    {
                        JObject op_object = op_list[covered_op_index];
                        //related_event_index.Add(114514);
                        related_event_index_array = new JArray(related_event_index);
                        //related_event_index.Remove(114514);
                        if(op_object["intended"] == null) { 
                            op_object.Add("intended", false);
                            op_object.Add("related_event_index", related_event_index_array);
                        }
                        op_list.Remove(op_list[covered_op_index]);
                        this.insert(op_object);
                    }
                    }
                }
                else System.Diagnostics.Debug.WriteLine("ui list is null");
            }
            else System.Diagnostics.Debug.WriteLine("form is null");
            

            related_event_index.Add((int)current_op["event_index"]);
            /*
            if(current_op["context"] != null && current_op["context"]["changed"].ToString() != "false")
            {
                JObject op_object = op_list[op_index - 1];
                related_event_index_array = new JArray(related_event_index);
                if(op_object["intended"] == null) { 
                    op_object.Add("intended", true);
                    op_object.Add("related_event_index", related_event_index_array);
                }
                else
                {
                    op_object["intended"] = true;
                }
                op_list.Remove(op_list[op_index - 1]);
                this.insert(op_object);
            }
            */
            if (current_op["data"] != null && current_op["data"].ToString() != "")
            {
                for(int i = op_index - 1; i >= 0; i--)
                {
                    if(compare_path(op_index, i))
                    {
                        related_op_index.Add(i);
                        related_event_index.Add((int)op_list[i]["event_index"]);
                    }
                }
                
            }

            /*
            //链式向上寻找uitree children内容
            for(int i = op_index; i >= 0; i--)
            {
                if (!check_influence_on_uitree((int)op_list[i]["event_index"]))
                {
                    if(i != op_index) 
                    { 
                        related_op_index.Add(i);
                        related_event_index.Add((int)op_list[i]["event_index"]);
                    }
                }
                else break;
            }
            */

            /// 判断Paste
            /// 检查此次操作是否为单击"粘贴",
            if (current_op["type"].ToString() == Operation.Paste.ToString())
            {
                related_event_index.Add((int)current_op["event_index"]);
                JObject op_object = current_op;
                int copy_index = -1, focuschange_index = -1, click_index = -1, sheettab_index = -1, drag_index = -1;
                List<int> copy_related_index = new List<int>();
                for(int i = op_index - 1; i >= 0; i--)
                {
                    if(op_list[i]["type"].ToString() == Operation.Copy.ToString())
                    {
                        copy_index = i;
                        related_event_index.Add((int)op_list[i]["event_index"]);      
                        break;
                    }
                }
                for(int i = op_index - 1; i >= 0; i--)
                {
                    if(op_list[i]["type"].ToString() == Operation.WindowFocusChange.ToString())
                    {
                        focuschange_index = i;
                        related_event_index.Add((int)op_list[i]["event_index"]);      
                        break;
                    }
                }
                for(int i = op_index - 1; i >= 0; i--)
                {
                    if(op_list[i]["type"].ToString() == Operation.Click.ToString() && op_list[i]["top_window"]["autoids"][0]["name"].ToString() == current_op["top_window"]["autoids"][0]["name"].ToString())
                    {
                        click_index = i;
                        related_event_index.Add((int)op_list[i]["event_index"]);      
                        break;
                    }
                }
                //System.Diagnostics.Debug.WriteLine("test1");

                if(copy_index != -1)
                {
                    if(op_list[copy_index - 1]["type"].ToString() == Operation.MultiSelect.ToString() || op_list[copy_index - 1]["type"].ToString() == Operation.Drag.ToString())
                    {
                        drag_index = copy_index - 1;
                        related_event_index.Add((int)op_list[drag_index]["event_index"]);
                    }
                }
                
                if(current_op["top_window"]["autoids"][0]["classname"].ToString() == "XLMAIN")
                {
                    //如果paste在excel中，向前找是否有切换sheet的操作
                    for(int i = op_index - 1; i >= 0; i--)
                    {
                        if(op_list[i]["top_window"]["autoids"][0]["classname"].ToString() == "XLMAIN")
                        {
                            if(op_list[i]["element"] != null && op_list[i]["element"]["autoids"][0]["autoid"].ToString() == "SheetTab")
                            {
                                sheettab_index = i;
                                related_event_index.Add((int)op_list[i]["event_index"]);      
                                break;
                            }
                        }
                        else
                        {
                            break;
                        }
                    }
                    //从copy向前找click/doubleclick
                    if(copy_index != -1)
                    {
                        int tem_i = -1;
                        for(int i = copy_index - 1; i >= 0; i--)
                        {
                            if(op_list[i]["type"].ToString() == Operation.Click.ToString() || op_list[i]["type"].ToString() == Operation.DoubleClick.ToString())
                            {
                                tem_i = i;
                                copy_related_index.Add(i);
                                related_event_index.Add((int)op_list[i]["event_index"]);   
                                break;
                            }
                        }
                        if(tem_i != -1) { 
                        for(int i = tem_i + 1; i < op_list.Count; i++)
                        {
                            if(compare_autoid(i, tem_i))
                            {
                                copy_related_index.Add(i);
                                related_event_index.Add((int)op_list[i]["event_index"]);
                            }
                            else break;
                        }
                        for(int i = tem_i - 1; i >= 0; i--)
                        {
                            if(compare_autoid(i, tem_i))
                            {
                                copy_related_index.Add(i);
                                related_event_index.Add((int)op_list[i]["event_index"]);
                            }
                            else break;
                        }
                        }
                    }
                }
                
                related_event_index_array = new JArray(related_event_index);

                if(copy_index != -1) { 
                    JObject copy = op_list[copy_index];
                    if(copy["intended"] == null) { 
                        copy.Add("intended", true);
                        copy.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        copy["intended"] = true;
                        copy["related_event_index"] = merge_JArray(related_event_index_array, (JArray)copy["related_event_index"]);
                    }
                    op_list.Remove(op_list[copy_index]);
                    this.insert(copy);
                }
                if(focuschange_index != -1) { 
                    JObject focuschange = op_list[focuschange_index];
                    if(focuschange["intended"] == null) { 
                        focuschange.Add("intended", true);
                        focuschange.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        focuschange["intended"] = true;
                        focuschange["related_event_index"] = merge_JArray(related_event_index_array, (JArray)focuschange["related_event_index"]);
                    }
                    op_list.Remove(op_list[focuschange_index]);
                    this.insert(focuschange);
                }
                if(click_index != -1) { 
                    JObject click_temp = op_list[click_index];
                    if(click_temp["intended"] == null) { 
                        click_temp.Add("intended", true);
                        click_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        click_temp["intended"] = true;
                        click_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)click_temp["related_event_index"]);
                    }
                    op_list.Remove(op_list[click_index]);
                    this.insert(click_temp);
                }
                if(drag_index != -1)
                {
                    JObject drag_temp = op_list[drag_index];
                    if(drag_temp["intended"] == null) { 
                        drag_temp.Add("intended", true);
                        drag_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        drag_temp["intended"] = true;
                        drag_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)drag_temp["related_event_index"]);
                    }
                    op_list.Remove(op_list[drag_index]);
                    this.insert(drag_temp);
                }
                //System.Diagnostics.Debug.WriteLine("test2");
                //System.Diagnostics.Debug.WriteLine("copy_related_index: " + copy_related_index.Count.ToString());
                
                if(sheettab_index != -1) { 
                    JObject sheettab_temp = op_list[sheettab_index];
                    if(sheettab_temp["intended"] == null) { 
                        sheettab_temp.Add("intended", true);
                        sheettab_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        sheettab_temp["intended"] = true;
                        sheettab_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)sheettab_temp["related_event_index"]);
                    }
                    op_list.Remove(op_list[sheettab_index]);
                    this.insert(sheettab_temp);
                }
                if(copy_related_index.Count > 0)
                {
                    for(int i = 0; i < copy_related_index.Count; i++)
                    {
                        //System.Diagnostics.Debug.WriteLine("copy_related_index: " + op_list[copy_related_index[i]].ToString());

                        JObject copy_related_temp = op_list[copy_related_index[i]];
                        if(copy_related_temp["intended"] == null) { 
                            copy_related_temp.Add("intended", true);
                            copy_related_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                        }
                        else
                        {
                            copy_related_temp["intended"] = true;
                            copy_related_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)copy_related_temp["related_event_index"]);
                        }
                        op_list.Remove(op_list[copy_related_index[i]]);
                        this.insert(copy_related_temp);
                    }
                }
                if(related_op_index.Count > 0)
                {
                    for(int i = 0; i < related_op_index.Count; i++)
                    {
                        //System.Diagnostics.Debug.WriteLine("copy_related_index: " + op_list[copy_related_index[i]].ToString());

                        JObject related_op_temp = op_list[related_op_index[i]];
                        if(related_op_temp["intended"] == null) { 
                            related_op_temp.Add("intended", true);
                            related_op_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                        }
                        else
                        {
                            related_op_temp["intended"] = true;
                            related_op_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)related_op_temp["related_event_index"]);
                        }
                        op_list.Remove(op_list[related_op_index[i]]);
                        this.insert(related_op_temp);
                    }
                }

                if (op_object["intended"] == null) { 
                    op_object.Add("intended", true);
                    op_object.Add("related_event_index", del_merged_op_index(related_event_index_array));
                }
                else
                {
                    op_object["intended"] = true;
                    op_object["related_event_index"] = merge_JArray(related_event_index_array, (JArray)op_object["related_event_index"]);
                }
                op_list.Remove(current_op);
                this.insert(op_object);
                System.Diagnostics.Debug.WriteLine("test3");

                return true;
            }
            else if(current_op["type"].ToString() == Operation.TextInput.ToString())
            {
                //切换到这个窗口
                //到上一个WindowFocusChange或者click，
                //related_event_index.Add((int)current_op["event_index"]);
                JObject op_object = current_op;
                int index = op_index;
                //System.Diagnostics.Debug.WriteLine("test0");

                for (int i = op_index; i >= 0; i--)
                {
                    try {
                        if(op_list[i]["element"] != null
                        && current_op["element"] != null
                        && op_list[i]["element"]["autoids"][0]["name"] != null
                        && current_op["element"]["autoids"][0]["name"] != null
                        && op_list[i]["element"]["autoids"][0]["name"].ToString() == current_op["element"]["autoids"][0]["name"].ToString())
                        {
                            index = i;
                            related_event_index.Add((int)op_list[i]["event_index"]);
                        }
                        else
                        {
                            break;
                        }
                    
                    }
                    catch
                    {
                        return false;
                    }
                }
                int focuschange_index = -1, sheettab_index = -1;
                //System.Diagnostics.Debug.WriteLine("test1");

                for (int i = op_index; i >= 0; i--)
                {
                    if(op_list[i]["type"].ToString() == Operation.WindowFocusChange.ToString())
                    {
                        focuschange_index = i;
                        related_event_index.Add((int)op_list[i]["event_index"]);      
                        break;
                    }
                }
                
                if(current_op["top_window"]["autoids"][0]["classname"].ToString() == "XLMAIN")
                {
                    //如果paste在excel中，向前找是否有切换sheet的操作
                    for(int i = op_index - 1; i >= 0; i--)
                    {
                        if(op_list[i]["top_window"]["autoids"][0]["classname"].ToString() == "XLMAIN")
                        {
                            if(op_list[i]["element"]["autoids"][0]["autoid"].ToString() == "SheetTab")
                            {
                                sheettab_index = i;
                                related_event_index.Add((int)op_list[i]["event_index"]);      
                                break;
                            }
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                
                //System.Diagnostics.Debug.WriteLine("test2");

                related_event_index_array = new JArray(related_event_index);

                for(;index <= op_index; index++)
                {
                    JObject temp = op_list[index];
                    if(temp["intended"] == null) { 
                        temp.Add("intended", true);
                        temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        temp["intended"] = true;
                        temp["related_event_index"] =  merge_JArray(related_event_index_array, (JArray)temp["related_event_index"]);
                    }
                    op_list.Remove(op_list[index]);
                    this.insert(temp);
                }
                //System.Diagnostics.Debug.WriteLine("test3");

                if (focuschange_index != -1) { 
                    JObject focuschange = op_list[focuschange_index];
                    if(focuschange["intended"] == null) { 
                        focuschange.Add("intended", true);
                        focuschange.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        focuschange["intended"] = true;
                        //System.Diagnostics.Debug.WriteLine(focuschange["related_event_index"].ToString());
                        focuschange["related_event_index"] = merge_JArray(related_event_index_array, (JArray)focuschange["related_event_index"]);
                    }
                    op_list.Remove(op_list[focuschange_index]);
                    this.insert(focuschange);
                }
                
                if(sheettab_index != -1) { 
                    JObject sheettab_temp = op_list[sheettab_index];
                    if(sheettab_temp["intended"] == null) { 
                        sheettab_temp.Add("intended", true);
                        sheettab_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                    }
                    else
                    {
                        sheettab_temp["intended"] = true;
                        sheettab_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)sheettab_temp["related_event_index"]);
                    }
                    op_list.Remove(op_list[sheettab_index]);
                    this.insert(sheettab_temp);
                }
                if(related_op_index.Count > 0)
                {
                    for(int i = 0; i < related_op_index.Count; i++)
                    {
                        //System.Diagnostics.Debug.WriteLine("copy_related_index: " + op_list[copy_related_index[i]].ToString());

                        JObject related_op_temp = op_list[related_op_index[i]];
                        if(related_op_temp["intended"] == null) { 
                            related_op_temp.Add("intended", true);
                            related_op_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                        }
                        else
                        {
                            related_op_temp["intended"] = true;
                            related_op_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)related_op_temp["related_event_index"]);
                        }
                        op_list.Remove(op_list[related_op_index[i]]);
                        this.insert(related_op_temp);
                    }
                }
                //System.Diagnostics.Debug.WriteLine("test4");

                return true;
            }
            else if(current_op["type"].ToString() == Operation.WindowOpen.ToString() || current_op["type"].ToString() == Operation.WindowClose.ToString())
            {
                related_event_index.Add((int)current_op["event_index"]);
                JObject op_object = current_op;
                op_object.Add("intended", true);
                related_event_index_array = new JArray(related_event_index);
                op_object.Add("related_event_index", related_event_index_array);
                ///重新插入
                op_list.Remove(current_op);
                this.insert(op_object);
                if(related_op_index.Count > 0)
                {
                    for(int i = 0; i < related_op_index.Count; i++)
                    {
                        //System.Diagnostics.Debug.WriteLine("copy_related_index: " + op_list[copy_related_index[i]].ToString());

                        JObject related_op_temp = op_list[related_op_index[i]];
                        if(related_op_temp["intended"] == null) { 
                            related_op_temp.Add("intended", true);
                            related_op_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                        }
                        else
                        {
                            related_op_temp["intended"] = true;
                            related_op_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)related_op_temp["related_event_index"]);
                        }
                        op_list.Remove(op_list[related_op_index[i]]);
                        this.insert(related_op_temp);
                    }
                }
                return true;
            }
            else
            {
                JObject op_object = current_op;
                related_event_index_array = new JArray(related_event_index);
                
                if(related_op_index.Count > 0)
                {
                    for(int i = 0; i < related_op_index.Count; i++)
                    {
                        //System.Diagnostics.Debug.WriteLine("copy_related_index: " + op_list[copy_related_index[i]].ToString());

                        JObject related_op_temp = op_list[related_op_index[i]];
                        if(related_op_temp["intended"] == null) { 
                            related_op_temp.Add("intended", true);
                            related_op_temp.Add("related_event_index", del_merged_op_index(related_event_index_array));
                        }
                        else
                        {
                            related_op_temp["related_event_index"] = merge_JArray(related_event_index_array, (JArray)related_op_temp["related_event_index"]);
                        }
                        op_list.Remove(op_list[related_op_index[i]]);
                        this.insert(related_op_temp);
                    }
                    if(op_object["intended"] == null) { 
                        op_object.Add("intended", true);
                        op_object.Add("related_event_index", related_event_index_array);
                    }
                    else
                    {
                       op_object["intended"] = true;
                    }
                    op_list.Remove(current_op);
                    this.insert(op_object);
                }
                else { 
                    if(op_object["intended"] == null) { 
                        op_object.Add("intended", false);
                        op_object.Add("related_event_index", related_event_index_array);
                        ///重新插入
                        op_list.Remove(current_op);
                        this.insert(op_object);
                    }
                }
                return false;
            }
            return false;
        }
    
        public void check_all_op_intended()
        {
            for(int i = 0; i < op_list.Count; i++)
            {
                if(op_list[i]["intended"] == null)
                {
                    check_intended(i);
                }
            }
            for(int i = op_list.Count - 1; i >= 0; i--)
            {
                if(op_list[i]["type"].ToString() == Operation.Click.ToString() && (bool)op_list[i]["intended"] == true)
                {
                    for(int j = i - 1; j >= 0; j--)
                    {
                        if((bool)op_list[j]["intended"] == true && op_list[j]["type"].ToString() != Operation.Click.ToString()) break;
                        else
                        {
                            op_list[j]["intended"] = false;
                        }
                    }
                }
            }
        }
        
        //合并两个JArray并去重
        public JArray merge_JArray(JArray x, JArray y)
        {
            //存在x和y指向同一个JArray的可能，如此情况下会无限循环
            if (x == y)
                return x;
            for (int i = 0; i < y.Count; i++)
            {
                System.Diagnostics.Debug.Write(i.ToString() + ": " + y[i].ToString() + ",y.Count: " + y.Count.ToString() + ",");
                x.Add(y[i]);
            }
            System.Diagnostics.Debug.WriteLine(" ");

            for (int i = 0; i < x.Count; i++)
            {
                for(int j = i + 1; j < x.Count; j++)
                {
                    if(x[i].ToString() == x[j].ToString())
                    {
                        x.RemoveAt(j);
                    }
                }
            }
            
            return del_merged_op_index(x);
        }
    
        public JArray del_merged_op_index(JArray x)
        {
            for(int i = 0; i < x.Count; i++)
            {
                bool t = true;
                for(int j = 0; j < op_list.Count; j++)
                {
                    if((int)op_list[j]["event_index"] == (int)x[i])
                    {
                        t = false;
                        break;
                    }
                }
                if (t)
                {
                    x.Remove(x[i]);
                    i--;
                }
            }
            return x;
        }
        //index1,2：operation在op_list中的index，begin_autoid_index：从autoid的第几项开始比较
        
        public bool compare_path(int index1, int index2)
        {
            string s1 = "", s2 = "";

            if (op_list[index1]["type"].ToString() == Operation.Drag.ToString() || op_list[index1]["type"].ToString() == Operation.MultiSelect.ToString())
                s1 = op_list[index1]["from_element"]["path"].ToString();
            else { 
                if(op_list[index1]["element"] != null && op_list[index1]["element"]["path"] != null)
                    s1 = op_list[index1]["element"]["path"].ToString();
                else
                {
                    if(op_list[index1]["data"] != null && op_list[index1]["data"].ToString() != "")
                        s1 = op_list[index1]["data"].ToString();
                }
            }

            if (op_list[index2]["type"].ToString() == Operation.Drag.ToString() || op_list[index2]["type"].ToString() == Operation.MultiSelect.ToString())
                s2 = op_list[index2]["from_element"]["path"].ToString();
            else { 
                if(op_list[index2]["element"] != null && op_list[index2]["element"]["path"] != null)
                    s2 = op_list[index2]["element"]["path"].ToString();
                else
                {
                    if(op_list[index2]["data"] != null && op_list[index1]["data"].ToString() != "")
                        s2 = op_list[index2]["data"].ToString();
                }
            }
            
            if(s1 != "" && s2 != "")
            {
                for(int i = 0; i < s1.Length && i < s2.Length; i++)
                {
                    if(s1[i] != s2[i])
                    {
                        return false;
                    }
                }
                return true;
            }
            return false;
        }
        
        //true 两个uitree的children相同，
        public bool compare_uitree_children(int index1, int index2)
        {
            System.Diagnostics.Debug.WriteLine("index1: " + index1.ToString());
            if(index1 >= 0 && index1 < form.ui_list.Count && index2 >= 0 && index2 < form.ui_list.Count && index1 != index2)
            {
                JArray a1, a2;
                a1 = (JArray)form.ui_list[index1]["uitree"]["children"];
                a2 = (JArray)form.ui_list[index2]["uitree"]["children"];
                return compare_uitree_children_recursively(a1, a2);
            }
            else 
            {  
                System.Diagnostics.Debug.WriteLine("index out of range");

                return false;
            }
        }

        public bool compare_uitree_children_recursively(JArray a1, JArray a2)
        {
            if(a1 == null || a2 == null || a1.Count != a2.Count)
            { 
                //System.Diagnostics.Debug.WriteLine("a1 count != a2 count");
                return false;
            }
            for(int i = 0; i < a1.Count; i++)
            {
                if(a1[i]["name"].ToString() != a2[i]["name"].ToString()) 
                { 
                    //System.Diagnostics.Debug.WriteLine("a1 name: " + a1[i]["name"].ToString());
                    //System.Diagnostics.Debug.WriteLine("a2 name: " + a2[i]["name"].ToString());
                    return false;
                }
                if(!compare_uitree_children_recursively((JArray)a1[i]["children"], (JArray)a2[i]["children"]))
                { 
                    return false;
                }
            }
            return true; 
        }
    
        //传入event_index，检查当前event操作位置的是否在上一个uitree中出现，出现返回true，未出现发放false
        public bool check_influence_on_uitree(int event_index)
        {
            if(event_index == 0) return false;
            string text = null;
            for(int i = 0; i < op_list.Count; i++)
            {
                if((int)op_list[i]["event_index"] == event_index) { 
                    if(op_list[i]["element"] != null)
                    {
                        text = op_list[i]["element"]["text"].ToString();
                    }
                    else if(op_list[i]["from_element"] != null)
                    {
                        text = op_list[i]["from_element"]["text"].ToString();
                    }
                    else
                        return false;
                }
            }
            for(int i = 0; i < form.ui_list.Count; i++)
            {
                if(event_index - 1 == (int)form.ui_list[i]["event_index"])
                {
                    JArray array = (JArray)form.ui_list[i]["uitree"]["children"];
                    return search_in_uitree_children_recursively(array, text) > 0 ? true : false;
                }
            }
            return false;
        }

        public int search_in_uitree_children_recursively(JArray array, string name)
        {
            if(array == null) return 0;
            int ret = 0;
            for(int i = 0; i < array.Count; i++)
            {
                if(array[i]["name"].ToString() == name) 
                { 
                    ret++;
                }
                ret += search_in_uitree_children_recursively((JArray)array[i]["children"], name);
            }
            return ret;
        }

    }


}
