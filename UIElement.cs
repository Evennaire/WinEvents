using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;
using System.Threading;


using System.Windows.Automation;
using System.Windows.Forms;
using System.Windows.Automation.Text;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Runtime.InteropServices;


namespace WinEvents
{

    class Txt
    {
        AutomationElement txt = null;
        public Txt(AutomationElement _txt = null)
        {
            txt = _txt;
        }

        /// <summary>
        /// 获取当前可见的第一个txt窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getTxt(UIElement ui)
        {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows)
            {
                if (window.Current.Name.Contains("txt"))
                {
                    txt = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL()
        {
            return (txt == null);
        }


        public JObject getInfo()
        {
            if (txt == null) return null;
            JObject o = new JObject();
            o.Add("type", "txt");
            // 记事本名称
            o.Add("name", txt.Current.Name);


            // 记事本内容
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document);
            var document = txt.FindFirst(TreeScope.Children, condition);

            object patternObj;
            if (document.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
            {
                var textPattern = (TextPattern)patternObj;
                o.Add("content", textPattern.DocumentRange.GetText(-1).TrimEnd('\r'));
                o.Add("selected", textPattern.GetSelection()[0].GetText(-1).TrimEnd('\r'));
            }


            JArray elements = new JArray();
            o.Add("elements", elements);
            return o;
        }
    }


    /// <summary>
    /// 本地文件夹File Explorer
    /// </summary>
    class FileExplorer
    {
        AutomationElement fileExplorer = null;
        public FileExplorer(AutomationElement _fileExplorer = null)
        {
            fileExplorer = _fileExplorer;
        }

        /// <summary>
        /// 获取当前可见的第一个本地文件夹窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getFileExplorer(UIElement ui)
        {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows)
            {
                Process p = Process.GetProcessById(window.Current.ProcessId);
                if (p.ProcessName.Contains("explorer"))
                {
                    fileExplorer = window;
                    return true;
                }
            }
            return false;
        }


        public bool isNULL()
        {
            return (fileExplorer == null);
        }


        public JObject getInfo()
        {
            if (fileExplorer == null) return null;
            JObject o = new JObject();
            o.Add("type", "file_explorer");
            // 当前文件夹名
            o.Add("name", fileExplorer.Current.Name);
            // 当前文件夹路径
            string path = "null";
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ProgressBar);
            var progressBar = fileExplorer.FindFirst(TreeScope.Descendants, condition);
            if (progressBar != null)
            {
                condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Pane);
                var pane = progressBar.FindFirst(TreeScope.Children, condition);
                if (pane != null)
                {
                    condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ToolBar);
                    var toolBar = pane.FindFirst(TreeScope.Children, condition);
                    if (toolBar != null)
                    {
                        path = toolBar.Current.Name;
                        path = path.Split(new char[] { ' ' })[1];
                    }
                }
            }
            o.Add("path", path);

            // 当前文件
            JArray files = new JArray();
            condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List);
            var filelist = fileExplorer.FindFirst(TreeScope.Descendants, condition);
            if (filelist != null)
            {
                condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem);
                AutomationElementCollection children = filelist.FindAll(TreeScope.Children, condition);
                foreach (AutomationElement listitem in children)
                {
                    JObject item = new JObject();
                    //item.Add("name", listitem.Current.Name);
                    condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit);
                    AutomationElementCollection info = listitem.FindAll(TreeScope.Children, condition);
                    foreach (AutomationElement infoitem in info)
                    {
                        object patternObj;
                        if (infoitem.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                        {
                            var valuePattern = (ValuePattern)patternObj;
                            item.Add(infoitem.Current.Name, valuePattern.Current.Value);
                        }
                    }
                    files.Add(item);
                }
            }


            o.Add("files", files);
            return o;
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

        public JObject getInfo()
        {
            if (excel == null) return null;
            JObject o = new JObject();
            o.Add("type", "excel");
            // excel名称
            o.Add("name", excel.Current.Name);
            // excel内容
            var condition1 = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem);
            var condition2 = new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty,true);
            Condition conditions = new AndCondition(condition1,condition2);
            //var grid_data = excel.FindAll(TreeScope.Descendants, conditions);  //grid_data 包含了拿到的所有表格内容
            object patternObj;
            JArray grid_o = new JArray();

            //添加所有非空的格子信息 
            /*if(grid_data != null) {
                 
                foreach(AutomationElement data_1grid in grid_data)
                {
                    JObject grid_single = new JObject();

                    if (data_1grid.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                    {  
                         var valuePattern = (ValuePattern)patternObj;
                        if(valuePattern.Current.Value!="")
                        {
                            try { 
                                 string autoid = data_1grid.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string;
                                grid_single.Add("pos",autoid);
                                grid_single.Add("value",valuePattern.Current.Value);
                                grid_o.Add(grid_single);
                            }
                            catch { }
                           
                        }
                    }                    
                }
            }*/
            o.Add("grids", grid_o);
            //
            JArray parent = new JArray();
            //添加选中的格子信息
            JObject select_o = new JObject();
            var condition_select = new PropertyCondition(AutomationElement.HasKeyboardFocusProperty, true);
            Condition condition_selectgrid = new AndCondition(conditions, condition_select);
            var grid_select = excel.FindFirst(TreeScope.Descendants, condition_selectgrid);
            if (grid_select != null)
            {
                if (grid_select.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                {
                    var valuePattern = (ValuePattern)patternObj;
                    JObject parent_first = new JObject();
                    try
                    {
                        string autoid = grid_select.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string;
                        select_o.Add("pos", autoid);
                        parent_first.Add("autoid", autoid);

                    }
                    catch
                    {
                        select_o.Add("pos", "notfound");
                        parent_first.Add("autoid", "notfound");
                    }
                    try
                    {
                        select_o.Add("value", valuePattern.Current.Value);
                    }
                    catch
                    {
                        select_o.Add("value", "notfound");
                    }
                    try
                    {
                        string name = grid_select.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                        string classname = grid_select.GetCurrentPropertyValue(AutomationElement.ClassNameProperty) as string;
                         parent_first.Add("name", name);
                         parent_first.Add("classname", classname);
                    }
                    catch
                    {
                         parent_first.Add("name","notfound");
                         parent_first.Add("classname", "notfound");
                    }
                    parent.Add(parent_first);
                    //回溯祖先信息
                    try
                    {
                        AutomationElement cur = grid_select;
                        AutomationElement parent_cur;
                        while (true)
                        {
                            if (cur == AutomationElement.RootElement) break;
                            TreeWalker walker = TreeWalker.ControlViewWalker;
                            parent_cur = walker.GetParent(cur);
                            if (parent_cur == null) break; // todo?
                            string autoid_parent = parent_cur.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string;
                            string name_parent = parent_cur.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                            string class_parent = parent_cur.GetCurrentPropertyValue(AutomationElement.ClassNameProperty) as string;
                            JObject par = new JObject();
                            par.Add("autoid", autoid_parent);
                            par.Add("name",name_parent);
                            par.Add("classname",class_parent);
                            parent.Add(par);
                            cur = parent_cur;
                        }

                    }
                    catch
                    {
                        JObject par = new JObject();
                        par.Add("autoid", "error");
                        par.Add("name", "error");
                        parent.Add(par);
                    }
                }
            }

            o.Add("selected", select_o);
            o.Add("element", parent);
            JArray elements = new JArray();
            o.Add("elements", elements);
            return o;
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
            string fontname = "";
            TextPattern textPattern = targetTextElement.GetCurrentPattern(TextPattern.Pattern) as TextPattern;
            if (textPattern == null)
            {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            }
            TextPatternRange[] textRanges;
            if (textPattern.SupportedTextSelection == SupportedTextSelection.None)
            {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            }
            else
            {
                textRanges = textPattern.GetSelection();
            }

            foreach (TextPatternRange textRange in textRanges)
            {
                Object textAttribute = textRange.GetAttributeValue(TextPattern.FontNameAttribute);
                if (textAttribute == TextPattern.MixedAttributeValue)
                {
                    // Returns MixedAttributeValue if the value of the
                    // specified attribute varies over the text range.
                    fontname += "Mixed fonts.";
                }
                else if (textAttribute == AutomationElement.NotSupported)
                {
                    fontname += "FontNameAttribute not supported by provider.";
                }
                else
                {
                    fontname += textAttribute.ToString();
                }
                fontname += "\n";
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
            if (pages != null)
            {
                foreach (AutomationElement page in pages)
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
            string fontname = "";
            TextPattern textPattern = targetTextElement.GetCurrentPattern(TextPattern.Pattern) as TextPattern;
            if (textPattern == null)
            {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            }
            TextPatternRange[] textRanges;
            if (textPattern.SupportedTextSelection == SupportedTextSelection.None)
            {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            }
            else
            {
                textRanges = textPattern.GetSelection();
            }

            foreach (TextPatternRange textRange in textRanges)
            {
                Object textAttribute = textRange.GetAttributeValue(TextPattern.FontNameAttribute);
                if (textAttribute == TextPattern.MixedAttributeValue)
                {
                    // Returns MixedAttributeValue if the value of the
                    // specified attribute varies over the text range.
                    fontname += "Mixed fonts.";
                }
                else if (textAttribute == AutomationElement.NotSupported)
                {
                    fontname += "FontNameAttribute not supported by provider.";
                }
                else
                {
                    fontname += textAttribute.ToString();
                }
                fontname += "\n";
            }
            return fontname;
        }
        public string getInfo()
        {
            if (ppt == null) return "NULL";
            // ppt名称
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(ppt.Current.Name).Append(Environment.NewLine);
            // ppt内容  //todo

            return stringBuilder.ToString();
        }
    }
    /// <summary>
    /// MS Edge浏览器
    /// </summary>
    class Browser
    {
        AutomationElement browser;

        public Browser(AutomationElement _browser = null)
        {
            browser = _browser;
        }

        /// <summary>
        /// 获取当前可见的第一个浏览器窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getBrowser(UIElement ui)
        {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows)
            {
                if (window.Current.Name.Contains("Edge"))
                {
                    browser = window;
                    return true;
                }
            }
            return false;
        }
        public bool isNULL()
        {
            return (browser == null);
        }


        /// <summary>
        /// 根据edge层级结构拿到当前网页的Document元素
        /// </summary>
        /// <returns></returns>
        private AutomationElement getDocument()
        {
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
        public string getUrl()
        {
            if (browser != null)
            {
                StringBuilder elementInfoCompile = new StringBuilder();
                /// 拿到网页document元素
                var document = getDocument();
                /// Document的Value就是网址
                if (document != null)
                {
                    object patternObj;
                    if (document.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                    {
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
        public string getHtmlFromUrl()
        {
            var url = getUrl();
            /// todo: get html
            return "NULL";
        }

        /// <summary>
        /// 直接获取当前网页html //todo
        /// </summary>
        /// <returns></returns>
        public string getHtml()
        {
            if (browser != null)
            {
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
        public JObject getElements()
        {
            if (browser != null)
            {
                var document = getDocument();
                if (document != null)
                {
                    // todo:超链接和文本有重复
                    // todo:层级结构
                    StringBuilder elementInfoCompile = new StringBuilder();
                    JObject o = new JObject();
                    o.Add("type", "edge");

                    JArray elements = new JArray();

                    // 搜索页面中的元素
                    var condition = new OrCondition(
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink),
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text),
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem)
                        );
                    var elementCollection = document.FindAll(TreeScope.Descendants, condition);
                    // 对每个元素
                    foreach (AutomationElement ele in elementCollection)
                    {
                        JObject element = new JObject();
                        element.Add("name", ele.Current.Name);
                        JArray position = new JArray();
                        position.Add(ele.Current.BoundingRectangle.X);
                        position.Add(ele.Current.BoundingRectangle.Y);
                        position.Add(ele.Current.BoundingRectangle.Width);
                        position.Add(ele.Current.BoundingRectangle.Height);
                        element.Add("position", position);
                        elements.Add(element);
                        /*
                        elementInfoCompile.Append(ele.Current.Name)
                                          //.Append(ele.Current.ControlType.LocalizedControlType)
                                          .Append(" ++++ ")
                                          .Append(ele.Current.NativeWindowHandle)
                                          .Append(" ++++ ")
                                          .Append(ele.Current.BoundingRectangle.X+","+ele.Current.BoundingRectangle.Y+"," + ele.Current.BoundingRectangle.Width+ "," + ele.Current.BoundingRectangle.Height)
                                          .Append(Environment.NewLine);
                        */
                    }
                    o.Add("elements", elements);
                    return o;

                    /*
                    /// todo
                    /// 问题：响应速度慢
                    object patternObj;
                    if (document.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {
                        var textPattern = (TextPattern)patternObj;
                        var children = textPattern.DocumentRange.GetChildren();
                        elementInfoCompile.Append(children.Length.ToString()).Append(Environment.NewLine);
                        foreach (AutomationElement child in children) {
                            //if (child.Current.IsContentElement)
                            //elementInfoCompile.Append("one child").Append(Environment.NewLine);
                            object patternObj_;
                            if (child.TryGetCurrentPattern(TextPattern.Pattern, out patternObj_)) {
                                var textPattern_ = (TextPattern)patternObj_;
                                elementInfoCompile.Append("text: ").Append(textPattern_.DocumentRange.GetText(-1).TrimEnd('\r')).Append(Environment.NewLine);
                            }
                        }
                        //var ele = textPattern.DocumentRange.GetBoundingRectangles(); //屏幕可见文字的坐标
                    }
                    */
                    //return elementInfoCompile.ToString();
                }

            }
            return null;
        }


    }

    class UIElement
    {

        //public IUIAutomationElement element = null;
        public AutomationElement focused_window = null;

        /// <summary>
        /// 获取元素的父级窗口
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public static AutomationElement GetParentWindow(AutomationElement element)
        {
            AutomationElement node = element;
            if (node == null) return null;
            try {
                var controltype = node.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty); // COMException
                while (!Equals(controltype, ControlType.Window)) 
                {
                    node = TreeWalker.ControlViewWalker.GetParent(node);
                    if (node == null)
                        return null;
                    controltype = node.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty);
                }

                return node;
            } catch (COMException) { } 
            catch (ElementNotAvailableException) { }
            

            return null;
        }

        /// <summary>
        /// 得到元素的内容（Text或Value）
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public static string getText(AutomationElement element)
        {
            string text = "ERROR!";
            if (element == null) return text;
            try
            {
                object patternObj;
                if (element.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {
                    var textPattern = (TextPattern)patternObj;
                    text = textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
                }
                else if (element.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj)) {
                    var valuePattern = (ValuePattern)patternObj;
                    text = valuePattern.Current.Value;
                }
                else {
                    text = element.Current.Name;
                }
            }
            catch (COMException) { }
            catch (ElementNotAvailableException) { }
            return text;
        }

        /// <summary>
        /// 得到文件的路径
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public static string getPath(AutomationElement element)
        {
            string path = "ERROR!";
            try {
                var window = GetParentWindow(element);
                //桌面文件
                if (window == null) { 
                    return "Desktop";
                }
                if (window.Current.ClassName != "CabinetWClass") {
                    return null;
                }
                //文件夹中的文件
                var listItem = TreeWalker.ControlViewWalker.GetParent(element);
                if (listItem == null) { return path; }
                string name = listItem.Current.Name;

                var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ProgressBar);
                var progressBar = window.FindFirst(TreeScope.Descendants, condition);
                if (progressBar != null) {
                    condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Pane);
                    var pane = progressBar.FindFirst(TreeScope.Children, condition);
                    if (pane != null) {
                        condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ToolBar);
                        var toolBar = pane.FindFirst(TreeScope.Children, condition);
                        if (toolBar != null) {
                            path = toolBar.Current.Name;
                            path = path.Split(new char[] { ' ' })[1];
                            if (listItem != null) {
                                path = path + "\\" + listItem.Current.Name;
                            }
                            Console.WriteLine(path);
                        }
                    }
                }
                return path;
            } catch
            {
                return path;
            }
        }

        /// <summary>
        /// 得到元素的类型
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public static string getType(AutomationElement element)
        {
            string type = " ";

            try
            {
                //if (element != null)
                {
                    var parent = TreeWalker.ControlViewWalker.GetParent(element);
                    if (parent != null)
                    {
                        // 未定义类型Custom，则记录上一级的类型
                        if (Equals(element.Current.ControlType, ControlType.Custom))
                        {
                            element = parent;
                        }
                    }
                    // 按钮Button
                    if (Equals(element.Current.ControlType, ControlType.Button))
                    {
                        type = "Button";
                    }
                    // 滑动条ScrollBar，滑动控件Thumb
                    else if (Equals(element.Current.ControlType, ControlType.ScrollBar)
                        || Equals(element.Current.ControlType, ControlType.Thumb))
                    {
                        type = "ScrollBar";
                    }
                    //// 滑动控件Thumb
                    //else if (Equals(element.Current.ControlType, ControlType.Thumb))
                    //{
                    //    type = "Thumb";
                    //}
                    // 滑块Slider
                    else if (Equals(element.Current.ControlType, ControlType.Slider))
                    {
                        type = "Slider";
                    }
                    // 菜单项MenuItem
                    else if (Equals(element.Current.ControlType, ControlType.MenuItem))
                    {
                        type = "MenuItem";
                    }
                    // 选项卡项目TabItem
                    else if (Equals(element.Current.ControlType, ControlType.TabItem))
                    {
                        type = "TabItem";
                    }
                    // 编辑Edit
                    else if (Equals(element.Current.ControlType, ControlType.Edit))
                    {
                        type = "Edit";
                    }
                    // 列表项ListItem
                    else if (Equals(element.Current.ControlType, ControlType.ListItem))
                    {
                        type = "ListItem";
                    }
                }
                //Console.WriteLine(type);
                return type;
            }
            catch
            {
                return type;
            }
        }



        /// <summary>
        /// 得到元素的AutomationId和Name
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public JArray getAutoIds(AutomationElement element)
        {
            //TryGetCurrentProperty; while? if-break
            JArray autoids = new JArray();
            try
            {
                string autoid = element.Current.AutomationId;
                string name = element.Current.Name;
                string classname = element.Current.ClassName;

                while (autoid != "" || name != "") {
                    //if (autoid == null && name == null) break;
                    JObject temp = new JObject();
                    temp.Add("autoid", autoid);
                    temp.Add("name", name);
                    temp.Add("classname", classname);
                    //Console.WriteLine("{0}, {1}",temp["autoid"].ToString(), temp["name"].ToString());
                    autoids.Add(temp);
                    element = TreeWalker.ControlViewWalker.GetParent(element);
                    if (element != null)
                    {
                        autoid = element.Current.AutomationId;
                        name = element.Current.Name;
                    }
                    else
                    {
                        break;
                    }
                }
                return autoids;
            }
            catch
            {
                return autoids;
            }
        }



        /// <summary>
        /// 获取当前焦点元素
        /// </summary>
        public AutomationElement getFocusedElement()
        {
            AutomationElement element = null;
            //Console.WriteLine("getFocusedElement: {0}, {1}", element.Current.Name, element.Current.AutomationId);

            
            try {
                element = AutomationElement.FocusedElement;
                //引发的异常:“System.Runtime.InteropServices.COMException”(位于 UIAutomationClient.dll 中)
            } catch (COMException) {
                Task.Factory.StartNew(() => { element = AutomationElement.FocusedElement; }).Wait();
            }
            

            return element;
        }


        
        JObject current_focused_element_info = new JObject();

        public JObject getFocusedElementInfo() {
            //AutomationElement element = getFocusedElement();
            AutomationElement element = null;
            try {
                element = AutomationElement.FocusedElement;
            } catch (COMException) {
                Task.Factory.StartNew(() => { element = AutomationElement.FocusedElement; }).Wait();
            } catch (ArgumentException) { }
            catch (ElementNotAvailableException) { }
            JObject element_obj = new JObject();
            if (element == null) return element_obj;
            element_obj.Add("text", getText(element));

            string path = getPath(element);
            if (path != null) element_obj.Add("path", path);
            element_obj.Add("type", getType(element));
            element_obj.Add("autoids", getAutoIds(element));
            //JArray autoIds = getAutoIds(element);

            //Console.Write("GetFocusedElement: ");
            //foreach (var a in autoIds) Console.Write("{0}, {1}; ", a["autoid"].ToString(), a["name"].ToString());
            //Console.WriteLine("");
            //current_focused_element_autoids = element_obj;
            current_focused_element_info = element_obj;
            return element_obj;
        }



        static string _text;
        static AutomationElement _element;
        /// <summary>
        /// 获取文本编辑结果
        /// </summary>
        /// <returns></returns>
        public JObject getEditedText()
        {
            System.Diagnostics.Debug.WriteLine("Notice: getEditedText is working");

            //Console.WriteLine("getEditText");
            string text = "";
            try {
                AutomationElement element = getFocusedElement();                
                if (element != null) {
                    text = isText(element);
                    //text = "hello";
                } else {
                    text = null;
                }

                // 焦点元素发生变化，不是Edit
                if (element != _element) {
                    //Console.WriteLine("Element Changed!");
                    // while editing in Excel, it will be regarded as "Element Changed!", perhaps it's because of "bian ji nei rong"
                    _element = element;
                    _text = text;
                    // ??不应该为空，应该记录该元素的初始值
                    //text = null;
                    // 如果把text记为null，很可能之后无法记录element_obj
                }
                // 焦点元素不变，判断text是否变化
                else {
                    //Console.WriteLine("Element not Changed! {0}，{1}", text, _text);
                    if (text != _text)
                    {
                        //Console.WriteLine("Editing!");
                        _text = text;
                        //Console.WriteLine("{0}__", text);
                    }
                }
                if (text != null)
                {
                    //System.Diagnostics.Debug.Write("text is not null");
                    //System.Diagnostics.Debug.WriteLine(text);
                    JObject element_obj = new JObject();
                    element_obj.Add("text", text);
                    //if (current_focused_element_info["text"] != null)
                    //{
                        //Console.WriteLine("original_text: {0}; text: {1}", current_focused_element_info["text"].ToString(),
                        //    element_obj["text"].ToString());
                        //if (element_obj["text"].ToString() != current_focused_element_info["text"].ToString())                            
                            element_obj.Add("original_text", current_focused_element_info["text"]);                        
                    //}
                    element_obj.Add("autoids", getAutoIds(element));
                    return element_obj;
                }                
                return null;
            }
            catch { return null; }

        }

        /// <summary>
        /// 获取正在编辑的文本
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public string isText(AutomationElement element)
        {
            string text = null;
            try
            {
                object patternObj;
                if (element.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
                {
                    var textPattern = (TextPattern)patternObj;
                    text += textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
                    //Console.WriteLine("text: {0}", text);
                    return text;
                }
                else
                {
                    var elementCollection = element.FindAll(TreeScope.Children, Condition.TrueCondition);
                    if (elementCollection == null) 
                        return null;
                    foreach (AutomationElement e in elementCollection)
                    {
                        text = text + isText(e);

                        //text = "a" + "b";
                        //System.Diagnostics.Debug.WriteLine(text);
                    }
                    
                    return text;
                }
            }
            catch { return null; }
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
        public AutomationElement getElementFromCursor(int x, int y)
        {
            System.Windows.Point point = new System.Windows.Point(x, y);
            AutomationElement element = null;
            try {
                element = AutomationElement.FromPoint(point);
<<<<<<< HEAD
            } catch (COMException) {
                Console.WriteLine("************************comexception");
                Task.Factory.StartNew(() => { element = AutomationElement.FromPoint(point); }).Wait();
            } catch (ElementNotAvailableException) {
                Console.WriteLine("************************from point not avail");
            } catch (TimeoutException) { }
=======
            } catch (Exception e) {
                Console.WriteLine("from point not avail");
            }
>>>>>>> meiyu
            
            
            return element;
        }



        /// <summary>
        /// 获取当前鼠标位置的元素的内容
        /// </summary>
        /// <returns></returns>
        public JObject getElementInfoFromCursor(int x, int y)
        {
            AutomationElement element = getElementFromCursor(x, y);
            JObject element_obj = new JObject();
            if (element == null) return element_obj;

            element_obj.Add("text", getText(element));
            string path = getPath(element);
            if (path != null) element_obj.Add("path", path);
            else  element_obj.Add("path", "");
            element_obj.Add("type", getType(element));
            element_obj.Add("autoids", getAutoIds(element));
            return element_obj;
        }


        /// <summary>
        /// 获取当前鼠标点击的窗口信息 //todo
        /// </summary>
        /// <returns></returns>
        public JObject getWindowInfoFromCursor(int x, int y)
        {
            //AutomationElement element = getElementFromCursor();
            AutomationElement focused_element = getElementFromCursor(x, y);
            var window = GetParentWindow(focused_element);
            if (window != null) {
                focused_window = window;
            }
            return getWindowInfo(window);
        }



        public JObject getWindowInfo(AutomationElement window)
        {
            if (window == null) return new JObject();
            JObject window_info = new JObject();
            JObject autoids = new JObject();
            //获取autoids
            string window_name = "";
            try {
                if (window != null)
                    window_name = window.GetCurrentPropertyValue(AutomationElement.NameProperty) as string; // todo: Managed Debugging Assistant:DistconnetedContext
            }
            catch (ElementNotAvailableException) { }
            autoids.Add("name", window_name);
            string window_autoid = "";
            try
            {
                if (window != null)
                    window_autoid = window.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string; // todo: Managed Debugging Assistant:DistconnetedContext
            }
            catch (ElementNotAvailableException) { }
            autoids.Add("autoid", window_autoid);
            string window_classname = "";
            try
            {
                if (window != null)
                    window_classname = window.GetCurrentPropertyValue(AutomationElement.ClassNameProperty) as string; // todo: Managed Debugging Assistant:DistconnetedContext
            }
            catch (ElementNotAvailableException) { }
            autoids.Add("classname", window_classname);
            //当文件为txt/edge/excel/file，额外获取信息
            try
            {
                if (window_name.Contains("txt")) {
                    var txt = new Txt(window);
                    window_info= txt.getInfo();
                }
                else if (window.Current.Name.Contains("edge"))
                {
                    var browser = new Browser(window);
                    window_info= browser.getElements();

                }
                else if (window.Current.Name.Contains("xlsx"))
                {
                    var excel = new Excel(window);
                    window_info= excel.getInfo();
                    /*   }else if (window.Current.Name.Contains("docx")) {
                          var word = new Word(window);
                          return word.getInfo();
                      } else if (window.Current.Name.Contains("pptx")) {
                          var ppt = new Ppt(window);
                          return ppt.getInfo();
                      */
                }
                else if (Process.GetProcessById(window.Current.ProcessId).ProcessName.Contains("explorer"))
                {
                    var file_explorer = new FileExplorer(window);
                    window_info= file_explorer.getInfo();
                }
            }
            catch
            {
            }

            window_info.Add("autoids", autoids);
            return window_info;
        }

        /// <summary>
        /// 获取最顶层的窗口信息
        /// </summary>
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow(); 
        public JObject get_top_window()
        {
            IntPtr handle = GetForegroundWindow();
            JArray autoids = new JArray();
            if(handle != null && handle != IntPtr.Zero)
            {
                AutomationElement top_window = AutomationElement.FromHandle(handle);
                autoids = getAutoIds(top_window);
            }
            JObject top_window_info = new JObject();
            top_window_info.Add("autoids",autoids);
            top_window_info.Add("changed","false");
            return top_window_info;
            
        }

        /// <summary>
        /// 获取当前可见txt的控件信息
        /// </summary>
        /// <returns></returns>
        /*
        public string getTxtInfo() {
            Txt txt = new Txt();
            JObject o = null;
            if (txt.getTxt(this) && (o = txt.getInfo()) != null) {
                return o.ToString();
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
                JObject o = browser.getElements();
                if (o != null) return o.ToString();
                else return "null";
            } else {
                return "No browser found!";
            }
        }
        */

        public JObject getContext()
        {
            
            JObject o = new JObject();
            /*
            JArray windows_list = new JArray();
            JObject windows_object = null;
            // 所有窗口内容
            // system file
            FileExplorer fileExplorer = new FileExplorer();
            if (fileExplorer.getFileExplorer(this) && (windows_object = fileExplorer.getInfo()) != null)
            {
                windows_list.Add(windows_object);
            }
            // txt
            Txt txt = new Txt();
            if (txt.getTxt(this) && (windows_object = txt.getInfo()) != null)
            {
                windows_list.Add(windows_object);
            }
            // word
            // excel
            Excel excel = new Excel();
            if (excel.getExcel(this) && (windows_object = excel.getInfo()) != null)
            {
                windows_list.Add(windows_object);
            }
            // ppt
            // browser
            Browser browser = new Browser();
            if (browser.getBrowser(this) && (windows_object = browser.getElements()) != null)
            {
                windows_list.Add(windows_object);
            }

            o.Add("windows_list", windows_list);
            */
            AutomationElementCollection collection = getAllWindow();
            JArray windows_list = new JArray();
            foreach (AutomationElement window in collection) {
                windows_list.Add(window.Current.Name);
            }
            o.Add("windows_list", windows_list);
            //当前窗口数量
            o.Add("windows_cnt", collection.Count);
            return o;
        }


        /// <summary>
        /// 获取桌面上所有可见窗口（可能会包含某些不可见窗口）
        /// </summary>
        /// <returns></returns>
        public List<AutomationElement> getVisibleWindowElements()
        {
            /// 找到所有可见窗口
            var desktop = AutomationElement.RootElement;
            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window)
                );
            var elementCollection = desktop.FindAll(TreeScope.Children, condition);

            /// 过滤已经最小化的窗口
            var windows = new List<AutomationElement>();
            foreach (AutomationElement window in elementCollection)
            {
                object patternObj;
                if (window.TryGetCurrentPattern(WindowPattern.Pattern, out patternObj))
                {
                    var windowPattern = (WindowPattern)patternObj;
                    if (windowPattern.Current.WindowVisualState != WindowVisualState.Minimized)
                        windows.Add(window);
                }
            }
            return windows;
        }


        /// <summary>
        /// 获取桌面上所有窗口（包括不可见窗口）
        /// </summary>
        /// <returns></returns>
        public AutomationElementCollection getAllWindow() {
            /// 找到所有窗口
            var desktop = AutomationElement.RootElement;
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window);
            var elementCollection = desktop.FindAll(TreeScope.Children, condition);
            return elementCollection;
        }


        /// xxxxxxxxxxxxxxxxxxxxxxxxxxxxxx 下面的不用看

        /// <summary>
        ///  example: 按照多个条件查找
        /// </summary>
        AutomationElementCollection FindByMultipleConditions(AutomationElement elementWindowElement)
        {
            if (elementWindowElement == null)
            {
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
        public string getAllText(AutomationElement rootElement)
        {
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

        private void FindTreeViewDescendants(AutomationElement targetTreeViewElement, int treeviewIndex, StringBuilder elementInfoCompile)
        {
            if (targetTreeViewElement == null)
                return;

            AutomationElement elementNode = TreeWalker.ControlViewWalker.GetFirstChild(targetTreeViewElement);

            while (elementNode != null)
            {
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
