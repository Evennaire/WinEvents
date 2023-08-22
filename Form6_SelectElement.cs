using Newtonsoft.Json.Linq;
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
    public partial class Form6_SelectElement : Form {
        public string result = "None";
        public JObject event_object = null;
        public Form6_SelectElement() {
            InitializeComponent();

            this.ControlBox = false;
            this.FormBorderStyle = FormBorderStyle.None;
        }

        private void button_ok_Click(object sender, EventArgs e) {
            result = "OK";
            this.Hide();
            Console.WriteLine("semaphore released from form6 ok");
            Utils.semaphore.Release();
            Utils.waiting_cnt -= 1;
        }

        private void button_cancel_Click(object sender, EventArgs e) {
            result = "Cancel";
            this.Hide();
            Console.WriteLine("semaphore released from form6 cancel");
            Utils.semaphore.Release();
            Utils.waiting_cnt -= 1;
        }
    }
}
