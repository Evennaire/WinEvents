using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.Windows.Automation;

namespace WinEvents
{
    public partial class Form1 : Form
    {
        GlobalHook hook = null;
        UIElement ui = null;

        public Form1()
        {
            InitializeComponent();
        }


        private void Form1_Load(object sender, EventArgs e)
        {
            btnInstallHook.Enabled = true;
            btnUnInstall.Enabled = false;
            // 初始化钩子对象
            if (hook == null)
            {
                hook = new GlobalHook();
                hook.KeyDown += new KeyEventHandler(hook_KeyDown);
                hook.KeyPress += new KeyPressEventHandler(hook_KeyPress);
                hook.KeyUp += new KeyEventHandler(hook_KeyUp);
                hook.OnMouseActivity += new MouseEventHandler(hook_OnMouseActivity);
            }
            if (ui == null) {
                ui = new UIElement();
            }
        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (btnUnInstall.Enabled == true)
            {
                hook.Stop();
            }
        }

        private void btnInstallHook_Click(object sender, EventArgs e)
        {
            if (btnInstallHook.Enabled == true)
            {
                bool r = hook.Start();
                if (r)
                {
                    btnInstallHook.Enabled = false;
                    btnUnInstall.Enabled = true;
                    MessageBox.Show("安装钩子成功!");
                }
                else
                {
                    MessageBox.Show("安装钩子失败!");
                }
            }
        }
        private void btnUnInstall_Click(object sender, EventArgs e)
        {
            if (btnUnInstall.Enabled == true)
            {
                hook.Stop();
                btnUnInstall.Enabled = false;
                btnInstallHook.Enabled = true;
                MessageBox.Show("卸载钩子成功!");
            }
        }

        /// <summary>
        /// Finds all enabled buttons in the specified window element.
        /// </summary>
        /// <param name="elementWindowElement">An application or dialog window.</param>
        /// <returns>A collection of elements that meet the conditions.</returns>
        AutomationElementCollection FindByMultipleConditions(AutomationElement elementWindowElement)
        {
            if (elementWindowElement == null)
            {
                throw new ArgumentException();
            }
            Condition conditions = new AndCondition(
              new PropertyCondition(AutomationElement.IsEnabledProperty, true),
              new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)
              );

            // Find all children that match the specified conditions.
            AutomationElementCollection elementCollection = elementWindowElement.FindAll(TreeScope.Children, conditions);
            return elementCollection;
        }

        /// <summary>
        /// 鼠标移动事件
        /// </summary>
        void hook_OnMouseActivity(object sender, MouseEventArgs e)
        {
            //if (e.Clicks == 2) 
            state.Text = "BUTTON:" + e.Button + " Clicks:" + e.Clicks + " X:" + e.X + " Y:" + e.Y;
            if (e.Button == MouseButtons.Left & e.Clicks == 1)
            {
                try
                {
                    //AutomationElement element = AutomationElement.FocusedElement; //RootElement
                    //AutomationElementCollection aec = FindByMultipleConditions(element);

                    //AutomationElement element = AutomationElement.ElementFromPoint(ctypes.wintypes.POINT(x, y))
                    //this.element.Text = ui.getTextFromCursor(AutomationElement.FocusedElement);
                    this.element.Text = ui.getText(ui.getWord());//ui.getAllText(AutomationElement.FocusedElement);
                    //record.AppendText(element.Current.Name);
                    //record.AppendText(Environment.NewLine);
                } catch { }

            }
        }
        /// <summary>
        /// 键盘抬起
        /// </summary>
        void hook_KeyUp(object sender, KeyEventArgs e)
        {
            state.Text = "键盘抬起, " + e.KeyData.ToString() + " 键码:" + e.KeyValue;
        }
        /// <summary>
        /// 键盘输入
        /// </summary>
        void hook_KeyPress(object sender, KeyPressEventArgs e)
        { }
        /// <summary>
        /// 键盘按下
        /// </summary>
        void hook_KeyDown(object sender, KeyEventArgs e)
        {
            state.Text = "键盘按下, " + e.KeyData.ToString() + " 键码:" + e.KeyValue;
        }

        private void traverse_button_Click(object sender, EventArgs e) {
            this.element.Text = ui.getAllText(AutomationElement.RootElement);
        }
    }
}
