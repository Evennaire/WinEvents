using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CefSharp;
using CefSharp.WinForms;
using Newtonsoft.Json.Linq;

namespace WinEvents {


    [System.Security.Permissions.PermissionSet(System.Security.Permissions.SecurityAction.Demand, Name = "FullTrust")]
    [System.Runtime.InteropServices.ComVisibleAttribute(true)]

    public partial class Graph : Form {

        private ChromiumWebBrowser browser;
        public Graph() {
            InitializeComponent();
        }

        
        public void init(string data_filename) {
            var settings = new CefSettings();

            // 设置CefSettings以允许访问网络资源
            settings.CefCommandLineArgs.Add("disable-web-security", "1");

            // 使用CefSettings初始化CefSharp
            Cef.Initialize(settings);

            chromiumWebBrowser1.Dock = DockStyle.Fill;
            

  

            // 初始化原始节点
            JArray op_array = Global.read_json(data_filename) as JArray;

            List<Dictionary<string, string>> nodes = new List<Dictionary<string, string>>();
            List<Dictionary<string, string>> links = new List<Dictionary<string, string>>();
            for (int i = 0; i < op_array.Count; i++) {
                var op = op_array[i];

                var node = new Dictionary<string, string>() {
                    { "key", (i+1).ToString() },
                    { "type", op["type"].ToString() },
                    { "element", "element1" },
                    { "text", "text1" },
                    { "window", "window1" },
                };
                nodes.Add(node);

            }
            for (int i = 1; i < nodes.Count; i++) {
                var link = new Dictionary<string, string> { 
                    { "from", (i).ToString() }, 
                    { "to", (i+1).ToString() }, 
                    { "info", "" } 
                };
                links.Add(link);
            }

            // todo: 初始化依赖边

            string nodesJson = Newtonsoft.Json.JsonConvert.SerializeObject(nodes);
            string linksJson = Newtonsoft.Json.JsonConvert.SerializeObject(links);

            string htmlFilePath = Application.StartupPath + @"\test.htm";
            string htmlFileUrl = new Uri(htmlFilePath).AbsoluteUri;

            string html = File.ReadAllText(htmlFilePath);
            html = html.Replace("/*NODES*/", nodesJson);
            html = html.Replace("/*LINKS*/", linksJson);



            chromiumWebBrowser1.LoadHtml(html);
            //chromiumWebBrowser1.Load(htmlFileUrl);



        }

        /*
        public void Hello() {
            MessageBox.Show("OK,html在调用wf中的函数");
        }

        public void ReceiveDiagramData(string data) {
            // Handle the data here
            Console.WriteLine(data);
        }

        private void btnConfirm_Click(object sender, EventArgs e) {
            webBrowser1.Document.InvokeScript("getDiagramData");
        }*/

    }
}
