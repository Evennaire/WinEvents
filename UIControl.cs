using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using Sunny.UI;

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
        //改成img
        UIButton add_btn, del_btn, up_btn, down_btn;
        UILabel name1, name2;
        UILabel img_label;
        //与上面btn区分
        public UIButton control_up_btn, control_down_btn;

        public List<UIButton> del_btn_list = new List<UIButton>();
        public List<UIButton> up_btn_list = new List<UIButton>();
        public List<UIButton> down_btn_list = new List<UIButton>();
        public List<Image> img_list = new List<Image>();

        private int panel_height = 45;

        //TODO:调整字体大小 Done(调整panel_height)
        public UIBase(string operation, int _num, int list_num = 1, List<string> _title_text = null, List<List<string>> info = null, int _w = 420, int ui_index = -1, bool use_photo = false, List<Image> _img_list = null)
        {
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

        private void del_Click(object sender, System.EventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("del multiselect");
            if (num > 2 && click_index >= 0)
            {
                for (int i = click_index; i < panels[0].Count - 1; i++)
                {
                    for(int j = 0; j < list_num; j++)
                    {
                        //System.Diagnostics.Debug.WriteLine(i.ToString() + j.ToString());
                        panels[j][i].Text = panels[j][i + 1].Text;
                    }
                }
                change_panel_color(click_index);
                click_index = -1;
                num -= 1;
                for(int i = 0; i < list_num; i++)
                {
                    this.Controls.Remove(panels[i][num - 2]);
                    panels[i].RemoveAt(panels[i].Count - 1);
                }
                h -= panel_height;
                this.Height = h;
                add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                control_up_btn.Height = (this.Height - 15) / 2;
                control_down_btn.Height = (this.Height - 15) / 2;
                control_down_btn.Top = 10 + control_up_btn.Height;
            }
            this.resize(this.Width);

        }

        private void up_panel(object sender, System.EventArgs e)
        {
            if (click_index > 0)
            {
                for(int i = 0; i < list_num; i++)
                {
                    string t = panels[i][click_index].Text;
                    panels[i][click_index].Text = panels[i][click_index - 1].Text;
                    panels[i][click_index - 1].Text = t;
                    Image t_img = panels[i][click_index].Image;
                    panels[i][click_index].Image = panels[i][click_index - 1].Image;
                    panels[i][click_index - 1].Image = t_img;
                }
                click_index -= 1;
                change_panel_color(click_index + 1);
                change_panel_color(click_index);
            }
            this.resize(this.Width);

        }

        private void down_panel(object sender, System.EventArgs e)
        {
            System.Diagnostics.Debug.WriteLine(click_index);
            if (click_index >= 0 && click_index < panels[0].Count - 1)
            {
                for (int i = 0; i < list_num; i++)
                {
                    string t = panels[i][click_index].Text;
                    panels[i][click_index].Text = panels[i][click_index + 1].Text;
                    panels[i][click_index + 1].Text = t;
                    Image t_img = panels[i][click_index].Image;
                    panels[i][click_index].Image = panels[i][click_index + 1].Image;
                    panels[i][click_index + 1].Image = t_img;
                }
                click_index += 1;
                change_panel_color(click_index - 1);
                change_panel_color(click_index);
            }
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
                for (int i = 0; i < list_num; i++)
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
                for (int i = 0; i < list_num; i++)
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
    }
}
