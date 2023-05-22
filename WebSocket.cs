using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using Fleck;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.IO;
using System.Diagnostics;

namespace WinEvents {
    internal class WebSocket {
        public delegate void Receive(string message);
        public event Receive on_receive;

        List<IWebSocketConnection> allSockets = new List<IWebSocketConnection>();
        Thread serverThread = null;
        public string status_info = "服务未开启";
        readonly Form1 form = null;
        WebSocketServer server = null;


        public WebSocket(Form1 _form = null) {
            form = _form;
        }

        private void refresh_ui() {
            if (form != null) {
                form.call_refresh();
            }
        }

        public void run(int port) {
            serverThread = new Thread(new ThreadStart(delegate{setup_server(port);}));
            serverThread.Start();
            serverThread.Priority = ThreadPriority.Highest;
        }

        public void stop() {
            status_info = "服务未开启";
            refresh_ui();
            if (server != null) {
                server.ListenerSocket.Close();
                server = null;
            }
            if (serverThread != null) {
                serverThread.Abort();
                serverThread = null;
            }
        }

        void setup_server(int port) {
            string address = "127.0.0.1";
            /*
            string name = Dns.GetHostName();
            IPAddress[] ipadrlist = Dns.GetHostAddresses(name);
            foreach (IPAddress ipadr in ipadrlist) {
                if (ipadr.AddressFamily.Equals(AddressFamily.InterNetwork) && !ipadr.ToString().StartsWith("127.0.0")) {
                    Console.WriteLine(ipadr.ToString());
                    address = ipadr.ToString();
                }
            }
            */

            FleckLog.Level = LogLevel.Error;

            server = new WebSocketServer("ws://" + address + ":"+port.ToString());
            status_info = "服务已启动，正在等待连接";
            refresh_ui();
            //Console.WriteLine(status_info + "ws://" + address + ":" + port.ToString());
            server.Start(socket => {
                socket.OnOpen = () => {
                    Console.WriteLine("Open!");
                    allSockets.Add(socket);
                    status_info = "新client已连接";
                    Trace.WriteLine("新client已连接");
                    refresh_ui();
                };
                socket.OnClose = () => {
                    Console.WriteLine("Close!");
                    allSockets.Remove(socket);
                    status_info = "对方连接已断开";
                    Trace.WriteLine("对方连接已断开");
                    refresh_ui();
                };
                socket.OnMessage = message => {
                    if (on_receive != null) {
                        on_receive(message);
                    } else {
                        receive(message);
                        allSockets.ToList().ForEach(s => s.Send("Echo: " + message));
                        Trace.WriteLine("send",message);
                    }
                };


                /// 接受文件
                socket.OnBinary = file => {
                    string path = ("./test.txt");
                    //创建一个文件流
                    FileStream fs = new FileStream(path, FileMode.Create);
                    //将byte数组写入文件中
                    fs.Write(file, 0, file.Length);
                    //所有流类型都要关闭流，否则会出现内存泄露问题
                    fs.Close();
                };
                socket.OnError = error => {
                    Console.WriteLine("Error!");
                    allSockets.Remove(socket);
                    status_info = "连接出错";
                    refresh_ui();
                };
            });

        }

        public void receive(string message) {
            Console.WriteLine(message);
            Trace.WriteLine("receive:"+message);
            allSockets.ToList().ForEach(s => s.Send("Echo: " + message));
        }
        public void send(string message) {
            Console.WriteLine("sending to " + allSockets.Count + " clients");
            allSockets.ToList().ForEach(s => {
                s.Send(message);
            });
        }


        void send_file(String file_path) {
            // send file name
            String[] file_paths = file_path.Split('/');
            String file_name = file_paths[file_paths.Count() - 1];
            String send_data = "filename:" + file_name;
            foreach (var socket in allSockets.ToList()) {
                socket.Send(send_data);
            }
            

            var input = File.Open(file_path, FileMode.Open);
            byte[] s = new byte[input.Length];
            input.Read(s, 0, s.Length);
            foreach (var socket in allSockets.ToList()) {
                socket.Send(s);
            }
            input.Close();
        }

        /*
        /// <summary>
        /// 大文件断点传送
        /// </summary>
        private void SendBigFile(IWebSocketConnection socket, String filePath) {
            try {
                //读取选择的文件
                using (FileStream fsRead = new FileStream(filePath, FileMode.OpenOrCreate, FileAccess.Read)) {
                    //1. 第一步：发送一个包，表示文件的长度，让客户端知道后续要接收几个包来重新组织成一个文件
                    long length = fsRead.Length;
                    byte[] byteLength = Encoding.UTF8.GetBytes(length.ToString());
                    //获得发送的信息时候，在数组前面加上一个字节 1
                    List<byte> list = new List<byte>();
                    list.Add(1);
                    list.AddRange(byteLength);
                    socket.Send(list.ToArray()); //
                                                     //2. 第二步：每次发送一个1MB的包，如果文件较大，则会拆分为多个包
                    byte[] buffer = new byte[1024 * 1024];
                    long send = 0; //发送的字节数                  
                    while (true)  //大文件断点多次传输
                    {
                        int r = fsRead.Read(buffer, 0, buffer.Length);
                        if (r == 0) {
                            break;
                        }
                        socket.Send(buffer, 0, r, SocketFlags.None);
                        send += r;
                        Console.WriteLine(string.Format("{0}: 已发送：{1}/{2}", socketSend.RemoteEndPoint, send, length));
                    }
                    Console.WriteLine("发送完成");
                }
            } catch {

            }
        }
        */
    }
}
