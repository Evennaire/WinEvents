using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinEvents {
    public partial class Form_Blocky : Form {
        public Form_Blocky() {
            InitializeComponent();
            ShowCodeButton.Enabled = false;
            RunCodeButton.Enabled = false;
            webBrowser_main.DocumentText = System.IO.File.ReadAllText(GetFilePath("blockyHTML.html"));
            //Browser.NavigateToString(System.IO.File.ReadAllText(GetFilePath("blockyHTML.html")));
        }

        private void RunCodeButton_Click(object sender, EventArgs e) {
            webBrowser_main.Document.InvokeScript("runCode", new object[] { });
        }

        private void ShowCodeButton_Click(object sender, EventArgs e) {
            var result = webBrowser_main.Document.InvokeScript("showCode", new object[] { });
            MessageBox.Show(result.ToString());
        }

        private void WebBrowser_LoadCompleted(object sender, EventArgs e) {
            ShowCodeButton.Enabled = true;
            RunCodeButton.Enabled = true;
            var toolboxXML = System.IO.File.ReadAllText(GetFilePath("blockyToolbox.xml"));
            var workspaceXML = System.IO.File.ReadAllText(GetFilePath("blockyWorkspace.xml"));
            //Initialize blocky using toolbox and workspace
            webBrowser_main.Document.InvokeScript("init", new object[] { toolboxXML, workspaceXML });
        }

        private string GetFilePath(string file) {
            var directory = System.AppDomain.CurrentDomain.BaseDirectory;
            return System.IO.Path.Combine(directory, file);
        }

    }
}
