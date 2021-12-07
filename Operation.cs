using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Permissions;
using System.IO;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WinEvents {
    enum Operation { Event, Copy, Paste, Save, WindowFocusChanged, WindowOpened, Return, Rename, Confirm, Cancel }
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

        public bool new_event(JObject current_event) {
            JObject op_object = new JObject();
            op_object.Add("type", Operation.Event.ToString());
            op_object.Add("data", current_event);
            op_list.Add(op_object);
            check_merge();
            return true;
        }

        /// <summary>
        /// 键盘事件单独处理？
        /// </summary>
        /// <param name="current_event"></param>
        /// <returns></returns>
        public bool new_event_keyboard(JObject current_event,JObject last_event) {
            if (current_event["keydata"].ToString() == "C" && current_event["keys"].ToString().Contains("LControlKey")) {
                // 复制
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Copy.ToString());
                /// 获取复制内容
                string data = "";
                if (current_event["window"].HasValues && current_event["window"]["type"].ToString() == "txt") {// || last_op_1["data"]["window"]["type"] == "word"
                    data = current_event["window"]["selected"].ToString();
                } else if (current_event["window"].HasValues && current_event["window"]["selected"].HasValues && current_event["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                    data = current_event["window"]["selected"]["value"].ToString();
                }
                op_object.Add("data", data);
                op_list.Add(op_object);
            } else if (current_event["keydata"].ToString() == "V" && current_event["keys"].ToString().Contains("LControlKey")) {
                // 粘贴
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Paste.ToString());
                string position = "";
                JArray parents= new JArray();
                if (last_event["window"].HasValues && last_event["window"]["selected"].HasValues && last_event["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                    position += last_event["window"]["selected"]["pos"].ToString();
                }
                if (last_event["window"].HasValues  && last_event["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                    parents=(JArray)last_event["window"]["parent"];
                }
                op_object.Add("position", position);
                op_object.Add("parent", parents);
                op_list.Add(op_object);
            } else if (current_event["keydata"].ToString() == "S" && current_event["keys"].ToString().Contains("LControlKey")) {
                // 保存
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Save.ToString());
                string data = "";
                if (current_event["window"].HasValues) {
                    data = current_event["window"]["name"].ToString();
                }
                op_object.Add("data", data);
                op_list.Add(op_object);
            } else if (current_event["keydata"].ToString() == "Return")
            {
                // 确认
                JObject op_object = new JObject();
                op_object.Add("type", Operation.Return.ToString());
                //string data = "";
                //if (current_event["window"].HasValues)
                //{
                //    data = current_event["window"]["name"].ToString();
                //}
                //op_object.Add("data", data);
                op_list.Add(op_object);
            }
            return true;
        }


        public bool window_focus_changed(string window_info) {
            if (op_list.HasValues) { 
                // 如果上一事件是WindowOpened就忽略
                JObject current_op = (JObject)op_list.Last();
                if (current_op["type"].ToString() == Operation.WindowOpened.ToString()) {
                    return true;
                }
                // 删除一次左键点击
                if (current_op["type"].ToString() == Operation.Event.ToString() &&
                    current_op["data"]["type"].ToString() == "mouse" &&
                    current_op["data"]["button"].ToString() == "Left") {
                    op_list.Remove(current_op);
                }
            }
            // 替换成切换窗口
            JObject op_object = new JObject();
            op_object.Add("type", Operation.WindowFocusChanged.ToString());
            op_object.Add("data", window_info);
            op_list.Add(op_object);
            return true;
        }

        public bool window_opened(string window_info) {
            if (op_list.HasValues) {
                // 删除一次双击
                JObject current_op = (JObject)op_list.Last();
                if (current_op["type"].ToString() == Operation.Event.ToString() &&
                    current_op["data"]["type"].ToString() == "mouse" &&
                    current_op["data"]["button"].ToString() == "Left" &&
                    current_op["data"]["clicks"].ToString() == "2") {
                    op_list.Remove(current_op);
                }
            }
            // 替换成切换窗口
            JObject op_object = new JObject();
            op_object.Add("type", Operation.WindowOpened.ToString());
            op_object.Add("data", window_info);
            op_list.Add(op_object);
            return true;
        }

        /// <summary>
        /// 检查一下有没有可以merge成operation的event
        /// </summary>
        /// <returns></returns>
        private bool check_merge() {
            JObject current_op = (JObject)op_list.Last();
            JObject last_op_1 = (JObject)op_list.Last().Previous;
            //JObject last_op_2 = (JObject)op_list.Last.Previous.Previous;

            /// 判断Copy
            /// 检查此次操作是否为单击"复制",
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                (current_op["data"]["element"].ToString().Contains("复制") || current_op["data"]["element"].ToString().Contains("Copy"))) {
                /// 上次单击是否为右键按下，
                if (last_op_1["data"]["type"].ToString() == "mouse" && last_op_1["data"]["button"].ToString() == "Right") {
                    /// 如果是则记录为一次“copy”操作
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.Copy.ToString());
                    /// 获取复制内容
                    string copy_data = "";
                    if (last_op_1["data"]["window"]["type"].ToString() == "txt") {// || last_op_1["data"]["window"]["type"] == "word"
                        copy_data = last_op_1["data"]["window"]["selected"].ToString();
                    } else if (last_op_1["window"].HasValues && last_op_1["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                        copy_data = last_op_1["window"]["selected"]["value"].ToString();
                    }
                    op_object.Add("data", copy_data);
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    op_list.Add(op_object);
                    return true;
                }
            }

            /// 判断Paste
            /// 检查此次操作是否为单击"粘贴",
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                (current_op["data"]["element"].ToString().Contains("粘贴") || current_op["data"]["element"].ToString().Contains("Paste"))) {
                /// 上次单击是否为右键按下，
                if (last_op_1["data"]["type"].ToString() == "mouse" && last_op_1["data"]["button"].ToString() == "Right") {
                    /// 如果是则记录为一次“paste”操作
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.Paste.ToString());
                    /// 获取复制内容
                    string paste_data = "";
                    /*
                    if (last_op_1["data"]["window"]["type"].ToString() == "txt") {// || last_op_1["data"]["window"]["type"] == "word"
                        paste_data = last_op_1["data"]["window"]["selected"].ToString();
                    }
                    */
                    if (last_op_1["window"].HasValues && last_op_1["window"]["type"].ToString() == "excel") {// || last_op_1["data"]["window"]["type"] == "word"
                        paste_data = last_op_1["window"]["selected"]["pos"].ToString();
                    }
                    op_object.Add("data", paste_data);
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    op_list.Add(op_object);
                    return true;
                }
            }

            /// 判断Rename
            /// 检查此次操作是否为单击"重命名",
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                (current_op["data"]["element"].ToString().Contains("重命名") || current_op["data"]["element"].ToString().Contains("Rename")))
            {
                /// 上次单击是否为右键按下，
                if (last_op_1["data"]["type"].ToString() == "mouse" && last_op_1["data"]["button"].ToString() == "Right")
                {
                    /// 如果是则记录为一次“rename”操作
                    JObject op_object = new JObject();
                    op_object.Add("type", Operation.Rename.ToString());

                    /// 获取重命名内容
                    //string paste_data = "";
                    ///*
                    //if (last_op_1["data"]["window"]["type"].ToString() == "txt") {// || last_op_1["data"]["window"]["type"] == "word"
                    //    paste_data = last_op_1["data"]["window"]["selected"].ToString();
                    //}
                    //*/
                    //op_object.Add("data", paste_data);
                    /// 且删除前两次操作
                    op_list.Remove(current_op);
                    op_list.Remove(last_op_1);
                    op_list.Add(op_object);
                    return true;
                }
            }

            /// 判断Click
            /// 检查此次操作元素非空
            if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                current_op["data"]["button"].ToString() == "Left")
            {
                if (current_op["data"]["element"].ToString() != "")
                {
                    if (current_op["data"]["element"].ToString().Contains("确定") || current_op["data"]["element"].ToString().Contains("Confirm"))
                    {
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.Confirm.ToString());
                        op_list.Remove(current_op);
                        op_list.Add(op_object);
                        return true;
                    }
                    else if (current_op["data"]["element"].ToString().Contains("取消") || current_op["data"]["element"].ToString().Contains("Cancel"))
                    {
                        JObject op_object = new JObject();
                        op_object.Add("type", Operation.Cancel.ToString());
                        op_list.Remove(current_op);
                        op_list.Add(op_object);
                        return true;
                    }
                }
            }

            return true;
        }

        [PermissionSet(SecurityAction.Demand, Name = "FullTrust")]
        public int file_watcher()
        {
            FileSystemWatcher fsWatcher = new FileSystemWatcher();
            fsWatcher.Path = "C:\\";  

            fsWatcher.NotifyFilter = NotifyFilters.LastAccess |    //上一次打开的日期。 
                                     NotifyFilters.LastWrite |     //上一次写入内容的日期
                                     NotifyFilters.FileName |      //文件名
                                     NotifyFilters.DirectoryName | //目录名
                                     NotifyFilters.Size;           //大小

            //监听子目录
            fsWatcher.IncludeSubdirectories = true;
            //监听文件类型
            fsWatcher.Filter = "*.txt";

            //添加事件处理
            fsWatcher.Renamed += new RenamedEventHandler(OnRenamed);

            fsWatcher.EnableRaisingEvents = true;
            return 0;
        }
        //重命名时的处理
        private void OnRenamed(Object source, FileSystemEventArgs e)
        {
            JObject op_object = new JObject();
            op_object.Add("type", Operation.Rename.ToString());
            op_object.Add("path", e.FullPath);
            Console.WriteLine("File: {0} {1}", e.FullPath, e.ChangeType);
            Console.WriteLine(op_object["type"].ToString());
            Console.WriteLine(op_list.Last()["type"].ToString());
            op_list.Add(op_object);
            //Console.WriteLine(op_list.Last()["type"].ToString());

            JObject current_op = (JObject)op_list.Last();
            JObject last_op_1 = (JObject)op_list.Last().Previous;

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
                    op_list.Add(op_object);
                }
                /// 上次操作是否为两次单击
                else if (current_op["type"].ToString() == Operation.Event.ToString() && current_op["data"]["type"].ToString() == "mouse" &&
                (current_op["data"]["clicks"].ToString().Contains("2")))
                {
                    ;
                }
            }
        }
    }


}
