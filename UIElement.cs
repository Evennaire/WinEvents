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
        AutomationElement txt = null;
        public Txt(UIElement ui) {
            txt = getTxt(ui);
        }
        ~Txt() { }

        public bool isNULL() {
            return (txt == null);
        }

        /// <summary>
        /// 获取当前可见的第一个txt窗口元素
        /// </summary>
        /// <returns></returns>
        private AutomationElement getTxt(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            //StringBuilder elementInfoCompile = new StringBuilder();
            foreach (AutomationElement window in windows) {
                if (window.Current.Name.Contains("txt")) {
                    //elementInfoCompile.Append(window.Current.Name).Append(Environment.NewLine);
                    return window;
                }
            }
            return null;
        }

        public string getInfo() {
            if (txt == null) return "NULL";
            // 记事本名称
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(txt.Current.Name).Append(Environment.NewLine);

            // 记事本内容
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document);
            var document = txt.FindFirst(TreeScope.Children, condition);


            object patternObj;
            if (document.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {
                var textPattern = (TextPattern)patternObj;
                stringBuilder.Append(textPattern.DocumentRange.GetText(-1).TrimEnd('\r')); // often there is an extra '\r' hanging off the end.
            }
            /*else if (element.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj)) {
                var valuePattern = (ValuePattern)patternObj;
                return valuePattern.Current.Value;
            } else {
                return element.Current.Name;
            }*/
            return stringBuilder.ToString();
            


        }
    }

    /// <summary>
    /// MS Edge浏览器
    /// </summary>
    class Browser {
        AutomationElement browser;

        public Browser(UIElement ui) {
            browser = getBrowser(ui);
        }

        public bool isNULL() {
            return (browser == null);
        }

        /// <summary>
        /// 获取当前网页url
        /// </summary>
        /// <returns></returns>
        public string getUrl() {
            if (browser != null) {
                //var aeHtmlDocPanel = browser.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, "Internet Explorer_Server"));
                //var htmlDocumentTitle = aeHtmlDocPanel.GetCurrentPropertyValue(AutomationElement.NameProperty).ToString();
                //return htmlDocumentTitle;
                StringBuilder elementInfoCompile = new StringBuilder();
                var document = browser.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
                if (document != null) {
                    object patternObj;
                    if (document.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj)) {
                        var valuePattern = (ValuePattern)patternObj;
                        elementInfoCompile.Append(valuePattern.Current.Value);
                        return elementInfoCompile.ToString();
                    }
                }
            }
            return "NULL";
        }

        /// <summary>
        /// 根据当前网页url获取html
        /// </summary>
        /// <returns></returns>
        public string getHtmlFromUrl() {
            var url = getUrl();
            return "NULL";
        }

        /// <summary>
        /// 直接获取当前网页html//todo
        /// </summary>
        /// <returns></returns>
        public string getHtml() {
            if (browser != null) {
                //var aeHtmlDocPanel = browser.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, "Internet Explorer_Server"));
                //var htmlDocumentTitle = aeHtmlDocPanel.GetCurrentPropertyValue(AutomationElement.NameProperty).ToString();
                //return htmlDocumentTitle;
                StringBuilder elementInfoCompile = new StringBuilder();
                var document = browser.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
                object patternObj;
                if (document.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {
                    var textPattern = (TextPattern)patternObj;
                    var children = textPattern.DocumentRange.GetChildren();
                    foreach (AutomationElement child in children) {
                        elementInfoCompile.Append(child.Current.Name).Append(Environment.NewLine);
                    }

                    
                }
                return elementInfoCompile.ToString();
            }
            return "NULL";
        }
        /// <summary>
        /// 获取当前可见的第一个浏览器窗口元素
        /// </summary>
        /// <returns></returns>
        private AutomationElement getBrowser(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            //StringBuilder elementInfoCompile = new StringBuilder();
            foreach (AutomationElement window in windows) {
                if (window.Current.Name.Contains("Edge")) {
                    //elementInfoCompile.Append(window.Current.Name).Append(Environment.NewLine);
                    return window;
                }
            }
            return null;
        }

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
        /// 获取当前可见txt的控件信息
        /// </summary>
        /// <returns></returns>
        public string getTxtInfo() {
            Txt txt = new Txt(this);
            if (txt.isNULL()) {
                return "No txt found!";
            } else {
                return txt.getInfo();
            }
        }

        public string getBrowserInfo() {
            Browser browser = new Browser(this);
            if (browser.isNULL()) {
                return "No browser found!";
            } else {
                return browser.getUrl();
            }
        }

        /// <summary>
        /// 获取桌面上所有可见窗口（可能会包含某些不可见窗口）
        /// </summary>
        /// <returns></returns>
        public List<AutomationElement> getVisibleWindowElements() {
            /// 找到所有可见窗口
            var desktop = AutomationElement.RootElement;
            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window)
                );
            var elementCollection = desktop.FindAll(TreeScope.Children, condition);

            /// 过滤已经最小化的窗口
            var windows = new List<AutomationElement>();
            foreach (AutomationElement window in elementCollection) {
                object patternObj;
                if (window.TryGetCurrentPattern(WindowPattern.Pattern, out patternObj)) {
                    var windowPattern = (WindowPattern)patternObj;
                    if (windowPattern.Current.WindowVisualState != WindowVisualState.Minimized)
                        windows.Add(window);
                }
            }
            return windows;
        }









        /// ======================== 下面的都不用看


        /// <summary>
        ///  example: 按照多个条件查找
        /// </summary>
        AutomationElementCollection FindByMultipleConditions(AutomationElement elementWindowElement) {
            if (elementWindowElement == null) {
                throw new ArgumentException();
            }
            Condition conditions = new AndCondition(
              new PropertyCondition(AutomationElement.IsEnabledProperty, true),
              new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window)
              );

            // Find all children that match the specified conditions.
            AutomationElementCollection elementCollection = elementWindowElement.FindAll(TreeScope.Children, conditions);
            return elementCollection;
        }


        /// example: 遍历界面（禁用）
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
