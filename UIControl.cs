using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using Sunny.UI;

namespace WinEvents
{
    class UIMultiSelect
    {
        public int h, w, num, count = 0;
        public UIPanel panel = new Sunny.UI.UIPanel();
        public List<UILabel> from = new List<UILabel>();
        public List<UILabel> to = new List<UILabel>();
        public int click_index;
        UIButton add_btn, del_btn, up_btn, down_btn;
        public UIMultiSelect(int _num, List<string> _from = null, List<string> _to = null)
        {
            click_index = -1;
            num = _num > 2 ? _num : 2;
            h = 5 * num + 5 + 20 * num;
            //基础宽度200*3，20为留的间隙
            w = 600 + 20;
            panel.Height = h;
            panel.Width = w;
            UILabel name1 = new Sunny.UI.UILabel();
            name1.Text = "MultiSelect";
            name1.Width = (w - 20) / 3;
            name1.Height = (h - 5) / num - 5;
            UILabel name2 = new Sunny.UI.UILabel();
            name2.Text = "多选/拖拽选择";
            name2.Width = (w - 20) / 3;
            name2.Height = (h - 5) / num - 5;
            name1.ForeColor = System.Drawing.Color.Blue;
            name2.ForeColor = System.Drawing.Color.Blue;
            panel.Controls.Add(name1);
            panel.Controls.Add(name2);
            name1.Top = 5;
            name1.Left = 5;
            name2.Left = 5;
            name2.Top = name1.Height + 5;

            UILabel text1 = new Sunny.UI.UILabel();
            text1.Text = "From ----> To";
            text1.Width = w - name2.Width - 15;
            text1.Height = (h - 5) / num - 5;
            panel.Controls.Add(text1);
            text1.Top = 5;
            text1.Left = name1.Width + 10;

            for (int j = 0; j < num - 2; j++)
            {
                UILabel t1 = new Sunny.UI.UILabel();
                UILabel t2 = new Sunny.UI.UILabel();
                //换成实际数据
                if (_from == null)
                    t1.Text = "A" + j.ToString();
                else
                    t1.Text = _from[j];
                if (_to == null)
                    t2.Text = "B" + j.ToString();
                else
                    t2.Text = _to[j];
                t1.Height = (h - 5) / num - 5;
                t2.Height = (h - 5) / num - 5;
                t1.Width = (w - 20) / 3;
                t2.Width = (w - 20) / 3;
                t1.ForeColor = System.Drawing.Color.Blue;
                t2.ForeColor = System.Drawing.Color.Blue;
                from.Add(t1);
                to.Add(t2);
                from[j].Click += new System.EventHandler(this.from_Click);
                to[j].Click += new System.EventHandler(this.from_Click);

                panel.Controls.Add(from[j]);
                panel.Controls.Add(to[j]);
                from[j].Top = 5 + (j + 1) * (from[j].Height + 5);
                to[j].Top = 5 + (j + 1)* (from[j].Height + 5);
                from[j].Left = 10 + name1.Width;
                to[j].Left = 15 + name1.Width + from[j].Width;

            }
            
            del_btn = new Sunny.UI.UIButton();
            del_btn.Text = "Del";
            del_btn.Height = (h - 5) / num - 5;
            del_btn.Width = (w - 20) / 6;
            del_btn.Click += new System.EventHandler(this.del_Click);
            //del_btn.Click += new System.EventHandler(this.down_panel);

            panel.Controls.Add(del_btn);
            del_btn.Top = 5 + (num - 1) * (del_btn.Height + 5);
            del_btn.Left = 10 + name1.Width;

            add_btn = new Sunny.UI.UIButton();
            add_btn.Text = "Add";
            add_btn.Height = (h - 5) / num - 5;
            add_btn.Width = (w - 20) / 6;
            add_btn.Click += new System.EventHandler(this.add_Click);
            //add_btn.Click += new System.EventHandler(this.up_panel);

            panel.Controls.Add(add_btn);
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            add_btn.Left = 13 + name1.Width + del_btn.Width;

            up_btn = new Sunny.UI.UIButton();
            up_btn.Text = "Up";
            up_btn.Height = (h - 5) / num - 5;
            up_btn.Width = (w - 20) / 6;
            up_btn.Click += new System.EventHandler(this.up_panel);
            //add_btn.Click += new System.EventHandler(this.up_panel);

            panel.Controls.Add(up_btn);
            up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            up_btn.Left = 16 + name1.Width + del_btn.Width + add_btn.Width;

            down_btn = new Sunny.UI.UIButton();
            down_btn.Text = "Down";
            down_btn.Height = (h - 5) / num - 5;
            down_btn.Width = (w - 20) / 6;
            down_btn.Click += new System.EventHandler(this.down_panel);
            //add_btn.Click += new System.EventHandler(this.up_panel);

            panel.Controls.Add(down_btn);
            down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            down_btn.Left = 19 + name1.Width + del_btn.Width + add_btn.Width + up_btn.Width;
        }

        private void add_Click(object sender, System.EventArgs e)
        {
            //System.Diagnostics.Debug.WriteLine("add multiselect");
            num += 1;
            h = 5 * num + 5 + 20 * num;
            panel.Height = h;
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            del_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);

            UILabel t1 = new Sunny.UI.UILabel();
            UILabel t2 = new Sunny.UI.UILabel();
            //换成实际数据
            t1.Text = "test A" + count.ToString();
            t2.Text = "test B" + count.ToString();
            count += 1;
            t1.Height = (h - 5) / num - 5;
            t2.Height = (h - 5) / num - 5;
            t1.Width = (w - 20) / 3;
            t2.Width = (w - 20) / 3;
            from.Add(t1);
            to.Add(t2);
            from[from.Count - 1].Click += new System.EventHandler(this.from_Click);
            to[from.Count - 1].Click += new System.EventHandler(this.from_Click);
            panel.Controls.Add(from[from.Count - 1]);
            panel.Controls.Add(to[from.Count - 1]);
            from[from.Count - 1].Top = 5 + (from.Count) * (from[from.Count - 1].Height + 5);
            to[from.Count - 1].Top = 5 + (from.Count) * (from[from.Count - 1].Height + 5);
            from[from.Count - 1].Left = 10 + from[from.Count - 1].Width;
            to[from.Count - 1].Left = 15 + from[from.Count - 1].Width + from[from.Count - 1].Width;
        }

        private void del_Click(object sender, System.EventArgs e)
        {
            //System.Diagnostics.Debug.WriteLine("del multiselect");
            if (num > 2 && click_index >= 0)
            {
                for(int i = click_index; i < from.Count - 1; i++)
                {
                    from[i].Text = from[i + 1].Text;
                    to[i].Text = to[i + 1].Text;
                }
                change_panel_color(click_index);    
                click_index = -1;
                num -= 1;
                panel.Controls.Remove(from[num - 2]);
                panel.Controls.Remove(to[num - 2]);
                from.RemoveAt(from.Count - 1);
                to.RemoveAt(to.Count - 1);
                h = 5 * num + 5 + 20 * num;
                panel.Height = h;
                add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                del_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            }
        }

        private void from_Click(object sender, System.EventArgs e)
        {
            //保留下text内容
            string text = sender.ToString();//Sunny.UI.UILabel, Text: A1
            while (text[0].ToString() != ":")
            {
                text = text.RemoveLeft(1);
            }
            text = text.RemoveLeft(1).Trim();

            int index = -1;
            for(int i = 0; i < from.Count; i++)
            {
                if(from[i].Text.ToString() == text || to[i].Text.ToString() == text)
                {
                    index = i;
                    break;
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

        private void up_panel(object sender, System.EventArgs e)
        {
            if(click_index > 0)
            {
                string temp = from[click_index].Text;
                from[click_index].Text = from[click_index - 1].Text;
                from[click_index - 1].Text = temp;
                to[click_index].Text = to[click_index - 1].Text;
                to[click_index - 1].Text = temp;
                click_index -= 1;
                change_panel_color(click_index + 1);
                change_panel_color(click_index);
            }
        }

        private void down_panel(object sender, System.EventArgs e)
        {
            if (click_index >= 0 && click_index < from.Count - 1)
            {
                string temp = from[click_index].Text;
                from[click_index].Text = from[click_index + 1].Text;
                from[click_index + 1].Text = temp;
                to[click_index].Text = to[click_index + 1].Text;
                to[click_index + 1].Text = temp;
                click_index += 1;
                change_panel_color(click_index - 1);
                change_panel_color(click_index);
            }
        }
        public void change_panel_color(int index)
        {
            System.Drawing.Color tem_color = from[index].ForeColor;
            from[index].ForeColor = from[index].BackColor;
            from[index].BackColor = tem_color;
            tem_color = to[index].ForeColor;
            to[index].ForeColor = to[index].BackColor;
            to[index].BackColor = tem_color;
        }
    }

    //TODO：size 自适应大小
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


        public UIBase(string operation, int _num, int list_num = 1, List<string> _title_text = null, List<List<string>> info = null, int _w = 420, int ui_index = -1)
        {
            //this.ShowText = false;
            //this.Text = ui_index.ToString();
            click_index = -1;
            num = _num > 2 ? _num : 2;
            h = 5 + 25 * num;
            //基础宽度200*3，20为留的间隙
            w = _w;
            this.Width = _w + 50;
            this.Height = h;
            this.list_num = list_num;

            title_text = _title_text;
            init_title(operation, list_num);

            for (int i = 0; i < list_num; i++)
            {
                List<UILabel> t0 = new List<UILabel>();
                panels.Add(t0);
                for (int j = 0; j < num - 2; j++)
                {
                    UILabel t1 = new Sunny.UI.UILabel();
                    //换成实际数据
                    if (info == null || info[i] == null)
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
            for (int j = 0; j < panels[0].Count; j++) {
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
                del_btn_list[j].Top = 5 + (j + 1) * (25);
                up_btn_list[j].Top = 5 + (j + 1) * (25);
                down_btn_list[j].Top = 5 + (j + 1) * (25);
                up_btn_list[j].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 ;
                down_btn_list[j].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 22;
                del_btn_list[j].Left = panels[panels.Count - 1][0].Left + panels[panels.Count - 1][0].Width + 2 + 44;
            }

            del_btn = new Sunny.UI.UIButton();
            del_btn.Text = "删除";
            del_btn.Height = (h - 5) / num - 5;
            del_btn.Width = (w - 20) / 6;
            del_btn.Click += new System.EventHandler(this.del_Click);
            //del_btn.Click += new System.EventHandler(this.down_panel);

            //this.Controls.Add(del_btn);
            del_btn.Top = 5 + (num - 1) * (del_btn.Height + 5);

            add_btn = new Sunny.UI.UIButton();
            add_btn.Text = "添加";
            add_btn.Height = (h - 5) / num - 5;
            add_btn.Width = w - 10 - (w - 20) / 3;
            add_btn.Click += new System.EventHandler(this.add_Click);
            //add_btn.Click += new System.EventHandler(this.up_panel);
            del_btn.Left = 13 + (w - 20) / 3 + add_btn.Width;


            this.Controls.Add(add_btn);
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            add_btn.Left = 10 + (w - 20) / 3;

            up_btn = new Sunny.UI.UIButton();
            up_btn.Text = "该行上移";
            up_btn.Height = (h - 5) / num - 5;
            up_btn.Width = (w - 20) / 6;
            up_btn.Click += new System.EventHandler(this.up_panel);
            //add_btn.Click += new System.EventHandler(this.up_panel);

            //this.Controls.Add(up_btn);
            up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            up_btn.Left = 16 + (w - 20) / 3 + del_btn.Width + add_btn.Width;

            down_btn = new Sunny.UI.UIButton();
            down_btn.Text = "该行下移";
            down_btn.Height = (h - 5) / num - 5;
            down_btn.Width = (w - 20) / 6;
            down_btn.Click += new System.EventHandler(this.down_panel);
            //add_btn.Click += new System.EventHandler(this.up_panel);

            //this.Controls.Add(down_btn);
            down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            down_btn.Left = 19 + (w - 20) / 3 + del_btn.Width + add_btn.Width + up_btn.Width;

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
        
        //TODO: 同名bug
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
            h += 25;
            this.Height = h;
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            del_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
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
            del_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (25);
            up_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (25);
            down_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (25);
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
            h += 25;
            this.Height = h;
            add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            del_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
            down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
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
            del_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (25);
            up_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (25);
            down_btn_list[del_btn_list.Count - 1].Top = 5 + (del_btn_list.Count) * (25);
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
                h -= 25;
                this.Height = h;
                add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                del_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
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

                h -= 25;
                this.Height = h;
                add_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                del_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                up_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
                down_btn.Top = 5 + (num - 1) * (add_btn.Height + 5);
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
                }
            }
            this.resize(this.Width);
        }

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

            del_btn.Width = (w - 20) / 6;
            del_btn.Left = 10 + (w - 20) / 3;

            add_btn.Width = w - 10 - (w - 20) / 3;
            add_btn.Left = 10 + (w - 20) / 3;

            up_btn.Width = (w - 20) / 6;
            up_btn.Left = 16 + (w - 20) / 3 + del_btn.Width + add_btn.Width;

            down_btn.Width = (w - 20) / 6;
            down_btn.Left = 19 + (w - 20) / 3 + del_btn.Width + add_btn.Width + up_btn.Width;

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
