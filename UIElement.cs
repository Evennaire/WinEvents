using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Windows.Automation;
using System.Windows.Forms;

namespace WinEvents
{

    class Txt {
        public Txt() {
        }
        ~Txt() { }

        public string getText() {
            return "NULL";
        }
    }

    class Browser {

    }

    class UIElement
    {
        /// <summary>
        /// 得到元素的内容（Text或Value）
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public string getText(AutomationElement element) {
            object patternObj;
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {
                var textPattern = (TextPattern)patternObj;
                return textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
            } else if (element.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj)) {
                var valuePattern = (ValuePattern)patternObj;
                return valuePattern.Current.Value;
            } else {
                return element.Current.Name;
            }
        }

        /// <summary>
        /// 获取当前鼠标位置的元素
        /// </summary>
        public AutomationElement getElementFromCursor() {
            System.Windows.Point point = new System.Windows.Point(Cursor.Position.X, Cursor.Position.Y);
            AutomationElement element = AutomationElement.FromPoint(point);
            return element;
        }

        /// <summary>
        /// 获取当前鼠标位置的元素的内容
        /// </summary>
        /// <returns></returns>
        public string getTextFromCursor() {
            AutomationElement element = getElementFromCursor();
            return getText(element);
        }



        /// <summary>
        /// 查找界面上的元素？
        /// </summary>
        /// <returns></returns>
        public AutomationElement getWord() {
            var desktop = AutomationElement.RootElement;
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window); // 定义我们的查找条件，名字是test
            var window = desktop.FindFirst(TreeScope.Children, condition); // 在桌面的子控件中查找第一个符合条件的窗体。
            return window;
        }









        /// <summary>
        ///  按照多个条件查找
        /// </summary>
        AutomationElementCollection FindByMultipleConditions(AutomationElement elementWindowElement) {
            if (elementWindowElement == null) {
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


        /// 遍历界面（禁用）
        public string getAllText(AutomationElement rootElement) {
            StringBuilder elementInfoCompile = new StringBuilder();

            AutomationElement elementNode = rootElement;
            elementInfoCompile.Append(getText(elementNode));
            elementInfoCompile.Append(" (")
                .Append(elementNode.Current.Name)
                .Append(" - \n")
                .Append(elementNode.Current.ControlType)
                .Append(" - \n")
                .Append(elementNode.Current.ItemType)
                .Append(" - \n")
                .Append(elementNode.Current.FrameworkId)
                .Append(" - \n")
                .Append(elementNode.Current.AutomationId)
                //.Append(" - ")
                //.Append(autoIdName)
                .Append(")\n");
            FindTreeViewDescendants(rootElement, 0, elementInfoCompile);
            return elementInfoCompile.ToString();
        }

        private void FindTreeViewDescendants(AutomationElement targetTreeViewElement, int treeviewIndex, StringBuilder elementInfoCompile) {
            if (targetTreeViewElement == null)
                return;

            AutomationElement elementNode = TreeWalker.ControlViewWalker.GetFirstChild(targetTreeViewElement);

            while (elementNode != null) {
                //Label elementInfo = new Label();
                //elementInfo.Margin = new Thickness(0);
                //clientTreeViews[treeviewIndex].Children.Add(elementInfo);

                // Compile information about the control.
                
                
                string controlName = (elementNode.Current.Name == "") ? "Unnamed control" : elementNode.Current.Name;
                //string autoIdName = (elementNode.Current.AutomationId == "") ? "No AutomationID" : elementNode.Current.AutomationId;
                elementInfoCompile.Append(getText(elementNode));
                elementInfoCompile.Append(" (")
                    .Append(elementNode.Current.Name)
                    .Append(" - \n")
                    .Append(elementNode.Current.ControlType)
                    .Append(" - \n")
                    .Append(elementNode.Current.ItemType)
                    .Append(" - \n")
                    .Append(elementNode.Current.FrameworkId)
                    .Append(" - \n")
                    .Append(elementNode.Current.AutomationId)
                    //.Append(" - ")
                    //.Append(autoIdName)
                    .Append(")\n");

                // Iterate to next element.
                // elementNode - Current element.
                // treeviewIndex - Index of parent TreeView.
                FindTreeViewDescendants(elementNode, treeviewIndex, elementInfoCompile);
                elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);
            }
        }
    }
}
