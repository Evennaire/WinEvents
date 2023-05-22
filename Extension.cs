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
    public class Extension {
        WebSocket ws = null;
        Form1 mainForm = null;
        JsonSerializer _jsonSerializer = null;
        JsonSerializerSettings settings = null;

        public string task_token = "undefined";

        public Extension(Form1 _mainForm) {
            mainForm = _mainForm;
            settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All, MaxDepth = 128 };
            _jsonSerializer = JsonSerializer.Create(settings);
        }
        public void start(int port) {
            Trace.WriteLine("Extension start");
            if (ws == null) {
                ws = new WebSocket();
            }
            ws.on_receive += new WebSocket.Receive(receive);
            Console.WriteLine("starting on port");
            ws.run(port);
        }

        public void stop() {
            if (ws != null) {
                ws.stop();
            }
        }

        public void receive(string message) {
            //Console.WriteLine("received: " + message);
            Trace.WriteLine("received by extension : " + message);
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

                    if (mainForm != null) {
                        JObject new_event = new JObject(jsonObject);
                        mainForm.event_list_add(new_event);
                        

                        new_event.Add("type", "chrome");
                        new_event.Remove("uitree");

                        new_event.Add("uncomplete", 0);
                        SmartRecommender.getInstance().addNewRecentEvents(new_event);
                    }
                } else if (received["cmd"].ToString() == "AutomateDone") { 
                    Console.WriteLine(received.ToString());
                    JObject jsonObject = (JObject)received["data"];// data: {op, success}
                    string op = jsonObject["op"].ToString();
                    bool success = (bool)jsonObject["success"];
                    if (mainForm.script.todo_status == ShowEvent.TODO_STATUS.TODO && mainForm.script.todo_type == op) {
                        if (success) {
                            mainForm.script.todo_status = ShowEvent.TODO_STATUS.SUCCESS;
                        } else {
                            mainForm.script.todo_status = ShowEvent.TODO_STATUS.FAIL;
                        }
                    }
                }
                
                

            } catch (Exception e) {
                Console.WriteLine("exception: " + e.ToString());
            }



            // if type = add event?

        }

        public void send(string message) {
            ws.send(message);
            Console.WriteLine("sent: " + message);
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


    }
}

