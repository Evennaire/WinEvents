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
        bool connected = false;
        Thread bluetoothServerThread;

        public void run() {
            bluetoothServerThread = new Thread(new ThreadStart(setup_server));
            bluetoothServerThread.Start();
        }

        public void stop() {
            bluetoothServerThread.Abort();
        }

        public void setup_server() {
            // PC as Server
            // set a specific uuid
            Guid mUUID = Guid.Parse("473f001b-7628-4910-80b4-11241be3cda0");
            bluetoothListener = new BluetoothListener(mUUID);
            bluetoothListener.Start();
            conn = bluetoothListener.AcceptBluetoothClient();
            if (conn.Connected) {
                connected = true;
                Console.WriteLine("Connected!");
            } else {
                Console.WriteLine("Connection failed!");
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
                    disconnectBluetooth();
                }
            }
        }

        private void on_receive(string receivedString) {
            Console.WriteLine("received: "+ receivedString);
            byte[] send = Encoding.ASCII.GetBytes("echo: " + receivedString);
            mStream.Write(send, 0, send.Length);
        }

        private void disconnectBluetooth() {
            connected = false;

            conn.Close();
            conn = null;

            bluetoothListener.Stop();
            bluetoothListener = null;

            //bluetoothServerThread.Abort();
            run();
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
