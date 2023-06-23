using System;
using System.Net;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Newtonsoft.Json.Linq;
using System.Windows.Automation;
using System.Diagnostics;

namespace WinEvents
{
    public class WordExtension
    {
        Utils.WebSocket ws = null;
        public void start(int port)
        {
            Trace.WriteLine("WordExtension start");
            if (ws == null)
            {
                ws = new Utils.WebSocket();
            }
            ws.on_receive += new Utils.WebSocket.Receive(receive);
            ws.run(port);
        }

        public void stop()
        {
            if (ws != null)
            {
                ws.stop();
            }
        }

        public void receive(string message)
        {
            Console.WriteLine("received: " + message);
            Trace.WriteLine("received by word extension: " + message);
            try
            {
                var jsonObject = JObject.Parse(message);
            }
            catch { }

        }

        public void send(string message)
        {
            ws.send(message);
        }

    }
}


