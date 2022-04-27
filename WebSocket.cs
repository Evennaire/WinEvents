using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using Fleck;
using System.Net;
using System.Net.Sockets;

namespace WinEvents {
    internal class WebSocket {
        List<IWebSocketConnection> allSockets = new List<IWebSocketConnection>();
        void setup_server() {
            string address = "localhost";
            string name = Dns.GetHostName();
            IPAddress[] ipadrlist = Dns.GetHostAddresses(name);
            foreach (IPAddress ipadr in ipadrlist) {
                if (ipadr.AddressFamily.Equals(AddressFamily.InterNetwork) && !ipadr.ToString().StartsWith("127.0.0")) {
                    Console.WriteLine(ipadr.ToString());
                    address = ipadr.ToString();
                }
            }

            FleckLog.Level = LogLevel.Debug;

            var server = new WebSocketServer("ws://" + address + ":50000");
            server.Start(socket => {
                socket.OnOpen = () => {
                    Console.WriteLine("Open!");
                    allSockets.Add(socket);
                };
                socket.OnClose = () => {
                    Console.WriteLine("Close!");
                    allSockets.Remove(socket);
                };
                socket.OnMessage = message => {
                    Console.WriteLine(message);
                    allSockets.ToList().ForEach(s => s.Send("Echo: " + message));
                };
            });

        }
    }
}
