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
    public partial class Form7_FeedBack : Form {

        public string res = "";
        public string success = "";
        public string feedback = "未填写意见";
        public Form7_FeedBack(string _res) {
            InitializeComponent();
            this.TopMost = true;
            this.label_res.Text = _res;
            res = _res;

            int x = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Size.Width - this.Width;
            int y = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Size.Height - this.Height;
            Point p = new Point(x/2, y/2);
            this.PointToScreen(p);
            this.Location = p;

        }

        private void button_ok_Click(object sender, EventArgs e) {
            DialogResult = DialogResult.OK;
        }

        private void textBox_feedback_TextChanged(object sender, EventArgs e) {
            feedback = textBox_feedback.Text;
        }
        private void radioButton_success_CheckedChanged(object sender, EventArgs e) {
            success = "success";
        }

        private void radioButton_fail_CheckedChanged(object sender, EventArgs e) {
            success = "fail";
        }

        private void radioButton_cancel_CheckedChanged(object sender, EventArgs e) {
            success = "none";
        }

    }
}
