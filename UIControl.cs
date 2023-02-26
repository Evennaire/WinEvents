using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using Sunny.UI;
using System.Windows.Forms;
using System.IO;

namespace WinEvents
{

    class UIBase: UIPanel
    {
        public int h, w, num, count = 0, list_num;
        public List<UILabel> autoid = new List<UILabel>();
        public List<List<UILabel>> panels = new List<List<UILabel>>();
        public List<UILabel> title = new List<UILabel>();
        public List<string> title_text = new List<string>();
        public int click_index;

        UIButton add_btn, del_btn, up_btn, down_btn;
        UILabel name1, name2;
        UILabel img_label;

        public UIButton control_up_btn, control_down_btn;

        public List<UIButton> del_btn_list = new List<UIButton>();
        public List<UIButton> up_btn_list = new List<UIButton>();
        public List<UIButton> down_btn_list = new List<UIButton>();
        public List<Image> img_list = new List<Image>();
        public List<List<string>> data = null;
        public List<int> op_index = new List<int>();

        public int loop_index = -1;
        private int panel_height = 45;

        public UIBase(string operation, int _num, int list_num = 1, List<string> _title_text = null, List<List<string>> info = null, int _w = 420, int ui_index = -1, bool use_photo = false, List<Image> _img_list = null)
        {
            data = info;
            loop_index = ui_index;
            //this.ShowText = false;
            //this.Text = ui_index.ToString();
            click_index = -1;
            num = _num > 2 ? _num : 2;
            h = 5 + panel_height * num;
            //基础宽度200*3，20为留的间隙
            w = _w;
            this.Width = _w + 50;
            this.Height = h;
            this.list_num = list_num;

            /*
            Console.WriteLine("need text: ");

            for(int i = 0; i < _title_text.Count; i++)
            {
                Console.WriteLine(_title_text[i].ToString());
            }
            for (int i = 0; i < info.Count; i++)
            {
                for (int h = 0; h < info[i].Count; h++)
                {
                    Console.WriteLine(info[i][h].ToString());
                }
            }
            */


            title_text = _title_text;
            if (use_photo)
            {
                img_list = _img_list;
                this.list_num = list_num + 1;
                list_num += 1;
                title_text.Add("图片");
            }

            init_title(operation, list_num);

            for (int i = 0; i < list_num; i++)
            {
                List<UILabel> t0 = new List<UILabel>();
                panels.Add(t0);
                if (!use_photo || i < list_num - 1 || img_list.Count == 0)
                {
                    for (int j = 0; j < num - 2; j++)
                    {
                        UILabel t1 = new Sunny.UI.UILabel();
                        //换成实际数据
                        if (info == null || i >= info.Count || info[i] == null )
                            t1.Text = "A" + i.ToString() + j.ToString();
                        else
                            t1.Text = info[i][j];
                        t1.Height = (h - 5) / num - 5;
                        t1.Width = (w - 10 - (w - 20) / 3 - 66) / list_num - 5;
                        t1.ForeColor = System.Drawing.Color.Blue;

                        panels[i].Add(t1);
                        //panels[i][j].Click += new System.EventHandler(this.panel_Click);

                        this.Controls.Add(panels[i][j]);
                        panels[i][j].Top = 5 + (j + 1) * (panels[i][j].Height + 5);
                        panels[i][j].Left = 10 + (w - 20) / 3 + i * (t1.Width + 5);
                    }
                }
                else {
                    for (int j = 0; j < num - 2; j++)
                    {
                        UILabel t1 = new Sunny.UI.UILabel();
                        t1.Image = img_list[j];
                        t1.Height = (h - 5) / num - 5;
                        t1.Width = (w - 10 - (w - 20) / 3 - 66) / list_num - 5;

                        panels[i].Add(t1);
                        //panels[i][j].Click += new System.EventHandler(this.panel_Click);

                        this.Controls.Add(panels[i][j]);
                        panels[i][j].Top = 5 + (j + 1) * (panels[i][j].Height + 5);
                        panels[i][j].Left = 10 + (w - 20) / 3 + i * (t1.Width + 5);
                    }
                }
            }
            for (int j = 0; j < panels[0].Count; j++) {
                op_index.Add(j);
                UIButton tem_del = new Sunny.UI.UIButton(), tem_up = new Sunny.UI.UIButton(), tem_down = new Sunny.UI.UIButton();
                tem_del.Width = tem_del.Height = 20;
                tem_up.Width = tem_up.Height = 20;
                tem_down.Width = tem_down.Height = 20;
                tem_del.Height = tem_up.Height = tem_down.Height = 40;
                tem_del.Text = "×";
                tem_up.Text = "↑";
                tem_down.Text = "↓";

                tem_del.Click += new System.EventHandler(this.del);
                tem_up.Click += new System.EventHandler(this.up);
                tem_down.Click += new System.EventHandler(this.down);

                del_btn_list.Add(tem_del);
                up_btn_list.Add(tem_up);
                down_btn_list.Add(tem_down);
                this.Controls.Add(tem_del);
                this.Controls.Add(tem_up);
                this.Controls.Add(tem_down);
                del_btn_list[j].Top = 5 + (j + 1) * (panel_height);
                up_btn_list[j].Top = 5 + (j + 1) * (panel_height);
                down_btn_list[j].Top = 5 + (j + 1) * (panel_height);
                up_btn_list[j].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 ;
                down_btn_list[j].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 22;
                del_btn_list[j].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 44;
            }

            add_btn = new Sunny.UI.UIButton();
            add_btn.Text = "添加";
            add_btn.Height = (h - 5) / num - 5;
            add_btn.Width = w - 10 - (w - 20) / 3;
            add_btn.Click += new System.EventHandler(this.add_Click);
            //add_btn.Click += new System.EventHandler(this.up_panel);


            this.Controls.Add(add_btn);
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            add_btn.Left = 10 + (w - 20) / 3;

            control_up_btn = new Sunny.UI.UIButton();
            control_down_btn = new Sunny.UI.UIButton();
            control_up_btn.Text = "↑";
            control_down_btn.Text = "↓";
            control_up_btn.Width = 40;
            control_down_btn.Width = 40;
            control_up_btn.Height = (this.Height - 15) / 2;
            control_down_btn.Height = (this.Height - 15) / 2;
            this.Controls.Add(control_up_btn);
            this.Controls.Add(control_down_btn);
            control_up_btn.Left = w + 5;
            control_down_btn.Left = w + 5;
            control_up_btn.Top = 5;
            control_down_btn.Top = 10 + control_up_btn.Height;

            this.resize(this.Width);
        }

        void init_title(string operation, int list_num)
        {
            name1 = new Sunny.UI.UILabel();
            if (operation == "Click")
                name1.Text = "点击";
            else if (operation == "Copy")
                name1.Text = "复制";
            else if (operation == "Paste")
                name1.Text = "粘贴";
            else if (operation == "DoubleClick")
                name1.Text = "双击";
            else if (operation == "RightClick")
                name1.Text = "右键菜单";
            else if (operation == "WindowFocusChange")
                name1.Text = "切换焦点";
            else if (operation == "WindowOpen")
                name1.Text = "打开窗口";
            else if (operation == "WindowClose")
                name1.Text = "关闭窗口";
            else if (operation == "TextInput")
                name1.Text = "文本输入";
            else if (operation == "MultiSelect")
                name1.Text = "多选";
            else if (operation == "Drag")
                name1.Text = "拖拽";
            else if (operation == "Save")
                name1.Text = "保存";
            else if (operation == "Enter")
                name1.Text = "回车";
            else
                name1.Text = "事件";
            name1.Width = (w - 20) / 3;
            name1.Height = (h - 5) / num - 5;
            name2 = new Sunny.UI.UILabel();
            name2.Text = operation;
            name2.Width = (w - 20) / 3;
            name2.Height = (h - 5) / num - 5;
            name1.ForeColor = System.Drawing.Color.Blue;
            name2.ForeColor = System.Drawing.Color.Blue;
            //name1.BackColor = System.Drawing.Color.LightBlue;
            //name2.BackColor = System.Drawing.Color.LightBlue;

            name1.MouseHover += new EventHandler(this.mouthHoverTest);

            this.Controls.Add(name1);
            //this.Controls.Add(name2);
            name1.Top = 5;
            name1.Left = 5;
            name2.Left = 5;
            name2.Top = name1.Height + 5;

            for(int i = 0; i < list_num; i++)
            {
                UILabel text1 = new Sunny.UI.UILabel();
                if (title_text == null)
                    text1.Text = "title" + i.ToString();
                else
                    text1.Text = title_text[i];
                text1.Width = (w - name2.Width - 10 - 66) / list_num - 5;
                text1.Height = (h - 5) / num - 5;
                text1.BackColor = System.Drawing.Color.LightBlue;
                this.Controls.Add(text1);
                title.Add(text1);
                text1.Top = 5;
                text1.Left = name1.Width + 10 + i*(text1.Width +5);
            }

            
        }
        
        public void panel_Click(object sender, System.EventArgs e)
        {
            int index = -1;
            for (int i = 0; i < list_num; i++)
            {
                for (int j = 0; j < panels[0].Count; j++)
                {
                    //出现相同元素的判定方式
                    //sender.Equals(control_list[i].control_up_btn)
                    if (sender.Equals(panels[i][j])){
                        index = j;
                        break;
                    }
                }
            }
            if (click_index < 0)
            {
                click_index = index;
                change_panel_color(index);
            }
            else if (click_index == index)
            {
                click_index = -1;
                change_panel_color(index);
            }
            else
            {
                change_panel_color(click_index);
                change_panel_color(index);
                click_index = index;
            }
        }
        
        public void change_panel_color(int index)
        {
            //System.Diagnostics.Debug.WriteLine(index);
           
            System.Drawing.Color tem_color = panels[0][index].ForeColor;
            for(int i = 0; i < list_num; i++)
            {
                panels[i][index].ForeColor = panels[i][index].BackColor;
                panels[i][index].BackColor = tem_color;
            }
        }

        public void add_img(string addr = "icon.ico")
        {
            Image img = Image.FromFile(addr);
            num += 1;
            h += panel_height;
            this.Height = h;
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            control_up_btn.Height = (this.Height - 15) / 2;
            control_down_btn.Height = (this.Height - 15) / 2;
            control_down_btn.Top = 10 + control_up_btn.Height;

            for (int i = 0; i < list_num; i++)
            {
                UILabel t = new Sunny.UI.UILabel();
                if (title[i].Text.ToString() == "Loop" || title[i].Text.ToString() == "循环")
                    t.Text = "第" + (panels[i].Count + 1).ToString() + "次循环";
                else
                    t.Image = img;
                count += 1;
                t.Height = (h - 5) / num - 5;
                t.Width = (w - 10 - (w - 20) / 3 - 66) / list_num - 5;
                panels[i].Add(t);
                //panels[i][panels[i].Count - 1].Click += new System.EventHandler(this.panel_Click);
                this.Controls.Add(panels[i][panels[i].Count - 1]);
                panels[i][panels[i].Count - 1].Top = 5 + (panels[i].Count) * (panels[i][panels[i].Count - 1].Height + 5);
                panels[i][panels[i].Count - 1].Left = 10 + (w - 20) / 3 + i * (t.Width + 5);
            }
            UIButton tem_del = new Sunny.UI.UIButton(), tem_up = new Sunny.UI.UIButton(), tem_down = new Sunny.UI.UIButton();
            tem_del.Width = tem_del.Height = 20;
            tem_up.Width = tem_up.Height = 20;
            tem_down.Width = tem_down.Height = 20;
            tem_del.Text = "×";
            tem_up.Text = "↑";
            tem_down.Text = "↓";
            tem_del.Click += new System.EventHandler(this.del);
            tem_up.Click += new System.EventHandler(this.up);
            tem_down.Click += new System.EventHandler(this.down);

            del_btn_list.Add(tem_del);
            up_btn_list.Add(tem_up);
            down_btn_list.Add(tem_down);
            this.Controls.Add(tem_del);
            this.Controls.Add(tem_up);
            this.Controls.Add(tem_down);
            del_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (panel_height);
            up_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (panel_height);
            down_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (panel_height);
            up_btn_list[del_btn_list.Count - 1].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2;
            down_btn_list[del_btn_list.Count - 1].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 22;
            del_btn_list[del_btn_list.Count - 1].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 44;
            this.resize(this.Width);
        }

        public void add_img_test(Image img)
        {
            img_label = new Sunny.UI.UILabel();
            img_label.Image = img;
            this.Controls.Add(img_label);
            img_label.Width = (w - 20) / 3;
            int name_h = (h - 5) / num - 5;
            img_label.Height = h - name_h - 20;
            img_label.Left = 5;
            img_label.Top = name_h + 5;
        }
        public void add_Click(object sender, System.EventArgs e)
        {

            //System.Diagnostics.Debug.WriteLine("add multiselect");
            op_index.Add(op_index.Count);
            num += 1;
            h += panel_height;
            this.Height = h;
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            control_up_btn.Height = (this.Height - 15) / 2;
            control_down_btn.Height = (this.Height - 15) / 2;
            control_down_btn.Top = 10 + control_up_btn.Height;

            for (int i = 0; i < list_num; i++)
            {
                UILabel t = new Sunny.UI.UILabel();
                if (title[i].Text.ToString() == "Loop" || title[i].Text.ToString() == "循环")
                    t.Text = "第" + (panels[i].Count + 1).ToString() + "次循环";
                else
                    t.Text = "text" + i.ToString() + ": " + count.ToString();
                count += 1;
                t.Height = (h - 5) / num - 5;
                t.Width = (w - 10 - (w - 20) / 3 - 66) / list_num - 5;
                panels[i].Add(t);
                //panels[i][panels[i].Count - 1].Click += new System.EventHandler(this.panel_Click);
                this.Controls.Add(panels[i][panels[i].Count - 1]);
                panels[i][panels[i].Count - 1].Top = 5 + (panels[i].Count) * (panels[i][panels[i].Count - 1].Height + 5);
                panels[i][panels[i].Count - 1].Left = 10 + (w - 20) / 3 + i * (t.Width + 5);
            }
            UIButton tem_del = new Sunny.UI.UIButton(), tem_up = new Sunny.UI.UIButton(), tem_down = new Sunny.UI.UIButton();
            tem_del.Width = tem_del.Height = 20;
            tem_up.Width = tem_up.Height = 20;
            tem_down.Width = tem_down.Height = 20;
            tem_del.Height = tem_up.Height = tem_down.Height = 40;

            tem_del.Text = "×";
            tem_up.Text = "↑";
            tem_down.Text = "↓";
            tem_del.Click += new System.EventHandler(this.del);
            tem_up.Click += new System.EventHandler(this.up);
            tem_down.Click += new System.EventHandler(this.down);

            del_btn_list.Add(tem_del);
            up_btn_list.Add(tem_up);
            down_btn_list.Add(tem_down);
            this.Controls.Add(tem_del);
            this.Controls.Add(tem_up);
            this.Controls.Add(tem_down);
            del_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (panel_height);
            up_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (panel_height);
            down_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (panel_height);
            up_btn_list[del_btn_list.Count - 1].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2;
            down_btn_list[del_btn_list.Count - 1].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 22;
            del_btn_list[del_btn_list.Count - 1].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 44;
            this.resize(this.Width);
        }
        
        private void del(object sender, System.EventArgs e)
        {
            int index = -1;
            for (int i = 0; i < del_btn_list.Count; i++)
            {
                if (sender.Equals(del_btn_list[i]))
                {
                    index = i;
                    break;
                }
            }
            if (num > 2 && index >= 0)
            {
                op_index.RemoveAt(index);
                for (int i = index; i < panels[0].Count - 1; i++)
                {
                    for (int j = 0; j < list_num; j++)
                    {
                        //System.Diagnostics.Debug.WriteLine(i.ToString() + j.ToString());
                        panels[j][i].Text = panels[j][i + 1].Text;
                    }
                }
                num -= 1;
                for (int i = 0; i < list_num; i++)
                {
                    this.Controls.Remove(panels[i][num - 2]);
                    panels[i].RemoveAt(panels[i].Count - 1);
                }
                this.Controls.Remove(del_btn_list[del_btn_list.Count - 1]);
                this.Controls.Remove(up_btn_list[up_btn_list.Count - 1]);
                this.Controls.Remove(down_btn_list[down_btn_list.Count - 1]);
                del_btn_list.RemoveAt(del_btn_list.Count - 1);
                up_btn_list.RemoveAt(up_btn_list.Count - 1);
                down_btn_list.RemoveAt(down_btn_list.Count - 1);

                h -= panel_height;
                this.Height = h;
                add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                control_up_btn.Height = (this.Height - 15) / 2;
                control_down_btn.Height = (this.Height - 15) / 2;
                control_down_btn.Top = 10 + control_up_btn.Height;
            }
            this.resize(this.Width);
        }
        private void down(object sender, System.EventArgs e)
        {
            int index = -1;
            for (int i = 0; i < down_btn_list.Count; i++)
            {
                if (sender.Equals(down_btn_list[i]))
                {
                    index = i;
                    break;
                }
            }
            if (index >= 0 && index < panels[0].Count - 1)
            {
                int t_index = op_index[index + 1];
                op_index.RemoveAt(index + 1);
                op_index.Insert(index, t_index);
                for (int i = 1; i < list_num; i++)
                {
                    string t = panels[i][index].Text;
                    panels[i][index].Text = panels[i][index + 1].Text;
                    panels[i][index + 1].Text = t;
                    Image t_img = null;
                        t_img = panels[i][index].Image;
                        panels[i][index].Image = panels[i][index + 1].Image;
                    panels[i][index + 1].Image = t_img;
                }
            }
            this.resize(this.Width);
        }
        //TODO:添加图片上下移动，更改大小图片更清晰（边缘扩大） DONE
        private void up(object sender, System.EventArgs e)
        {
            int index = -1;
            for (int i = 0; i < up_btn_list.Count; i++)
            {
                if (sender.Equals(up_btn_list[i]))
                {
                    index = i;
                    break;
                }
            }
            if (index > 0)
            {
                int t_index = op_index[index];
                op_index.RemoveAt(index);
                op_index.Insert(index - 1, t_index);
                for (int i = 1; i < list_num; i++)
                {
                    string t = panels[i][index].Text;
                    panels[i][index].Text = panels[i][index - 1].Text;
                    panels[i][index - 1].Text = t;
                    Image t_img = null;
                    //if(panels[i][index].Image != null)
                        t_img = panels[i][index].Image;
                    //if(panels[i][index - 1].Image != null)
                        panels[i][index].Image = panels[i][index - 1].Image;
                    panels[i][index - 1].Image = t_img;
                }
            }
            this.resize(this.Width);
        }

        public void resize(int width)
        {
            this.Width = width;
            int w = width - 50;

            for(int i = 0; i < title.Count; i++)
            {
                title[i].Width = (w - name1.Width - 10 - 66) / list_num - 5;
                title[i].Left = name1.Width + 10 + i * (title[i].Width + 5);
            }
            title[title.Count - 1].Width += 66;

            name1.Width = (w - 20) / 3;
            if(img_label != null)
                img_label.Width = (w - 20) / 3;


            add_btn.Width = w - 10 - (w - 20) / 3;
            add_btn.Left = 10 + (w - 20) / 3;

            control_up_btn.Left = w + 5;
            control_down_btn.Left = w + 5;

            for (int i = 0; i < panels.Count; i++)
            {
                for (int j = 0; j < panels[0].Count; j++)
                {
                    panels[i][j].Width = (w - 10 - (w - 20) / 3 - 66) / list_num - 5;
                    panels[i][j].Left = 10 + (w - 20) / 3 + i * (panels[i][j].Width + 5);
                }
            }

            for(int i = 0; i < del_btn_list.Count; i++)
            {
                up_btn_list[i].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2;
                down_btn_list[i].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 22;
                del_btn_list[i].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 44;
            }
        }

        private void mouthHoverTest(object sender, EventArgs e)
        {
            // 创建the ToolTip 
            ToolTip toolTip1 = new ToolTip();
            // 设置显示样式
            toolTip1.AutoPopDelay = 5000;//提示信息的可见时间
            toolTip1.InitialDelay = 500;//事件触发多久后出现提示
            toolTip1.ReshowDelay = 500;//指针从一个控件移向另一个控件时，经过多久才会显示下一个提示框
            toolTip1.ShowAlways = true;//是否显示提示框
            //  设置伴随的对象.
            toolTip1.SetToolTip(name1, "操作类型");//设置提示按钮和提示内容
        }
    }

    class UIAdvanced: UIPanel
    {
        int height, width;
        List<string> type_list = new List<string>();
        List<List<List<string>>> data_list = new List<List<List<string>>>();
        List<List<Image>> img_whole_list = new List<List<Image>>();
        int panel_height = 60, panel_width = 200;
        int loop_num = 0;
        public List<List<UILabel>> labels= new List<List<UILabel>>();
        public List<List<UILabel>> images = new List<List<UILabel>>();

        public List<UILabel> loop_title = new List<UILabel>();
        public UILabel op_title = new UILabel();
        public List<UILabel> op = new List<UILabel>();
        public List<UILabel> arrows = new List<UILabel>();

        public List<UIButton> left_shift = new List<UIButton>();
        public List<UIButton> right_shift = new List<UIButton>();
        public List<UIButton> del_btns = new List<UIButton>();

        public UIAdvanced(List<string> _type_list, 
            List<List<List<string>>> _data_list, List<List<Image>> _img_whole_list)
        {
            loop_num = _data_list[0][0].Count;
            Console.WriteLine("循环次数为：" + loop_num.ToString());
            height = 15 + (_type_list.Count + 2) * (panel_height);
            width = 15 + (loop_num + 1) * (panel_width) + (loop_num - 1) * (panel_height * 4 / 3);
            type_list = _type_list;
            data_list = _data_list;
            img_whole_list = _img_whole_list;
            init_title();
            init_operation();
            init_data();
            init_bottom_btn();
            init_arrow();
            resize();
            //execution(0);
            /*
Console.WriteLine("need text: ");

for(int i = 0; i < _title_text.Count; i++)
{
    Console.WriteLine(_title_text[i].ToString());
}
for (int i = 0; i < info.Count; i++)
{
    for (int h = 0; h < info[i].Count; h++)
    {
        Console.WriteLine(info[i][h].ToString());
    }
}
*/
        }

        public void init_title()
        {
            op_title.Width = panel_width;
            op_title.Height = panel_height;
            op_title.BackColor = System.Drawing.Color.Blue;
            this.Controls.Add(op_title);
            op_title.Top = 5;
            op_title.Left = 5;
            for (int i = 0; i < loop_num; i++)
            {
                UILabel panel = new UILabel();
                loop_title.Add(panel);
                loop_title[i].BorderStyle = BorderStyle.FixedSingle;
                loop_title[i].StyleCustomMode = true;
                loop_title[i].Font = new Font("华文中宋", 10f, FontStyle.Bold);
                loop_title[i].Width = panel_width;
                loop_title[i].Height = panel_height;
                loop_title[i].BackColor = System.Drawing.Color.FromArgb(232, 242, 239);
                loop_title[i].Text = data_list[0][0][i];
                this.Controls.Add(loop_title[i]);
                loop_title[i].Top = 5;
                if (i == 0)
                    loop_title[i].Left = 5 + (i + 1) * (panel_width + 5);
                else
                    loop_title[i].Left = 10 + (i + 1) * panel_width + (i) * (panel_height * 4 / 3);
            }
        }
        
        public void init_operation()
        {
            for(int i = 0; i < type_list.Count; i++)
            {
                UILabel panel = new UILabel();
                op.Add(panel);
                op[i].BorderStyle = BorderStyle.FixedSingle;
                op[i].StyleCustomMode = true;
                op[i].Font = new Font("华文中宋", 10f, FontStyle.Bold);
                op[i].Width = panel_width;
                op[i].Height = panel_height;
                op[i].BackColor = System.Drawing.Color.FromArgb(85, 115, 98);
                op_title.BackColor = System.Drawing.Color.FromArgb(85, 115, 98);
                string operation = "事件";
                if (type_list[i] == "Click")
                    operation = "点击";
                else if (type_list[i] == "Copy")
                    operation = "复制";
                else if (type_list[i] == "Paste")
                    operation = "粘贴";
                else if (type_list[i] == "DoubleClick")
                    operation = "双击";
                else if (type_list[i] == "RightClick")
                    operation = "右键菜单";
                else if (type_list[i] == "WindowFocusChange")
                    operation = "切换焦点";
                else if (type_list[i] == "WindowOpen")
                    operation = "打开窗口";
                else if (type_list[i] == "WindowClose")
                    operation = "关闭窗口";
                else if (type_list[i] == "TextInput")
                    operation = "文本输入";
                else if (type_list[i] == "MultiSelect")
                    operation = "多选";
                else if (type_list[i] == "Drag")
                    operation = "拖拽";
                else if (type_list[i] == "Save")
                    operation = "保存";
                else if (type_list[i] == "Enter")
                    operation = "回车";
                else
                    operation = "事件";
                op[i].Text = operation;
                op[i].ForeColor = Color.FromArgb(255, 255, 255);
                this.Controls.Add(op[i]);
                op[i].Top = 5 + (i + 1) * (panel_height);
                op[i].Left = 5;
            }
        }
        //修改height和width后调用
        
        public void init_data()
        {
            for(int i = 0; i < data_list.Count; i++)
            {
                //第i个operation
                List<UILabel> label_list = new List<UILabel>();
                List<UILabel> img_list = new List<UILabel>();
                if (img_whole_list[i].Count == data_list[i][1].Count)
                {
                    for (int j = 0; j < data_list[0][1].Count; j++)
                    {
                        UILabel label = new UILabel();
                        label_list.Add(label);
                        label_list[j].BorderStyle = BorderStyle.FixedSingle;
                        label_list[j].StyleCustomMode = true;
                        label_list[j].Font = new Font("华文中宋", 10f);
                        label_list[j].Width = panel_width / 2;
                        label_list[j].Height = panel_height;
                        label_list[j].BackColor = System.Drawing.Color.FromArgb(232, 242, 239);
                        //label_list[j].ForeColor = System.Drawing.Color.White;
                        label_list[j].Text = data_list[i][1][j];
                        this.Controls.Add(label_list[j]);
                        label_list[j].Top = 5 + (i + 1) * (panel_height);
                        if (j == 0)
                            label_list[j].Left = 5 + (j + 1) * (panel_width + 5);
                        else
                            label_list[j].Left = 10 + (j + 1) * panel_width + (j) * (panel_height * 4 / 3);
                        UILabel img = new UILabel();
                        img_list.Add(img);
                        img_list[j].BorderStyle = BorderStyle.FixedSingle;
                        img_list[j].StyleCustomMode = true;
                        img_list[j].BackColor = System.Drawing.Color.FromArgb(232, 242, 239);
                        img_list[j].Width = panel_width / 2;
                        img_list[j].Height = panel_height;
                        img_list[j].Image = img_whole_list[i][j];
                        this.Controls.Add(img_list[j]);
                        img_list[j].Top = 5 + (i + 1) * (panel_height);
                        if (j == 0)
                            img_list[j].Left = 5 + (j + 1) * (panel_width + 5) + panel_width / 2;
                        else
                            img_list[j].Left = 10 + (j + 1) * panel_width + (j) * (panel_height * 4 / 3) + panel_width / 2;
                    }
                }
                else
                {
                    for (int j = 0; j < data_list[0][1].Count; j++)
                    {
                        UILabel label = new UILabel();
                        label_list.Add(label);
                        label_list[j].BorderStyle = BorderStyle.FixedSingle;
                        label_list[j].StyleCustomMode = true;
                        label_list[j].Font = new Font("华文中宋", 10f);
                        label_list[j].BackColor = System.Drawing.Color.FromArgb(232, 242, 239);
                        label_list[j].Width = panel_width;
                        label_list[j].Height = panel_height;
                        label_list[j].Text = data_list[i][1][j];
                        this.Controls.Add(label_list[j]);
                        label_list[j].Top = 5 + (i + 1) * (panel_height);
                        if (j == 0)
                            label_list[j].Left = 5 + (j + 1) * (panel_width + 5);
                        else
                            label_list[j].Left = 10 + (j + 1) * panel_width + (j) * (panel_height * 4 / 3);
                    }
                }
                labels.Add(label_list);
                images.Add(img_list);
            }
        }
        
        public void init_bottom_btn()
        {
            for(int i = 0; i < data_list[0][1].Count; i++)
            {
                UIButton ls_btn = new UIButton();
                UIButton rs_btn = new UIButton();
                UIButton del_btn = new UIButton();
                ls_btn.Height = panel_height;
                ls_btn.Width = (panel_width - 20) / 3;
                rs_btn.Height = panel_height;
                rs_btn.Width = (panel_width - 20) / 3;
                del_btn.Height = panel_height;
                del_btn.Width = (panel_width - 20) / 3;
                ls_btn.Text = "←";
                rs_btn.Text = "→";
                del_btn.Text = "×";
                ls_btn.Font = new Font("华文中宋", 15f, FontStyle.Bold);
                rs_btn.Font = new Font("华文中宋", 15f, FontStyle.Bold);
                del_btn.Font = new Font("华文中宋", 15f, FontStyle.Bold);

                ls_btn.StyleCustomMode = true;
                ls_btn.FillColor = Color.FromArgb(85, 115, 98);
                ls_btn.ForeColor = Color.White;
                rs_btn.StyleCustomMode = true;
                rs_btn.FillColor = Color.FromArgb(85, 115, 98);
                rs_btn.ForeColor = Color.White;
                del_btn.StyleCustomMode = true;
                del_btn.FillColor = Color.FromArgb(85, 115, 98);
                del_btn.ForeColor = Color.White;

                if (i == 0)
                    ls_btn.Left = 5 + (i + 1) * (panel_width + 5);
                else
                    ls_btn.Left = 10 + (i + 1) * panel_width + (i) * (panel_height * 4 / 3);
                ls_btn.Top = 10 + (data_list.Count + 1) * (panel_height);
                if (i == 0)
                    del_btn.Left = 5 + (i + 1) * (panel_width + 5) + 10 + ls_btn.Width;
                else
                    del_btn.Left = 10 + (i + 1) * panel_width + (i) * (panel_height * 4 / 3) + 10 + ls_btn.Width;
                //del_btn.Left = 5 + (i + 1) * (panel_width + 5) + 10 + ls_btn.Width;
                del_btn.Top = 10 + (data_list.Count + 1) * (panel_height);
                if (i == 0)
                    rs_btn.Left = 5 + (i + 1) * (panel_width + 5) + 10 + ls_btn.Width + 10 + del_btn.Width;
                else
                    rs_btn.Left = 10 + (i + 1) * panel_width + (i) * (panel_height * 4 / 3) + 10 + ls_btn.Width + 10 + del_btn.Width;
                //rs_btn.Left = 5 + (i + 1) * (panel_width + 5) + 10 + ls_btn.Width + 10 + del_btn.Width;
                rs_btn.Top = 10 + (data_list.Count + 1) * (panel_height);
                ls_btn.Click += new System.EventHandler(this.left_shift_event);
                rs_btn.Click += new System.EventHandler(this.right_shift_event);
                del_btn.Click += new System.EventHandler(this.del_event);
                del_btn.BackColor = Color.Red;
                this.Controls.Add(ls_btn);
                this.Controls.Add(del_btn);
                this.Controls.Add(rs_btn);
                left_shift.Add(ls_btn);
                right_shift.Add(rs_btn);
                del_btns.Add(del_btn);
            }
        }

        public void init_arrow()
        {
            Image img = Image.FromFile(Path.Combine(Global.root_dir,"arrow.png"));
            for (int i = 0; i < loop_num - 1; i++)
            {
                UILabel arrow = new UILabel();
                arrows.Add(arrow);
                arrows[i].Width = panel_height;
                arrows[i].Height = panel_height * 2 / 3;
                arrows[i].Image = img;
                this.Controls.Add(arrows[i]);
                arrows[i].Top = 5 + panel_height / 6;
                arrows[i].Left = 10 + (i + 2) * panel_width + 10 + i * (panel_height * 4 / 3);
            }
        }
        
        private void del_event(object sender, System.EventArgs e)
        {
            int index = -1;
            for (int i = 0; i < del_btns.Count; i++)
            {
                if (sender.Equals(del_btns[i]))
                {
                    index = i;
                    break;
                }
            }
            
            for(int i = 0; i < labels.Count; i++)
            {
                for(int j = index; j < labels[i].Count - 1; j++)
                {
                    labels[i][j].Text = labels[i][j + 1].Text;
                    if(images[i].Count - 1 > j)
                    {
                        images[i][j].Image = images[i][j + 1].Image;
                    }
                }
            }
            for (int i = 0; i < labels.Count; i++)
            {
                data_list[i][1].RemoveAt(index);
                data_list[i][0].RemoveAt(index);
                img_whole_list[i].RemoveAt(index);
                if(images[i].Count == labels[i].Count)
                {
                    //Console.WriteLine(images[i].Count);
                    this.Controls.Remove(images[i][images[i].Count - 1]);
                    //Console.WriteLine(images.Count);
                    images[i].RemoveAt(images[i].Count - 1);
                }
                this.Controls.Remove(labels[i][labels[i].Count - 1]);
                labels[i].RemoveAt(labels[i].Count - 1);
            }
            this.Controls.Remove(right_shift[right_shift.Count - 1]);
            this.Controls.Remove(left_shift[left_shift.Count - 1]);
            this.Controls.Remove(del_btns[del_btns.Count - 1]);
            this.Controls.Remove(loop_title[loop_title.Count - 1]);
            right_shift.RemoveAt(right_shift.Count - 1);
            left_shift.RemoveAt(left_shift.Count - 1);
            del_btns.RemoveAt(del_btns.Count - 1);
            loop_title.RemoveAt(loop_title.Count - 1);
            this.width -= (panel_width + 5);
            resize();
        }
        
        private void left_shift_event(object sender, System.EventArgs e)
        {
            int index = -1;
            for (int i = 0; i < left_shift.Count; i++)
            {
                if (sender.Equals(left_shift[i]))
                {
                    index = i;
                    break;
                }
            }
            Console.WriteLine("left shift event, index: " + index.ToString());
            if (index > 0 && index < labels[0].Count)
            {
                for(int i = 0; i < labels.Count; i++)
                {
                    string temp = data_list[i][1][index - 1];
                    data_list[i][1][index - 1] = data_list[i][1][index];
                    data_list[i][1][index] = temp;
                    temp = labels[i][index - 1].Text;
                    labels[i][index - 1].Text = labels[i][index].Text;
                    labels[i][index].Text = temp;
                    if(img_whole_list[i].Count > 0)
                    {
                        Image t_img = null;
                        t_img = images[i][index - 1].Image;
                        images[i][index - 1].Image = images[i][index].Image;
                        images[i][index].Image = t_img;
                    }
                }
            }
            this.resize();
        }
        //TODO:添加图片上下移动，更改大小图片更清晰（边缘扩大） DONE
        private void right_shift_event(object sender, System.EventArgs e)
        {
            int index = -1;
            for (int i = 0; i < right_shift.Count; i++)
            {
                if (sender.Equals(right_shift[i]))
                {
                    index = i;
                    break;
                }
            }
            Console.WriteLine("right shift event, index: " + index.ToString());
            if (index >= 0 && index < labels[0].Count - 1)
            {
                for (int i = 0; i < labels.Count; i++)
                {
                    string temp = data_list[i][1][index + 1];
                    data_list[i][1][index + 1] = data_list[i][1][index];
                    data_list[i][1][index] = temp;
                    temp = labels[i][index + 1].Text;
                    labels[i][index + 1].Text = labels[i][index].Text;
                    labels[i][index].Text = temp;
                    if (img_whole_list[i].Count > 0)
                    {
                        Image t_img = null;
                        t_img = images[i][index + 1].Image;
                        images[i][index + 1].Image = images[i][index].Image;
                        images[i][index].Image = t_img;
                    }
                }
            }
            this.resize();
        }

        public void resize()
        {
            this.Width = width;
            this.Height = height;
        }
    
        //将第index次循环的操作标记为已复现（变深绿，标题改变）
        public void execution(int index)
        {
            loop_title[index].BorderStyle = BorderStyle.FixedSingle;
            loop_title[index].Width = panel_width;
            loop_title[index].Height = panel_height;
            //loop_title[i].BackColor = System.Drawing.Color.FromArgb(232, 242, 239);
            loop_title[index].BackColor = System.Drawing.Color.FromArgb(85, 115, 98);
            loop_title[index].Text = data_list[0][0][index] + "(已做)";
            loop_title[index].StyleCustomMode = true;
            loop_title[index].ForeColor = Color.White;
            this.Controls.Remove(loop_title[index]);
            this.Controls.Add(loop_title[index]);
            loop_title[index].Top = 5;
            if (index == 0)
                loop_title[index].Left = 5 + (index + 1) * (panel_width + 5);
            else
                loop_title[index].Left = 10 + (index + 1) * panel_width + (index) * (panel_height * 4 / 3);

            for (int i = 0; i < data_list.Count; i++)
            {
                //第i个operation
                List<UILabel> label_list = new List<UILabel>();
                List<UILabel> img_list = new List<UILabel>();
                int j = index;
                if (img_whole_list[i].Count == data_list[i][1].Count)
                {
                    labels[i][j].BorderStyle = BorderStyle.FixedSingle;
                    labels[i][j].StyleCustomMode = true;
                    labels[i][j].Width = panel_width / 2;
                    labels[i][j].Height = panel_height;
                    labels[i][j].BackColor = System.Drawing.Color.FromArgb(85, 115, 98);
                    labels[i][j].ForeColor = System.Drawing.Color.White;
                    labels[i][j].Text = data_list[i][1][j];
                    this.Controls.Remove(labels[i][j]);
                    this.Controls.Add(labels[i][j]);
                    labels[i][j].Top = 5 + (i + 1) * (panel_height);
                    if (j == 0)
                        labels[i][j].Left = 5 + (j + 1) * (panel_width + 5);
                    else
                        labels[i][j].Left = 10 + (j + 1) * panel_width + (j) * (panel_height * 4 / 3);
                    images[i][j].BorderStyle = BorderStyle.FixedSingle;
                    images[i][j].StyleCustomMode = true;
                    images[i][j].BackColor = System.Drawing.Color.FromArgb(85, 115, 98);
                    images[i][j].Width = panel_width / 2;
                    images[i][j].Height = panel_height;
                    images[i][j].Image = img_whole_list[i][j];
                    this.Controls.Remove(images[i][j]);
                    this.Controls.Add(images[i][j]);
                    images[i][j].Top = 5 + (i + 1) * (panel_height);
                    if (j == 0)
                        images[i][j].Left = 5 + (j + 1) * (panel_width + 5) + panel_width / 2;
                    else
                        images[i][j].Left = 10 + (j + 1) * panel_width + (j) * (panel_height * 4 / 3) + panel_width / 2;
                }
                else
                {
                    labels[i][j].BorderStyle = BorderStyle.FixedSingle;
                    labels[i][j].StyleCustomMode = true;
                    labels[i][j].BackColor = System.Drawing.Color.FromArgb(85, 115, 98);
                    labels[i][j].ForeColor = Color.White;
                    labels[i][j].Width = panel_width;
                    labels[i][j].Height = panel_height;
                    labels[i][j].Text = data_list[i][1][j];
                    this.Controls.Remove(labels[i][j]);
                    this.Controls.Add(labels[i][j]);
                    labels[i][j].Top = 5 + (i + 1) * (panel_height);
                    if (j == 0)
                        labels[i][j].Left = 5 + (j + 1) * (panel_width + 5);
                    else
                        labels[i][j].Left = 10 + (j + 1) * panel_width + (j) * (panel_height * 4 / 3);
                }
            }
        }
    }
}
