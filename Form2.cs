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
using Sunny.UI;

namespace WinEvents {
    public partial class Form2 : Form {

        LoopTask loopTask = null;
        Form1 mainForm = null;
        JsonSerializer _jsonSerializer = null;
        JsonSerializerSettings settings = null;

        List<UIBase> control_list = new List<UIBase>();
        int panel_index = -1;
        bool loop_ready = false;

        //TODO:添加图片，在looptask里面补上eventindex并和event list对应，补充图片处理类型并放入
        public Form2(Form1 _mainForm) {
            InitializeComponent();
            mainForm = _mainForm;
            settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All, MaxDepth = 128 };
            _jsonSerializer = JsonSerializer.Create(settings);

            this.Resize += new EventHandler(Form2_SizeChanged);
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
                uitree_from_file = (JArray)JsonConvert.DeserializeObject<JArray>(raw, settings).ToObject(typeof(object), _jsonSerializer); //JArray.Parse(raw);
            }


            loopTask = new LoopTask(op_list_from_file, uitree_from_file);

            bool res = loopTask.extract_loop();
            if (Global.single_mode == 1)
            {
                res = loopTask.extract_loop_single();
                if (res)
                {
                    loopTask.show_loop_single();
                    loop_ready = true;
                }
                else
                {
                    loop_ready = false;
                    Console.WriteLine("Loop failed!");
                    return;
                }
            }
            else
            {
                res = loopTask.extract_loop();
                if (res)
                {
                    loopTask.show_loop();
                    loop_ready = true;
                }
                else
                {
                    loop_ready = false;
                    Console.WriteLine("Loop failed!");
                    return;
                }
            }
            //TODO:封装form2里面代码
            //TODO:给未迭代出循环的操作也加上图片信息。
            //System.Diagnostics.Debug.WriteLine("looptask:");
            int iter_count = 0;
            string iter_param_type = "";
            for (int i = 0; i < loopTask.iter_params.Count; i++)
            {
                //item_params为null?
                //System.Diagnostics.Debug.WriteLine("item" + i.ToString() + loopTask.iter_params[i].ToString());
                //System.Diagnostics.Debug.WriteLine("item" + i.ToString() + loopTask.iter_params[i].Count);
                iter_count += loopTask.iter_params[i].Count;
                for (int j = 0; j < loopTask.iter_params[i].Count; j++)
                {
                    //System.Diagnostics.Debug.WriteLine("item" + i.ToString() + j.ToString() + loopTask.iter_params[i][j].ToString());
                    if(loopTask.iter_params[i][j]["element"] != null && loopTask.iter_params[i][j]["element"]["type"] != null)
                    {
                        iter_param_type = loopTask.iter_params[i][j]["element"]["type"].ToString();
                        break;
                    }

                }
            }
            List<bool> is_loop_used = new List<bool>();
            for(int i = 0; i < op_list_from_file.Count; i++)
            {
                is_loop_used.Add(true);
            }
            if (!res || iter_count > 0) // todo: iter_count是什么？好像不需要用到
            {
                if (iter_count > 0)
                {
                    if(iter_param_type == "uitree") // todo: iter_param的生成类型不一定所有操作都一样，有可能一个操作是uitree方法，另一个操作是图像方法，这个判断也要移到循环内部
                    {
                        //uitree生成
                        for (int i = 0; i < loopTask.iter_params.Count; i++)
                        {
                            //if (loopTask.iter_params[i].Count == 0) continue;
                            //int op_index = (int)loopTask.iter_params[i][0]["op_event_index1"];
                            int op_index = loopTask.all_pairs[i].Item1;
                            string type = op_list_from_file[op_index]["type"].ToString();
                            List<string> title = new List<string>();//Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MultiSelect, Drag, Move
                            List<List<string>> data = new List<List<string>>();
                            List<Image> img_list = new List<Image>();
                            List<string> loop = new List<string>();
                            List<string> autoid = new List<string>();
                            List<string> parent = new List<string>();
                            if (loopTask.iter_params[i].Count > 0) {
                                for (int j = 0; j < loopTask.iter_params[i].Count; j++) {
                                    loop.Add("第" + (j + 1).ToString() + "次循环");
                                    // todo: 根据param的类型分不同情况讨论（参考下面）
                                    autoid.Add(loopTask.iter_params[i][j]["element"]["autoids"][0]["name"].ToString());
                                    parent.Add(loopTask.iter_params[i][j]["element"]["parent"][0]["name"].ToString());

                                    // todo: 把提取img的代码写成函数，下面复用
                                    string uitree_index = loopTask.iter_params[i][j]["element"]["event_index"].ToString();
                                    string path = Global.log_dir + "cap_" + uitree_index + ".jpg"; ;
                                    Image t_img = Image.FromFile(path);
                                    int t_left = (int)loopTask.iter_params[i][j]["element"]["left"] > 5 ? (int)loopTask.iter_params[i][j]["element"]["left"] - 5 : 0;
                                    int t_top = (int)loopTask.iter_params[i][j]["element"]["top"] > 5 ? (int)loopTask.iter_params[i][j]["element"]["top"] - 5 : 0;
                                    Point t_point = new Point(t_left, t_top);
                                    int t_width = (int)loopTask.iter_params[i][j]["element"]["right"] - (int)loopTask.iter_params[i][j]["element"]["left"] + 10;
                                    int t_height = (int)loopTask.iter_params[i][j]["element"]["bottom"] - (int)loopTask.iter_params[i][j]["element"]["top"] + 10;
                                    img_list.Add(ImageRecognition.cutImage(t_img, t_point, t_width, t_height));
                                }

                                title.Add("循环");
                                title.Add("操作对象");
                                title.Add("父级元素");
                                data.Add(loop);
                                data.Add(autoid);
                                data.Add(parent);

                            } else {
                                loop.Add("固定");

                                // 提取参数
                                JObject op_param = loopTask.opdata_list[loopTask.all_pairs[i].Item1];
                                if (op_param.ContainsKey("element")) {
                                    autoid.Add(op_param["element"]["autoids"][0]["name"].ToString());
                                    parent.Add(op_param["element"]["parent"][0]["name"].ToString());
                                    // 提取img
                                    img_list.Add(new Bitmap(50,50));
                                } else if (op_param.ContainsKey("from_element")) {
                                    // todo: 如果参数是from_element 和to_element
                                }else if (op_param.ContainsKey("window")) {
                                    // todo: 如果参数是窗口
                                } else {
                                    autoid.Add("无");
                                    parent.Add("无");
                                }

                                title.Add("循环");
                                title.Add("操作对象");
                                title.Add("父级元素");
                                data.Add(loop);
                                data.Add(autoid);
                                data.Add(parent);
                            }


                            UIBase op_temp = new UIBase(type, 2 + data[0].Count, title.Count, title, data, 620, i, true, img_list);
                            //op_temp.Click += new System.EventHandler(this.panel_Click);
                            op_temp.control_up_btn.Click += new System.EventHandler(panel_up);
                            op_temp.control_down_btn.Click += new System.EventHandler(panel_down);
                            control_list.Add(op_temp);
                            uiFlowLayoutPanel1.Add(op_temp);
                        }
                    }
                    else
                    {
                        //image生成
                        for (int i = 0; i < loopTask.iter_params.Count; i++)
                        {
                            //int op_index = (int)loopTask.iter_params[i][0]["element"]["op_event_index1"];
                            int op_index = loopTask.all_pairs[i].Item1;
                            string type = op_list_from_file[op_index]["type"].ToString();
                            List<string> title = new List<string>();//Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MultiSelect, Drag, Move
                            List<List<string>> data = new List<List<string>>();
                            List<Image> img_list = new List<Image>();
                            title.Add("循环");
                            List<string> loop = new List<string>();
                            for (int j = 0; j < loopTask.iter_params[i].Count; j++)
                            {
                                loop.Add("第" + (j + 1).ToString() + "次循环");
                                string path = loopTask.iter_params[i][j]["element"]["image_path"].ToString();
                                Image t_img = Image.FromFile(path);
                                //TODO:图像向外扩大一圈 DONE
                                int t_left = (int)loopTask.iter_params[i][j]["element"]["left"] > 5 ? (int)loopTask.iter_params[i][j]["element"]["left"] - 5 : 0;
                                int t_top = (int)loopTask.iter_params[i][j]["element"]["top"] > 5 ? (int)loopTask.iter_params[i][j]["element"]["top"] - 5 : 0;
                                Point t_point = new Point(t_left, t_top);
                                int t_width = (int)loopTask.iter_params[i][j]["element"]["right"] - (int)loopTask.iter_params[i][j]["element"]["left"] + 10;
                                int t_height = (int)loopTask.iter_params[i][j]["element"]["bottom"] - (int)loopTask.iter_params[i][j]["element"]["top"] + 10;
                                img_list.Add(ImageRecognition.cutImage(t_img, t_point, t_width, t_height));
                            }
                            data.Add(loop);
                            UIBase op_temp = new UIBase(type, 2 + data[0].Count, title.Count, title, data, 620, i, true, img_list);
                            //op_temp.Click += new System.EventHandler(this.panel_Click);
                            op_temp.control_up_btn.Click += new System.EventHandler(panel_up);
                            op_temp.control_down_btn.Click += new System.EventHandler(panel_down);
                            control_list.Add(op_temp);
                            uiFlowLayoutPanel1.Add(op_temp);
                        }

                    }      
                }
                else
                {
                    //TODO:get_uitree找到未迭代出参数的操作的图片及left等属性
                    //初步对接数据
                    for (int i = 0; i < op_list_from_file.Count; i++)
                    {
                        string type = op_list_from_file[i]["type"].ToString();
                        List<string> title = new List<string>();//Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MultiSelect, Drag, Move
                        List<List<string>> data = new List<List<string>>();
                        switch (type)
                        {
                            case "Paste":
                                title.Add("To");
                                title.Add("Content");
                                List<string> to = new List<string>();
                                List<string> content = new List<string>();
                                to.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                                content.Add(op_list_from_file[i]["focused_element"]["text"].ToString());
                                data.Add(to);
                                data.Add(content);
                                break;
                            case "Copy":
                                title.Add("From");
                                title.Add("Content");
                                List<string> from = new List<string>();
                                List<string> content0 = new List<string>();
                                from.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                                content0.Add(op_list_from_file[i]["focused_element"]["text"].ToString());
                                data.Add(from);
                                data.Add(content0);
                                break;
                            case "WindowOpen":
                            case "WindowClose":
                            case "Click":
                            case "DoubleClick":
                            case "Save":
                                title.Add("AutoID");
                                List<string> autoid = new List<string>();
                                autoid.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                                data.Add(autoid);
                                break;
                            case "WindowFocusChange":
                                title.Add("TopWindow");
                                List<string> topwindow = new List<string>();
                                topwindow.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                                data.Add(topwindow);
                                break;
                            case "TextInput":
                                title.Add("AutoID");
                                title.Add("Text");
                                List<string> autoid1 = new List<string>();
                                List<string> text = new List<string>();
                                autoid1.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                                text.Add(op_list_from_file[i]["data"].ToString());
                                data.Add(autoid1);
                                data.Add(text);
                                break;
                            case "MultiSelect":
                            case "Drag":
                                title.Add("From");
                                title.Add("To");
                                List<string> from1 = new List<string>();
                                List<string> to1 = new List<string>();
                                from1.Add(op_list_from_file[i]["from_element"]["autoids"][0]["name"].ToString());
                                to1.Add(op_list_from_file[i]["to_element"]["autoids"][0]["name"].ToString());
                                data.Add(from1);
                                data.Add(to1);
                                break;
                        }
                        UIBase op_temp = new UIBase(type, 2 + data[0].Count, title.Count, title, data, uiFlowLayoutPanel1.Width - 10, i);
                        //op_temp.Click += new System.EventHandler(this.panel_Click);
                        op_temp.control_up_btn.Click += new System.EventHandler(panel_up);
                        op_temp.control_down_btn.Click += new System.EventHandler(panel_down);
                        //op_temp.resize(uiFlowLayoutPanel1.Width - 10);
                        control_list.Add(op_temp);
                        uiFlowLayoutPanel1.Add(op_temp);
                    }
                }
            }
            else
            {
                //获取的数据
                System.Diagnostics.Debug.WriteLine("Loop:");
                for (int i = 0; i < op_list_from_file.Count; i++)
                {
                    if (!is_loop_used[i])
                    {
                        System.Diagnostics.Debug.WriteLine("is loop used: " + i.ToString());
                        continue;
                    }
                    int pair_index = -1;
                    for (int j = 0; j < loopTask.all_pairs.Count; j++)
                    {
                        if((int)loopTask.all_pairs[j].Item1 == i)
                        {
                            pair_index = (int)loopTask.all_pairs[j].Item2;
                            is_loop_used[pair_index] = false;
                            break;
                        }
                    }
                    string type = op_list_from_file[i]["type"].ToString();
                    List<string> title = new List<string>();//Event, Copy, Paste, Save, WindowFocusChange, WindowOpen, WindowClose, Rename, Click, RightClick, DoubleClick, MiddleClick, TextInput, Enter, FunctionKey, MultiSelect, Drag, Move
                    List<List<string>> data = new List<List<string>>();
                    switch (type)
                    {
                        case "Paste":
                            title.Add("To");
                            title.Add("Content");
                            List<string> to = new List<string>();
                            List<string> content = new List<string>();
                            to.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                            content.Add(op_list_from_file[i]["focused_element"]["text"].ToString());
                            if(pair_index != -1)
                            {
                                to.Add(op_list_from_file[pair_index]["top_window"]["autoids"][0]["name"].ToString());
                                content.Add(op_list_from_file[pair_index]["focused_element"]["text"].ToString());
                            }
                            data.Add(to);
                            data.Add(content);
                            break;
                        case "Copy":
                            title.Add("From");
                            title.Add("Content");
                            List<string> from = new List<string>();
                            List<string> content0 = new List<string>();
                            from.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                            content0.Add(op_list_from_file[i]["focused_element"]["text"].ToString());
                            if (pair_index != -1)
                            {
                                from.Add(op_list_from_file[pair_index]["top_window"]["autoids"][0]["name"].ToString());
                                content0.Add(op_list_from_file[pair_index]["focused_element"]["text"].ToString());
                            }
                            data.Add(from);
                            data.Add(content0);
                            break;
                        case "WindowOpen":
                        case "WindowClose":
                        case "Click":
                        case "DoubleClick":
                        case "Save":
                            title.Add("AutoID");
                            List<string> autoid = new List<string>();
                            autoid.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                            if (pair_index != -1)
                            {
                                autoid.Add(op_list_from_file[pair_index]["top_window"]["autoids"][0]["name"].ToString());
                            }
                            data.Add(autoid);
                            break;
                        case "WindowFocusChange":
                            title.Add("TopWindow");
                            List<string> topwindow = new List<string>();
                            topwindow.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                            if (pair_index != -1)
                            {
                                topwindow.Add(op_list_from_file[pair_index]["top_window"]["autoids"][0]["name"].ToString());
                            }
                            data.Add(topwindow);
                            break;
                        case "TextInput":
                            title.Add("AutoID");
                            title.Add("Text");
                            List<string> autoid1 = new List<string>();
                            List<string> text = new List<string>();
                            autoid1.Add(op_list_from_file[i]["top_window"]["autoids"][0]["name"].ToString());
                            text.Add(op_list_from_file[i]["data"].ToString());
                            if (pair_index != -1)
                            {
                                autoid1.Add(op_list_from_file[pair_index]["top_window"]["autoids"][0]["name"].ToString());
                                text.Add(op_list_from_file[pair_index]["focused_element"]["text"].ToString());
                            }
                            data.Add(autoid1);
                            data.Add(text);
                            break;
                        case "MultiSelect":
                        case "Drag":
                            title.Add("From");
                            title.Add("To");
                            List<string> from1 = new List<string>();
                            List<string> to1 = new List<string>();
                            from1.Add(op_list_from_file[i]["from_element"]["autoids"][0]["name"].ToString());
                            to1.Add(op_list_from_file[i]["to_element"]["autoids"][0]["name"].ToString());
                            if (pair_index != -1)
                            {
                                from1.Add(op_list_from_file[pair_index]["top_window"]["autoids"][0]["name"].ToString());
                                to1.Add(op_list_from_file[pair_index]["focused_element"]["text"].ToString());
                            }
                            data.Add(from1);
                            data.Add(to1);
                            break;
                    }
                    UIBase op_temp = new UIBase(type, 2 + data[0].Count, title.Count, title, data, 620, i);
                    //op_temp.Click += new System.EventHandler(this.panel_Click);
                    op_temp.control_up_btn.Click += new System.EventHandler(panel_up);
                    op_temp.control_down_btn.Click += new System.EventHandler(panel_down);

                    control_list.Add(op_temp);
                    uiFlowLayoutPanel1.Add(op_temp);
                }
                for (int j = 0; j < loopTask.all_pairs.Count; j++)
                {
                    System.Diagnostics.Debug.WriteLine(loopTask.all_pairs[j].ToString()); 
                }
                System.Diagnostics.Debug.WriteLine("End Loop");
            }
            //System.Diagnostics.Debug.WriteLine();

            for (int i = 0; i < control_list.Count; i++)
            {
                if (control_list[i].click_index != -1)
                {
                    //System.Diagnostics.Debug.WriteLine("click_index" + i.ToString());
                    control_list[i].change_panel_color(control_list[i].click_index);
                    control_list[i].click_index = -1;
                }
            }
            //System.Diagnostics.Debug.WriteLine("size change");
            for (int i = 0; i < control_list.Count; i++)
            {
                uiFlowLayoutPanel1.RemoveControl(control_list[i]);
            }
            for (int i = 0; i < control_list.Count; i++)
            {
                control_list[i].resize(uiFlowLayoutPanel1.Width - 10);
                uiFlowLayoutPanel1.AddControl(control_list[i]);
            }
            this.ShowDialog();
        }

        public void panel_up(object sender, System.EventArgs e)
        {
            for (int i = 0; i < control_list.Count; i++)
            {
                if (control_list[i].click_index != -1)
                {
                    //System.Diagnostics.Debug.WriteLine("click_index" + i.ToString());
                    control_list[i].change_panel_color(control_list[i].click_index);
                    control_list[i].click_index = -1;
                }
                if (sender.Equals(control_list[i].control_up_btn) || sender.Equals(control_list[i].control_down_btn))
                {
                    panel_index = i;
                }
            }
            if (panel_index > 0)
            {
                //control_list[panel_index].Top = control_list[panel_index - 1].Top;
                //control_list[panel_index - 1].Top = control_list[panel_index].Bottom + 10;
                UIBase t = control_list[panel_index];
                control_list.RemoveAt(panel_index);
                control_list.Insert(panel_index - 1, t);
                panel_index -= 1;

                for(int j = 0; j < control_list.Count; j++)
                {
                    uiFlowLayoutPanel1.RemoveControl(control_list[j]);
                }
                for(int j = 0; j < control_list.Count; j++)
                {
                    //System.Diagnostics.Debug.WriteLine(control_list[j].title_text[0]);
                    uiFlowLayoutPanel1.AddControl(control_list[j]);
                }
            }
        }

        public void panel_down(object sender, System.EventArgs e)
        {
            //移动前去除被点击状态
            for (int i = 0; i < control_list.Count; i++)
            {
                if(control_list[i].click_index != -1)
                {
                    //System.Diagnostics.Debug.WriteLine("click_index" + i.ToString());
                    control_list[i].change_panel_color(control_list[i].click_index);
                    control_list[i].click_index = -1;
                }
                if (sender.Equals(control_list[i].control_up_btn) || sender.Equals(control_list[i].control_down_btn))
                {
                    panel_index = i;
                }
            }
            panel_index += 1;
            if(panel_index < control_list.Count)
            {
                UIBase t = control_list[panel_index];
                control_list.RemoveAt(panel_index);
                control_list.Insert(panel_index - 1, t);
                panel_index -= 1;

                for (int j = 0; j < control_list.Count; j++)
                {
                    uiFlowLayoutPanel1.RemoveControl(control_list[j]);
                }
                for (int j = 0; j < control_list.Count; j++)
                {
                    //System.Diagnostics.Debug.WriteLine(control_list[j].title_text[0]);
                    uiFlowLayoutPanel1.AddControl(control_list[j]);
                }
            }
        }

        private void Form2_SizeChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < control_list.Count; i++)
            {
                if (control_list[i].click_index != -1)
                {
                    //System.Diagnostics.Debug.WriteLine("click_index" + i.ToString());
                    control_list[i].change_panel_color(control_list[i].click_index);
                    control_list[i].click_index = -1;
                }
            }
            //System.Diagnostics.Debug.WriteLine("size change");
            for (int i = 0; i < control_list.Count; i++)
            {
                uiFlowLayoutPanel1.RemoveControl(control_list[i]);
            }
            for (int i = 0; i < control_list.Count; i++)
            {
                control_list[i].resize(uiFlowLayoutPanel1.Width - 10);
                uiFlowLayoutPanel1.AddControl(control_list[i]);
            }
        }

        public void button_yes_Click(object sender, EventArgs e) {
            //TODO：抽取循环确定执行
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
            //picturebox_canvas.Invalidate();
        }
    }
}
