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
    public partial class Form8_GlobalSettings : Form {

        public Form8_GlobalSettings() {
            InitializeComponent();
        }

        private void Form8_GlobalSettings_Load(object sender, EventArgs e) {
            textBox1.Text = Utils.Config.wait_seconds_between_iter.ToString();
        }

        private void textBox1_TextChanged(object sender, EventArgs e) {
            try {
                Utils.Config.wait_seconds_between_iter = int.Parse(textBox1.Text);
            } catch { }
        }

        private void button_ok_Click(object sender, EventArgs e) {
            DialogResult = DialogResult.OK;
        }
    }
}
