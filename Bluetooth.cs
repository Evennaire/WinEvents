using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using InTheHand.Net;
using InTheHand.Net.Bluetooth;
using InTheHand.Net.Sockets;
using Fleck;
using System.Net;
using System.Net.Sockets;

namespace WinEvents {
    internal class Bluetooth {
        BluetoothClient client = null;
        BluetoothDeviceInfo target_device = null;
        List<IWebSocketConnection> allSockets = new List<IWebSocketConnection>();
        public void get_devices() {
            string address = "localhost";
            string name = Dns.GetHostName();
            IPAddress[] ipadrlist = Dns.GetHostAddresses(name);
            foreach (IPAddress ipadr in ipadrlist) {
                if (ipadr.AddressFamily.Equals(AddressFamily.InterNetwork) && !ipadr.ToString().StartsWith("192.168")) {
                    Console.WriteLine(ipadr.ToString());
                    address = ipadr.ToString();
                }
                //if address.protocol() == QtNetwork.QAbstractSocket.IPv4Protocol and address.toString() != "127.0.0.1":
                //    print(address.toString())
                ////    self.ui.label_ipaddr.setText(f"{address.toString()}:{self.port}")

            }


            FleckLog.Level = LogLevel.Debug;
            
            var server = new WebSocketServer("ws://"+address+":50000");
            server.Start(socket =>
            {
                socket.OnOpen = () =>
                {
                    Console.WriteLine("Open!");
                    allSockets.Add(socket);
                };
                socket.OnClose = () =>
                {
                    Console.WriteLine("Close!");
                    allSockets.Remove(socket);
                };
                socket.OnMessage = message =>
                {
                    Console.WriteLine(message);
                    allSockets.ToList().ForEach(s => s.Send("Echo: " + message));
                };
            });

            /*
            client = new BluetoothClient();     //处理蓝牙的对象
            BluetoothRadio radio = BluetoothRadio.PrimaryRadio;  //获取电脑蓝牙
            radio.Mode = RadioMode.Connectable;     //设置电脑蓝牙可被搜索到
            BluetoothAddress blueAddress = null;  		//需要连接的蓝牙模块的唯一标识符
            List<BluetoothDeviceInfo> devices = client.DiscoverDevices().ToList<BluetoothDeviceInfo>();   //搜索蓝牙设备，10秒
                                                                        //从搜索到的所有蓝牙设备中选择需要的那个
            foreach (var item in devices) {
                if (item.DeviceName.Equals("HTC_D825u"))  //根据蓝牙名字找
                {
                    target_device = item;
                    Console.WriteLine(item.DeviceAddress);
                    Console.WriteLine(item.DeviceName);
                    blueAddress = item.DeviceAddress;           //获得蓝牙模块的唯一标识符

                    break;
                }
                Console.WriteLine(item.DeviceAddress);
                Console.WriteLine(item.DeviceName);
            }

            //target_device.ShowDialog();

            bool isPaired = BluetoothSecurity.PairRequest(blueAddress, "123456");
            if (isPaired) {
                // now it is paired
                Console.WriteLine("paired");
            } else {
                // pairing failed
                Console.WriteLine("failed");
            }

            // check if device is paired
            if (target_device.Authenticated) {
                SendFile(target_device, "D:/download/file.csv", "D:/download/file.csv");
                // set pin of device to connect with
                client.SetPin("123456");
                // async connection method
                //client.BeginConnect(item.DeviceAddress, BluetoothService.SerialPort, new AsyncCallback(Connect), item);
                //client.Connect(blueAddress, BluetoothService.SerialPort);

                if (client.Connected) {
                    Console.WriteLine("连接成功！");
                    //Stream peerStream = client.GetStream();		//创建IO流对象
                    //byte[] str = "\";
                    //peerStream.Write(str, 0, str.Length); // 发送开门指令
                    //Console.WriteLine("发送成功！");
                }
            }


            BluetoothEndPoint ep = new BluetoothEndPoint(blueAddress, BluetoothService.SerialPort);
            //Console.WriteLine(blueAddress + "正在连接！");
            //Console.WriteLine(ep.Port + " " + ep.Address);
            //client.SetPin("1234");
            //client.Connect(ep);   //开始配对 蓝牙4.0不需要setpin
            if (client.Connected) {
                //Console.WriteLine("连接成功！");
                //Stream peerStream = client.GetStream();		//创建IO流对象
                //byte[] str = "\";
                //peerStream.Write(str, 0, str.Length); // 发送开门指令
                //Console.WriteLine("发送成功！");
            }
            */


        }

        // callback
        private void Connect(IAsyncResult result) {
            if (result.IsCompleted) {
                // client is connected now :)
                Console.WriteLine("completed");
                Console.WriteLine(client.Connected);
                Console.WriteLine(target_device.Connected);
            }
        }

        public void SendFile(BluetoothDeviceInfo device, string fileToSend, string destinationPath) {
            // Build te OBEX uri and create an OBEX web request
            var obexUri = new Uri("obex://" + device.DeviceAddress + "/" + destinationPath);
            var request = new ObexWebRequest(obexUri);

            // Fill the request with the file data
            request.ReadFile(fileToSend);

            // Send the request to the targeted bluetooth device
            var response = request.GetResponse() as ObexWebResponse;
            response.Close();
        }

        public void send_file(string file_path) {
            //string ss = Console.ReadLine();
            var input = File.Open(file_path, FileMode.Open);
            while (true) {
                Thread.Sleep(2000);
                byte[] s = new byte[input.Length];
                input.Read(s, 0, s.Length);
                foreach (var socket in allSockets.ToList()) {
                    socket.Send(s);
                }
                input.Close();
                input = File.Open(file_path, FileMode.Open);
            }
        }
    }
}
