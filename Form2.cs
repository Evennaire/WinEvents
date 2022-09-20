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
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;

namespace WinEvents {
    public partial class Form2 : Form {

        LoopTask loopTask = null;
        Form1 mainForm = null;
        bool loop_ready = false;

        public Form2(Form1 _mainForm) {
            InitializeComponent();
            mainForm = _mainForm;
        }

        public void run(String jsonfile, String uitreefile) {
            JArray op_list_from_file = null;
            using (StreamReader file = File.OpenText(jsonfile)) {
                string raw = file.ReadToEnd();
                //raw = Regex.Replace(raw, @"[\u202A-\u202C]+", string.Empty);
                op_list_from_file = JArray.Parse(raw);
            }
            JArray uitree_from_file = null;
            using (StreamReader file = File.OpenText(uitreefile)) {
                string raw = file.ReadToEnd();
                //raw = Regex.Replace(raw, @"[\u202A-\u202C]+", string.Empty);
                uitree_from_file = JArray.Parse(raw);
            }


            loopTask = new LoopTask(op_list_from_file, uitree_from_file);

            if (Global.single_mode == 1) {
                bool res = loopTask.extract_loop_single();
                if (res) {
                    loopTask.show_loop_single();
                    loop_ready = true;
                } else {
                    loop_ready = false;
                    textbox_task.AppendText("Loop failed!");
                }
            } else {
                bool res = loopTask.extract_loop();
                if (res) {
                    loopTask.show_loop(textbox_task);
                    loop_ready = true;
                } else {
                    loop_ready = false;
                    textbox_task.AppendText("Loop failed!");
                }
            }

            
            this.ShowDialog();
        }

        public void button_yes_Click(object sender, EventArgs e) {
            if (!loop_ready) {
                MessageBox.Show("未找到循环，无法执行");
                this.Close();
                return;
            }
            Console.WriteLine("execute!");
            this.Close();
            if (Global.single_mode == 1) {
                loopTask.build_executable_json_single();
            } else {
                loopTask.build_executable_json();
            }
            mainForm.execute_script();
        }

        public void button_no_Click(object sender, EventArgs e) {
            this.Close();
        }

        private void picturebox_canvas_Paint(object sender, PaintEventArgs e) {

            Graphics g = e.Graphics;
            g.Clear(Color.Wheat);
            Pen redPen = new Pen(Color.Red, 3);
            int x = ((PictureBox)sender).Width / 2;
            int y = 20;

            if (Global.single_mode == 1) {

                for (int i = 0; i < loopTask.ops_single.Count; i++) {
                    int loop1 = loopTask.ops_single[i];
                    string loop1_type = loopTask.optype_list[loop1];
                    JObject loop1_data = loopTask.opdata_list[loop1];

                    g.DrawEllipse(redPen, new Rectangle(new Point(x, y), new Size(10, 10)));
                    Font drawFont = new Font("Microsoft YaHei", 10);
                    SolidBrush drawBrush = new SolidBrush(Color.Black);
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.DirectionRightToLeft;
                    e.Graphics.DrawString(loop1_type, drawFont, drawBrush, x, y, drawFormat);


                    StringFormat paramFormat = new StringFormat();
                    paramFormat.FormatFlags = StringFormatFlags.DisplayFormatControl;
                    if (loopTask.iter_params[i] != null && loopTask.iter_params[i].Count > 0) {
                        e.Graphics.DrawString("found param: " + loopTask.iter_params[i].Count, drawFont, drawBrush, x + 25, y, paramFormat);
                    }
                    y += 40;
                }


            } else 
            {
                if (loopTask.all_pairs == null) return;

                for (int i = 0; i < loopTask.all_pairs.Count; i++) {
                    int loop1 = loopTask.all_pairs[i].Item1;
                    int loop2 = loopTask.all_pairs[i].Item2;
                    string loop1_type = loopTask.optype_list[loop1];
                    JObject loop1_data = loopTask.opdata_list[loop1];
                    string loop2_type = loopTask.optype_list[loop2];
                    JObject loop2_data = loopTask.opdata_list[loop2];


                    g.DrawEllipse(redPen, new Rectangle(new Point(x, y), new Size(10, 10)));
                    Font drawFont = new Font("Microsoft YaHei", 10);
                    SolidBrush drawBrush = new SolidBrush(Color.Black);
                    StringFormat drawFormat = new StringFormat();
                    drawFormat.FormatFlags = StringFormatFlags.DirectionRightToLeft;
                    e.Graphics.DrawString(loop1_type, drawFont, drawBrush, x, y, drawFormat);

                    //ListBox listBox = new ListBox();
                    //listBox.Parent = (PictureBox)sender;
                    //listBox.Location = new System.Drawing.Point(x + 50, y);



                    if (!loopTask.data_compare(loop1_data, loop2_data)) {

                    } else {

                    }


                    StringFormat paramFormat = new StringFormat();
                    paramFormat.FormatFlags = StringFormatFlags.DisplayFormatControl;
                    if (loopTask.iter_params[i] != null && loopTask.iter_params[i].Count > 0) {
                        e.Graphics.DrawString("found param: " + loopTask.iter_params[i].Count, drawFont, drawBrush, x + 25, y, paramFormat);
                    }


                    y += 40;
                }
            }
            

        }

        private void on_resize(object sender, EventArgs e) {
            picturebox_canvas.Invalidate();
        }
    }
}
