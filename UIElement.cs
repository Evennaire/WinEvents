using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using System.Windows.Automation;
using System.Windows.Forms;
using System.Windows.Automation.Text;

namespace WinEvents
{

    class Txt {
        AutomationElement txt = null;
        public Txt(AutomationElement _txt = null) {
            txt = _txt;
        }

        /// <summary>
        /// 获取当前可见的第一个txt窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getTxt(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows) {
                if (window.Current.Name.Contains("txt")) {
                    txt = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL() {
            return (txt == null);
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

    class Excel
    {
        AutomationElement excel = null;
        public Excel(AutomationElement _excel = null)
        {
            excel = _excel;
        }

        /// <summary>
        /// 获取当前可见的第一个excel窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getExcel(UIElement ui)
        {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows)
            {
                if (window.Current.Name.Contains("xlsx"))
                {
                    excel = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL()
        {
            return (excel == null);
        }


        public string getInfo()
        {
            if (excel == null) return "NULL";
            // excel名称
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(excel.Current.Name).Append(Environment.NewLine);
            // excel内容
            var condition1 = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem);
            var condition2 = new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty,true); 
            Condition conditions = new AndCondition(condition1,condition2);
            var grid_data = excel.FindAll(TreeScope.Descendants, conditions);  //grid_data 包含了拿到的所有表格内容
            object patternObj;
            if(grid_data != null) { 
                //展示可以拿到全部grid的行列、内容
                foreach(AutomationElement data_1grid in grid_data)
                {
                    string autoid = data_1grid.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string;
                    stringBuilder.Append(autoid).Append(":");
                    if (data_1grid.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                    {  
                        var valuePattern = (ValuePattern)patternObj;
                        stringBuilder.Append(valuePattern.Current.Value).Append("\r\n"); // often there is an extra '\r' hanging off the end.
                    }
                }
            }          
            return stringBuilder.ToString();
        }
    }

    
    class Word
    {
        AutomationElement word = null;
        public Word(AutomationElement _word = null)
        {
            word = _word;
        }

        /// <summary>
        /// 获取当前可见的第一个word窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getWord(UIElement ui)
        {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows)
            {
                if (window.Current.Name.Contains("docx"))
                {
                    word = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL()
        {
            return (word == null);
        }

        private string GetFontNameAttribute(AutomationElement targetTextElement)
        {
            string fontname="";
            TextPattern textPattern = targetTextElement.GetCurrentPattern(TextPattern.Pattern) as TextPattern;
            if (textPattern == null){
                fontname="Target control doesn't support TextPattern.";
                return fontname;
            }
            TextPatternRange[] textRanges;
            if (textPattern.SupportedTextSelection == SupportedTextSelection.None){
                fontname="Target control doesn't support TextPattern.";
                return fontname;
            }
            else
            {
                textRanges = textPattern.GetSelection();
            }

            foreach (TextPatternRange textRange in textRanges)
            {
                Object textAttribute =textRange.GetAttributeValue(TextPattern.FontNameAttribute);
                if (textAttribute == TextPattern.MixedAttributeValue)
                {
                    // Returns MixedAttributeValue if the value of the
                    // specified attribute varies over the text range.
                    fontname+="Mixed fonts.";
                }
                else if (textAttribute == AutomationElement.NotSupported)
                {
                    fontname+="FontNameAttribute not supported by provider.";
                }
                else
                {
                    fontname+=textAttribute.ToString();
                }
                fontname+="\n";
            }
            return fontname;
        }
        public string getInfo()
        {
            if (word == null) return "NULL";
            // word名称
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(word.Current.Name).Append(Environment.NewLine);
            // word内容
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Custom);
            var pages = word.FindAll(TreeScope.Descendants, condition);  //grid_data 包含了拿到的所有表格内容
            object patternObj;
            if(pages != null) { 
                foreach(AutomationElement page in pages)
                {
                    //Text
                    string page_num = page.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                    stringBuilder.Append(page_num).Append(":").Append("\r\n");
                    if (page.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
                    {  
                        var textPattern = (TextPattern)patternObj;
                        stringBuilder.Append(textPattern.DocumentRange.GetText(-1).TrimEnd('\r')).Append("\r\n");
                    }
                    //字体样式
                    stringBuilder.Append("字体：").Append(GetFontNameAttribute(page)).Append("\r\n");
                }
            }          
            return stringBuilder.ToString();
        }
    }

    class Ppt
    {
        AutomationElement ppt = null;
        public Ppt(AutomationElement _ppt = null)
        {
            ppt = _ppt;
        }

        /// <summary>
        /// 获取当前可见的第一个ppt窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getPpt(UIElement ui)
        {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows)
            {
                if (window.Current.Name.Contains("pptx"))
                {
                    ppt = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL()
        {
            return (ppt == null);
        }

        private string GetFontNameAttribute(AutomationElement targetTextElement)
        {
            string fontname="";
            TextPattern textPattern = targetTextElement.GetCurrentPattern(TextPattern.Pattern) as TextPattern;
            if (textPattern == null){
                fontname="Target control doesn't support TextPattern.";
                return fontname;
            }
            TextPatternRange[] textRanges;
            if (textPattern.SupportedTextSelection == SupportedTextSelection.None){
                fontname="Target control doesn't support TextPattern.";
                return fontname;
            }
            else
            {
                textRanges = textPattern.GetSelection();
            }

            foreach (TextPatternRange textRange in textRanges)
            {
                Object textAttribute =textRange.GetAttributeValue(TextPattern.FontNameAttribute);
                if (textAttribute == TextPattern.MixedAttributeValue)
                {
                    // Returns MixedAttributeValue if the value of the
                    // specified attribute varies over the text range.
                    fontname+="Mixed fonts.";
                }
                else if (textAttribute == AutomationElement.NotSupported)
                {
                    fontname+="FontNameAttribute not supported by provider.";
                }
                else
                {
                    fontname+=textAttribute.ToString();
                }
                fontname+="\n";
            }
            return fontname;
        }
        public string getInfo()
        {
            if (ppt == null) return "NULL";
            // ppt名称
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(ppt.Current.Name).Append(Environment.NewLine);
            // ppt内容
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Custom);
            var pages = ppt.FindAll(TreeScope.Descendants, condition);  //grid_data 包含了拿到的所有表格内容
            object patternObj;
            
            return stringBuilder.ToString();
        }
    }
    /// <summary>
    /// MS Edge浏览器
    /// </summary>
    class Browser {
        AutomationElement browser;

        public Browser(AutomationElement _browser = null) {
            browser = _browser;
        }

        /// <summary>
        /// 获取当前可见的第一个浏览器窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getBrowser(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows) {
                if (window.Current.Name.Contains("Edge")) {
                    browser = window;
                    return true;
                }
            }
            return false;
        }
        public bool isNULL() {
            return (browser == null);
        }


        /// <summary>
        /// 根据edge层级结构拿到当前网页的Document元素
        /// </summary>
        /// <returns></returns>
        private AutomationElement getDocument() {
            var document = TreeWalker.ControlViewWalker.GetFirstChild(browser);
            document = TreeWalker.ControlViewWalker.GetNextSibling(document);
            document = TreeWalker.ControlViewWalker.GetFirstChild(document);
            document = TreeWalker.ControlViewWalker.GetFirstChild(document);
            document = TreeWalker.ControlViewWalker.GetFirstChild(document);
            document = TreeWalker.ControlViewWalker.GetNextSibling(document);
            document = TreeWalker.ControlViewWalker.GetFirstChild(document);
            document = TreeWalker.ControlViewWalker.GetNextSibling(document);
            document = TreeWalker.ControlViewWalker.GetFirstChild(document);
            document = TreeWalker.ControlViewWalker.GetFirstChild(document);
            document = TreeWalker.ControlViewWalker.GetFirstChild(document);
            //var document = browser.FindFirst(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
            return document;
        }

        /// <summary>
        /// 获取当前网页url
        /// </summary>
        /// <returns></returns>
        public string getUrl() {
            if (browser != null) {
                StringBuilder elementInfoCompile = new StringBuilder();
                /// 拿到网页document元素
                var document = getDocument();
                /// Document的Value就是网址
                if (document != null) {
                    object patternObj;
                    if (document.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj)) {
                        var valuePattern = (ValuePattern)patternObj;
                        elementInfoCompile.Append(valuePattern.Current.Value).Append(Environment.NewLine);
                        return elementInfoCompile.ToString();
                    }
                }
            }
            return "NULL";
        }


        /// <summary>
        /// 根据当前网页url获取html //todo
        /// </summary>
        /// <returns></returns>
        public string getHtmlFromUrl() {
            var url = getUrl();
            /// todo: get html
            return "NULL";
        }

        /// <summary>
        /// 直接获取当前网页html //todo
        /// </summary>
        /// <returns></returns>
        public string getHtml() {
            if (browser != null) {
                /// todo
                /// 
                //var aeHtmlDocPanel = browser.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ClassNameProperty, "Internet Explorer_Server"));
                //var htmlDocumentTitle = aeHtmlDocPanel.GetCurrentPropertyValue(AutomationElement.NameProperty).ToString();
                //return htmlDocumentTitle;

            }
            return "NULL";
        }


        /// <summary>
        /// ui automation直接获取当前网页结构 //todo
        /// </summary>
        /// <returns></returns>
        public string getElements() {
            if (browser != null) {
                StringBuilder elementInfoCompile = new StringBuilder();
                var document = getDocument();
                /// todo
                /// 问题：响应速度慢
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
        public string getExcel(AutomationElement element)
        {
            object patternObj;
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
            {
                var textPattern = (TextPattern)patternObj;
                return textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
            }
            else if (element.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
            {
                var valuePattern = (ValuePattern)patternObj;
                return valuePattern.Current.Value;
            }
            else
            {
                return element.Current.Name;
            }
        }
        public string getWord(AutomationElement element)
        {
            object patternObj;
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
            {
                var textPattern = (TextPattern)patternObj;
                return textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
            }
            else if (element.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
            {
                var valuePattern = (ValuePattern)patternObj;
                return valuePattern.Current.Value;
            }
            else
            {
                return element.Current.Name;
            }
        }

        public string getPpt(AutomationElement element)
        {
            object patternObj;
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
            {
                var textPattern = (TextPattern)patternObj;
                return textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
            }
            else if (element.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
            {
                var valuePattern = (ValuePattern)patternObj;
                return valuePattern.Current.Value;
            }
            else
            {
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
            Txt txt = new Txt();
            if (txt.getTxt(this)) {
                return txt.getInfo();
            } else {
                return "No txt found!";
            }
        }
        public string getExcelInfo()
        {
            Excel excel = new Excel();
            if (excel.getExcel(this))
            {
                return excel.getInfo();
            }
            else
            {
                return "No excel found!";
            }
        }
        public string getWordInfo()
        {
            Word word = new Word();
            if (word.getWord(this))
            {
                return word.getInfo();
            }
            else
            {
                return "No word found!";
            }
        }

        public string getPptInfo()
        {
            Ppt ppt = new Ppt();
            if (ppt.getPpt(this))
            {
                return ppt.getInfo();
            }
            else
            {
                return "No ppt found!";
            }
        }

        /// <summary>
        /// 获取当前可见浏览器的控件信息
        /// </summary>
        /// <returns></returns>
        public string getBrowserInfo() {
            Browser browser = new Browser();
            if (browser.getBrowser(this)) {
                return browser.getElements();
            } else {
                return "No browser found!";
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









        /// xxxxxxxxxxxxxxxxxxxxxxxxxxxxxx 下面的不用看
        /// 

        /// <summary>
        /// 获取当前鼠标点击的窗口信息 //todo
        /// </summary>
        /// <returns></returns>
        public string getWindowInfoFromCursor() {
            //AutomationElement element = getElementFromCursor();
            var desktop = AutomationElement.RootElement;
            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.HasKeyboardFocusProperty, true),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window)
                );
            var window = desktop.FindFirst(TreeScope.Children, condition);
            if (window == null) return "NULL";
            if (window.Current.Name.Contains("txt")) {
                var txt = new Txt(window);
                return txt.getInfo();
            } else if (window.Current.Name.Contains("edge")) {
                var browser = new Browser(window);
                return browser.getElements();
            }
            else if (window.Current.Name.Contains("xlsx"))
            {
                var excel = new Excel(window);
                return excel.getInfo();
            }
            else if (window.Current.Name.Contains("docx"))
            {
                var word = new Word(window);
                return word.getInfo();
            }
            else if (window.Current.Name.Contains("pptx"))
            {
                var ppt = new Ppt(window);
                return ppt.getInfo();
            }
            return getText(window);
        }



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
