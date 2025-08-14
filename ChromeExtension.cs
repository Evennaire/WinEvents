using System;
using System.Net;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Newtonsoft.Json.Linq;
using System.Windows.Automation;
using System.Threading;
using Newtonsoft.Json;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;

namespace WinEvents {
    public class ChromeExtension {
        Utils.WebSocket ws = null;
        Form1_Main mainForm = null;
        JsonSerializer _jsonSerializer = null;
        JsonSerializerSettings settings = null;

        public string task_token = "undefined";

        public ChromeExtension(Form1_Main _mainForm) {
            mainForm = _mainForm;
            settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All, MaxDepth = 128 };
            _jsonSerializer = JsonSerializer.Create(settings);
        }
        public void start(int port) {
            Trace.WriteLine("Extension start");
            if (ws == null) {
                ws = new Utils.WebSocket(mainForm);
            }
            ws.on_receive += new Utils.WebSocket.Receive(receive);
            ws.run(port);
        }

        public void stop() {
            Trace.WriteLine("Extension stop");
            if (ws != null) {
                ws.stop();
                ws = null;
            }
        }

        public void receive(string message) {
            //Console.WriteLine("received: " + message);
            string msg_print = "";
            if (message.Length > 200) {
                msg_print = message.Substring(0, 200);
            } else {
                msg_print = message;
            }
            Console.WriteLine("received by extension : " + message.Length + " " + msg_print);
            Console.Out.Flush();
            try {

                JObject received = (JObject)JsonConvert.DeserializeObject<JObject>(message, settings).ToObject(typeof(object), _jsonSerializer);//JObject.Parse(message);

                if (received["cmd"].ToString() == "AddEvent") {

                    JObject jsonObject = (JObject)received["data"];
                    
                    /// 输出
                    JObject tmp = new JObject(jsonObject);
                    tmp.Remove("uitree");
                    tmp.Remove("focused_element");
                    //Console.WriteLine(tmp.ToString());

                    /// 测试object
                    if (jsonObject.ContainsKey("left")) {
                        UITree.highlight(jsonObject, null);
                    }

                    
                    if (mainForm != null && Utils.recording) {
                        // 记录事件
                        JObject new_event = new JObject(jsonObject);
                        mainForm.event_list_add(new_event);
                        

                        new_event.Add("type", "chrome");
                        new_event.Add("clipboard", UIController.get_clipboard());
                        new_event.Remove("uitree");
                        new_event.Remove("capture");


                        // 记录uitree (DOM Tree)
                        if (mainForm.ui_list != null && jsonObject.ContainsKey("uitree")) {
                            //UITree.capture_screen(task_token, (Int32)new_event["event_index"]);// todo: 采用上一帧的frame


                            // 保存截图
                            if (jsonObject.ContainsKey("capture")) {
                                string base64 = jsonObject["capture"].ToString();
                                base64 = base64.Substring(base64.IndexOf(',') + 1);
                                byte[] byteBuffer = Convert.FromBase64String(base64);
                                MemoryStream memoryStream = new MemoryStream(byteBuffer);
                                memoryStream.Position = 0;
                                using (Bitmap image = (Bitmap)Bitmap.FromStream(memoryStream)) { //image =  Global.Base64StringToBitmap(base64)
                                    string path = Path.Combine(Utils.log_dir, task_token, Utils.screenshot_prefix + task_token + "_" + (Int32)new_event["event_index"] + Utils.screenshot_suffix);
                                    image.Save(path);
                                }
                                memoryStream.Close();
                                memoryStream = null;
                                byteBuffer = null;
                            }



                            JObject uitree_item = new JObject();
                            uitree_item.Add("event_index", new_event["event_index"]);
                            uitree_item.Add("uitree", jsonObject["uitree"]);
                            ((JObject)uitree_item["uitree"]).Add("type", "dom");
                            mainForm.ui_list_add(uitree_item);
                        }

                        new_event.Add("uncomplete", 0);
                        mainForm.TryWriteEventToFile(new_event);
                    } else if (mainForm != null && mainForm.task_graph != null && Utils.selecting) {
                        // 选择参数
                        if (jsonObject["type_from_chrome"].ToString() == "click") {
                            mainForm.task_graph.on_chrome_element_clicked(jsonObject);
                        }
                        
                    }

                    

                } else if (received["cmd"].ToString() == "AutomateDone") { 
                    JObject jsonObject = (JObject)received["data"];// data: {op, success, new_element, new_top_window}
                    string op = jsonObject["op"].ToString();
                    bool success = (bool)jsonObject["success"];
                    JObject new_element = jsonObject["new_element"] as JObject;
                    JObject new_top_window = jsonObject["new_top_window"] as JObject;
                    if (mainForm.script != null) {
                        Console.WriteLine(mainForm.script.todo_type + " ==? " + op);
                        Console.Out.Flush();
                        if (Utils.automating && mainForm.script.todo_status == Runner.TODO_STATUS.TODO && (mainForm.script.todo_type == op || op == "Fail")) {
                            if (success) {
                                mainForm.script.todo_status = Runner.TODO_STATUS.SUCCESS;
                            } else {
                                mainForm.script.todo_status = Runner.TODO_STATUS.FAIL;
                            }

                            mainForm.script.element_info_chrome_sent_back = new_element;
                            mainForm.script.new_top_window_chrome_sent_back = new_top_window;

                            Thread.Sleep(100);
                            if (mainForm!= null && mainForm.script != null) {
                                Console.WriteLine(mainForm.script.todo_status.ToString());
                                Console.Out.Flush();
                            }
                            //
                            Console.WriteLine("semaphore released from AutomateDone");
                            Console.Out.Flush();
                            Utils.semaphore.Release();
                            Utils.waiting_cnt -= 1;
                        }
                    }
                } else if (received["cmd"].ToString() == "UITreeDone") {
                    JObject jsonObject = (JObject)received["data"];// data: {op, success}
                    JObject uitree = jsonObject["uitree"] as JObject;
                    bool success = (bool)jsonObject["success"];
                    if (mainForm.script != null && Utils.getting_uitree) {
                        //Console.WriteLine(mainForm.script.todo_type + " " + op);
                        mainForm.script.uitree = uitree;
                        Utils.getting_uitree = false;

                        Console.WriteLine("semaphore released from UITreeDone");
                        Console.Out.Flush();
                        Utils.semaphore.Release();
                        Utils.waiting_cnt -= 1;
                    }
                    
                }



            } catch (Exception e) {
                Console.WriteLine("exception: " + e.ToString());
                Console.Out.Flush();
                if (message == "undefined" && mainForm.script != null) {
                    if (mainForm.script.todo_status == Runner.TODO_STATUS.TODO) {
                        mainForm.script.todo_status = Runner.TODO_STATUS.FAIL;
                    }
                    Console.WriteLine("semaphore released from chrome extension excpetion");
                    Console.Out.Flush();
                    Utils.semaphore.Release();
                    Utils.waiting_cnt -= 1;
                }
            }



            // if type = add event?

        }

        public void send(string message) {
            ws.send(message);
            //Console.WriteLine("sent: " + message);
        }

        public void get_element_from_cursor(int x, int y, int top_x, int top_y) {
            JObject request = new JObject();
            request["type"] = "get";
            request["cmd"] = "getElementFromCursor";
            request["x"] = x;
            request["y"] = y;
            request["top_x"] = top_x;
            request["top_y"] = top_y;
            send(request.ToString());
        }

        public void send_test() {
            JObject request = new JObject();
            request["type"] = "test";
            send(request.ToString());
        }


        public void start_chrome() {
            JObject send_op = new JObject {
                { "type", "start" }
            };
            send(send_op.ToString(formatting: Formatting.None));
        }

        public void stop_chrome() {
            JObject send_op = new JObject {
                { "type", "stop" }
            };
            send(send_op.ToString(formatting: Formatting.None));
        }


    }
}

