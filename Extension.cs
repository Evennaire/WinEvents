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
            ws.run(port);
        }

        public void stop() {
            if (ws != null) {
                ws.stop();
            }
        }

        public void receive(string message) {
            Console.WriteLine("received: " + message);
            Trace.WriteLine("received by extension : " + message);
            try {
                var jsonObject = JObject.Parse(message);
                Console.WriteLine(jsonObject.ToString());

                /// 测试object
                if (jsonObject.ContainsKey("left")) {
                    UITree.highlight(jsonObject, null);
                }



            } catch { }
            


            // if type = add event?

        }

        public void send(string message) {
            ws.send(message);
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

