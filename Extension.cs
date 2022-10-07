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

namespace WinEvents {
    public class Extension {
        WebSocket ws = null;

        Form1 mainForm = null;
        public Extension(Form1 _mainForm) {
            mainForm = _mainForm;
        }
        public void start() {
            if (ws == null) {
                ws = new WebSocket();
            }
            ws.on_receive += new WebSocket.Receive(receive);
            ws.run();
        }

        public void stop() {
            if (ws != null) {
                ws.stop();
            }
        }

        public void receive(string message) {
            Console.WriteLine("received: " + message);

            try {

                var jsonObject = JObject.Parse(message);
                
                /// 输出
                JObject tmp = new JObject(jsonObject);
                tmp.Remove("uitree");
                tmp.Remove("focused_element");
                Console.WriteLine(tmp.ToString());

                /// 测试object
                if (jsonObject.ContainsKey("left")) {
                    UITree.highlight(jsonObject, null);
                }

                if (mainForm != null) {
                    JObject new_event = new JObject(jsonObject);
                    mainForm.event_list_add(new_event);
                    new_event.Add("type", "chrome");
                    new_event.Remove("uitree");


                    // 记录uitree (DOM Tree)
                    if (mainForm.ui_list != null && jsonObject.ContainsKey("uitree")) {
                        JObject uitree_item = new JObject();
                        uitree_item.Add("type", "chrome");
                        uitree_item.Add("event_index", new_event["event_index"]);
                        uitree_item.Add("uitree", jsonObject["uitree"]);
                        mainForm.ui_list.Add(uitree_item);
                    }

                    new_event.Add("uncomplete", 0);

                }

            } catch(Exception e) {
                Console.WriteLine(e.ToString());
            }
            


            // if type = add event?

        }

        public void send(string message) {
            ws.send(message);
            Console.WriteLine("send: " + message);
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

    }
}

