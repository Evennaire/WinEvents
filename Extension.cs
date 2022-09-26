using System;
using System.Net;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace WinEvents {
    internal class Extension {
        private static HttpListener _listener;

        public void start() {
            _listener = new HttpListener();
            _listener.Prefixes.Add("http://localhost:60024/");
            _listener.Start();
            _listener.BeginGetContext(new AsyncCallback(ProcessRequest), null);

            Console.ReadLine();
        }

        static void ProcessRequest(IAsyncResult result) {
            HttpListenerContext context = _listener.EndGetContext(result);
            HttpListenerRequest request = context.Request;

            // receive
            string postData;
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding)) {
                postData = reader.ReadToEnd();
                //use your favourite json parser here
                Console.WriteLine(postData);
            }

            // send
            string responseString = "This could be json to be parsed by the extension";

            HttpListenerResponse response = context.Response;
            response.ContentType = "text/html";

            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseString);
            response.ContentLength64 = buffer.Length;
            Stream output = response.OutputStream;

            output.Write(buffer, 0, buffer.Length);
            output.Close();


            _listener.BeginGetContext(new AsyncCallback(ProcessRequest), null);
        }

        public void stop() {
            _listener.Stop();
        }



    }
}

