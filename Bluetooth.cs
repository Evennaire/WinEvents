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
using System.Windows.Forms;

namespace WinEvents {
    internal class Bluetooth {
        BluetoothClient conn = null;
        Stream mStream = null;
        BluetoothDeviceInfo target_device = null;
        BluetoothListener bluetoothListener = null;
        public bool connected = false;
        Thread bluetoothServerThread;
        public string status_info = "蓝牙未开启";
        readonly Form1 form = null;

        public Bluetooth(Form1 _form) {
            form = _form;
        }

        public void run() {
            bluetoothServerThread = new Thread(new ThreadStart(setup_server));
            bluetoothServerThread.Start();
        }

        public void stop() {
            status_info = "蓝牙未开启";
            form.call_refresh();
            disconnectBluetooth();
            if (bluetoothServerThread != null) {
                bluetoothServerThread.Abort();
                bluetoothServerThread = null;
            }
        }

        public void setup_server() {
            // PC as Server
            // set a specific uuid
            status_info = "蓝牙已开启，等待连接";
            form.call_refresh();
            Guid mUUID = Guid.Parse("473f001b-7628-4910-80b4-11241be3cda0");
            bluetoothListener = new BluetoothListener(mUUID);
            bluetoothListener.Start();
            try {
                conn = bluetoothListener.AcceptBluetoothClient();
            } catch (System.Net.Sockets.SocketException e) {
                return;
            }
            
            if (conn.Connected) {
                connected = true;
                status_info = "蓝牙已连接";
                form.call_refresh();
                Console.WriteLine("Connected!");
            } else {
                connected = false;
                status_info = "蓝牙连接失败";
                form.call_refresh();
                Console.WriteLine("Connection failed!");
                disconnectBluetooth();
                setup_server();
            }
            var endpoint = conn.RemoteEndPoint;
            var addr = endpoint.Address;
            string name = conn.GetRemoteMachineName(addr);
            Console.WriteLine(name);
            

            mStream = conn.GetStream();

            while (connected) {
                try {
                    byte[] received = new byte[1024];
                    int len = mStream.Read(received, 0, received.Length);
                    string receivedString = Encoding.ASCII.GetString(received, 0, len);
                    on_receive(receivedString);
                } catch (IOException e) {
                    connected = false;
                    status_info = "蓝牙连接中断，请重启";
                    form.call_refresh();
                    disconnectBluetooth();
                }
            }
        }

        /// <summary>
        /// 接收消息
        /// </summary>
        /// <param name="receivedString"></param>
        private void on_receive(string receivedString) {
            Console.WriteLine("received: "+ receivedString);
            on_send("echo: " + receivedString);
        }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="msg"></param>
        public void on_send(string msg) {
            byte[] send = Encoding.ASCII.GetBytes(msg);
            mStream.Write(send, 0, send.Length);
        }


        private void disconnectBluetooth() {
            connected = false;
            if (conn != null) {
                conn.Close();
                conn = null;
            }
            if (bluetoothListener != null) {
                bluetoothListener.Stop();
                bluetoothListener = null;
            }
        }










        /// <summary>
        /// send file (without socket connection)
        /// </summary>
        /// <param name="device"></param>
        /// <param name="fileToSend"></param>
        /// <param name="destinationPath"></param>
        public void SendFile(BluetoothDeviceInfo device, string fileToSend, string destinationPath) {
            Cursor.Current = Cursors.WaitCursor;
            // Build te OBEX uri and create an OBEX web request
            var obexUri = new Uri("obex://" + device.DeviceAddress + "/" + destinationPath);
            var request = new ObexWebRequest(obexUri);

            // Fill the request with the file data
            request.ReadFile(fileToSend);

            // Send the request to the targeted bluetooth device
            var response = request.GetResponse() as ObexWebResponse;
            response.Close();
            Console.WriteLine("sent");
            Cursor.Current = Cursors.Default;
        }

    }
}
