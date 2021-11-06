using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Windows.Automation;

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

        public AutomationElement getWord() {
            var desktop = AutomationElement.RootElement;
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window); // 定义我们的查找条件，名字是test
            var window = desktop.FindFirst(TreeScope.Children, condition); // 在桌面的子控件中查找第一个符合条件的窗体。
            return window;
        }

        
        public string getTextFromCursor(AutomationElement element) {
            return getText(element);
            return "NULL";
        }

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

                

                /*
                // Test for the control patterns of interest for this sample.
                object objPattern;
                ExpandCollapsePattern expcolPattern;
                if (true == elementNode.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out objPattern)) {
                    expcolPattern = objPattern as ExpandCollapsePattern;
                    if (expcolPattern.Current.ExpandCollapseState != ExpandCollapseState.LeafNode) {
                        Button expcolButton = new Button();
                        expcolButton.Margin = new Thickness(0, 0, 0, 5);
                        expcolButton.Height = 20;
                        expcolButton.Width = 100;
                        expcolButton.Content = "ExpandCollapse";
                        expcolButton.Tag = expcolPattern;
                        expcolButton.Click +=
                            new RoutedEventHandler(ExpandCollapse_Click);
                        clientTreeViews[treeviewIndex].Children.Add(expcolButton);
                    }
                }
                TogglePattern togPattern;
                if (true == elementNode.TryGetCurrentPattern(TogglePattern.Pattern, out objPattern)) {
                    togPattern = objPattern as TogglePattern;
                    Button togButton = new Button();
                    togButton.Margin = new Thickness(0, 0, 0, 5);
                    togButton.Height = 20;
                    togButton.Width = 100;
                    togButton.Content = "Toggle";
                    togButton.Tag = togPattern;
                    togButton.Click += new RoutedEventHandler(Toggle_Click);
                    clientTreeViews[treeviewIndex].Children.Add(togButton);
                }
                InvokePattern invPattern;
                if (true == elementNode.TryGetCurrentPattern(InvokePattern.Pattern, out objPattern)) {
                    invPattern = objPattern as InvokePattern;
                    Button invButton = new Button();
                    invButton.Margin = new Thickness(0);
                    invButton.Height = 20;
                    invButton.Width = 100;
                    invButton.Content = "Invoke";
                    invButton.Tag = invPattern;
                    invButton.Click += new RoutedEventHandler(Invoke_Click);
                    clientTreeViews[treeviewIndex].Children.Add(invButton);
                }
                // Display compiled information about the control.
                elementInfo.Content = elementInfoCompile;
                Separator sep = new Separator();
                clientTreeViews[treeviewIndex].Children.Add(sep);
                */

                // Iterate to next element.
                // elementNode - Current element.
                // treeviewIndex - Index of parent TreeView.
                FindTreeViewDescendants(elementNode, treeviewIndex, elementInfoCompile);
                elementNode = TreeWalker.ControlViewWalker.GetNextSibling(elementNode);
            }
        }
    }
}
