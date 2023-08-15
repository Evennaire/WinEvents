using CefSharp;
using CefSharp.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinEvents {
    public partial class Form5_EditIter : Form {

        ChromiumWebBrowser chromiumWebBrowser1 = null;
        public JArray elements_data = null;
        public Form5_EditIter() {
            InitializeComponent();
            //CefSharpSettings.
            //CefSharpSettings.WcfEnabled = true;
            chromiumWebBrowser1 = new ChromiumWebBrowser();
            //chromiumWebBrowser1.JavascriptObjectRepository.Register("jsEvent", new JsEvent(), isAsync: false, options: BindingOptions.DefaultBinder);
            
            this.Controls.Add(chromiumWebBrowser1);
            chromiumWebBrowser1.Dock = DockStyle.Fill;

            
            chromiumWebBrowser1.JavascriptMessageReceived += OnBrowserJavascriptMessageReceived;
        }


        private void OnBrowserJavascriptMessageReceived(object sender, JavascriptMessageReceivedEventArgs e) {
            var res_json = (string)e.Message;
            JObject res = JObject.Parse(res_json);
            string cmd = res["cmd"].ToString();
            if (cmd == "OK") {
                string data = res["data"].ToString();
                JArray elements_modified = JArray.Parse(data);
                elements_data = elements_modified;

                Close_Form5_EditIter();
            }
        }

        private void Close_Form5_EditIter() {
            if (this.InvokeRequired) {
                this.Invoke(new Action(Close_Form5_EditIter));
            } else {
                this.DialogResult = DialogResult.OK;
            }
        }

        /*
        private void OnBrowserJavascriptMessageReceived(object sender, JavascriptMessageReceivedEventArgs e) {
            var res_json = (string)e.Message;
            JObject res = JObject.Parse(res_json);
            string cmd = res["cmd"].ToString();
            if (cmd == "OK") {
                string data = res["data"].ToString();
                JArray elements_modified = JArray.Parse(data);
                Console.WriteLine("OK");
                elements_data = elements_modified;
                DialogResult = DialogResult.OK;
            }
        }
        */

        public void init(JArray data) {
            elements_data = data;
            List<Dictionary<string, object>> elements = data.ToObject<List<Dictionary<string, object>>>();

            string elementsJson = JsonConvert.SerializeObject(elements);
            byte[] elementsJsonBytes = Encoding.UTF8.GetBytes(elementsJson);
            string base64ElementsJson = Convert.ToBase64String(elementsJsonBytes);

            string htmlFilePath = "WinEvents.Form5_EditIter.htm";//Path.Combine(Utils.res_dir, "Form_EditIter.htm");
            //string htmlFileUrl = new Uri(htmlFilePath).AbsoluteUri;

            string html = Utils.GetEmbeddedResource(htmlFilePath);//File.ReadAllText(htmlFilePath);
            html = html.Replace("/*ELEMENTS*/", base64ElementsJson);

            BrowserSettings settings = new BrowserSettings {
                DefaultEncoding = "utf-8"
            };
            chromiumWebBrowser1.BrowserSettings = settings;
            chromiumWebBrowser1.LoadHtml(html, base64Encode: true);
            //chromiumWebBrowser1.Load(htmlFileUrl);

        }
    }
}
