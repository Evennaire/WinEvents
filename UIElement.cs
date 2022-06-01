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

using Newtonsoft.Json.Linq;
using System.Runtime.InteropServices;
using System.Drawing;


namespace WinEvents {
    public delegate void Entrust(JObject o);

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

    class UIElement {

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
                TreeWalker walker = TreeWalker.ControlViewWalker;
                AutomationElement elementParent = walker.GetParent(element);
                //桌面文件
                if(elementParent != null && (elementParent.Current.Name=="桌面" || elementParent.Current.Name=="Desktop"|| elementParent.Current.Name=="desktop"))
                {
                    return "Desktop";
                }
                if (window==null || window.Current.ClassName != "CabinetWClass") {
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
        /// 得到元素的automation ID等信息，记录后用于重新找到元素
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public JArray getAutoIds(AutomationElement element)
        {
            //TryGetCurrentProperty; while? if-break
            JArray autoids = new JArray();
            try {
                string autoid = element.Current.AutomationId;
                string name = element.Current.Name;
                string classname = element.Current.ClassName;
                string controltype = element.Current.ControlType.ProgrammaticName;

                while (autoid != "" || name != "" || classname != "") {
                    //if (autoid == null && name == null) break;
                    JObject temp = new JObject();
                    temp.Add("autoid", autoid);
                    temp.Add("name", name);
                    temp.Add("classname", classname);
                    temp.Add("controltype", controltype);
                    //Console.WriteLine("{0}, {1}",temp["autoid"].ToString(), temp["name"].ToString());
                    autoids.Add(temp);

                    // 如果是window下的，则只记录到window层
                    if (controltype == ControlType.Window.ProgrammaticName.ToString()) {
                        break;
                    }

                    element = TreeWalker.ControlViewWalker.GetParent(element);
                    if (element != null) {
                        autoid = element.Current.AutomationId;
                        name = element.Current.Name;
                        classname = element.Current.ClassName;
                        controltype = element.Current.ControlType.ProgrammaticName;
                    } else {
                            break;
                    }
                }
            } catch { return new JArray(); }
            return autoids;
        }

        
        JObject current_focused_element_info = new JObject();

        public bool getFocusedElementInfo(JObject element_obj, bool thread=false) {
            AutomationElement element = getFocusedElement();
            if (element == null) {

                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return false;

            }
            
            element_obj.Add("text", getText(element));
            element_obj.Add("path", getPath(element));
            //element_obj.Add("type", getType(element));
            element_obj.Add("autoids", getAutoIds(element));
            current_focused_element_info = element_obj;

            if (thread) {
                element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
            }
            return true;
        }



        /// <summary>
        /// 获取文本编辑结果
        /// </summary>
        /// <returns></returns>
        public JObject getEditedText() {
            AutomationElement element = getFocusedElement();                
            if (element != null) {
                string text = isText(element);
                if (text != null) {
                    JObject element_obj = new JObject();
                    element_obj.Add("text", text);
                    element_obj.Add("original_text", current_focused_element_info["text"]);
                    element_obj.Add("autoids", getAutoIds(element));
                    return element_obj;
                }
            }                
            return null;

        }

        /// <summary>
        /// 获取正在编辑的文本
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public string isText(AutomationElement element) {
            string text = getTextOnly(element);
            if (text == null) {
                text = "";
                var elementCollection = element.FindAll(TreeScope.Children, Condition.TrueCondition);
                if (elementCollection != null) {
                    foreach (AutomationElement e in elementCollection) {
                        text += getTextOnly(e);
                    }
                }
            }
            return text;
        }

        /// <summary>
        /// 得到元素的Text
        /// </summary>
        /// <param name="element"></param>
        /// <returns></returns>
        public string getTextOnly(AutomationElement element) {
            string text = null;
            try {
                if (element != null) {
                    object patternObj;
                    if (element.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {                    
                        var textPattern = (TextPattern)patternObj;
                        text = textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
                    }
                }
            }
            catch (COMException) {
                System.Diagnostics.Debug.WriteLine("COMException");
            } 
            catch (ElementNotAvailableException) {
                System.Diagnostics.Debug.WriteLine("ElementNotAvailableException");
            }
            return text;
        }




        /// <summary>
        /// 获取当前鼠标位置的元素
        /// </summary>
        public AutomationElement getElementFromCursor(int x, int y)
        {
            CursorPoint cp = new CursorPoint(x, y);
            GetPhysicalCursorPos(ref cp);
            System.Windows.Point point = new System.Windows.Point(cp.X, cp.Y);
            AutomationElement element = null;
            try {
                element = AutomationElement.FromPoint(point);
            } catch (COMException) {
                return null;
            } catch (ElementNotAvailableException) {
                return null;
            } catch (TimeoutException) { 
            } catch (Exception) {
            }

            
            
            return element;
        }


        /// <summary>
        /// 获取当前焦点元素
        /// </summary>
        public AutomationElement getFocusedElement() {
            AutomationElement element = null;
            try {
                element = AutomationElement.FocusedElement;
            } catch (COMException) {
                //return null;
                Task.Factory.StartNew(() => { element = AutomationElement.FocusedElement; }).Wait();
            } catch (ArgumentException) { } 
            catch (ElementNotAvailableException) { }


            return element;
        }



        /// <summary>
        /// 获取当前鼠标位置的元素的内容
        /// </summary>
        /// <returns></returns>
        public bool getElementInfoFromCursor(int x, int y, JObject element_obj, bool thread=false) {
            AutomationElement element = getElementFromCursor(x, y);
            if (element == null) {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return false;
            }

            element_obj.RemoveAll();
            element_obj.Add("text", getText(element));
            if (element_obj["text"].ToString() == "ERROR!") {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return false;
            }
            string path = getPath(element);
            if (path != null) element_obj.Add("path", path);
            else element_obj.Add("path", "");
            //element_obj.Add("type", getType(element));
            element_obj.Add("autoids", getAutoIds(element));
            if (element_obj["autoids"].Count() > 0 && (element_obj["autoids"][0]["autoid"].ToString() == "ThreadWaitDialogWindow" ||
                                                       element_obj["autoids"][0]["autoid"].ToString() == "ThreadedWaitDialogWindow")) {
                if (thread) {
                    element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
                }
                return false;
            }

            //highlight(element);

            get_cursor_type();

            if (thread) {
                element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
            }

            return true;
        }

        public void highlight(AutomationElement element, string color="red") {
            try {
                Color c = Color.Red;
                if (color == "red") {
                    c = Color.Red;
                } else if (color == "blue") {
                    c = Color.Blue;
                }

                IntPtr desktopPtr = GetDC(IntPtr.Zero);
                Graphics g = Graphics.FromHdc(desktopPtr);
                Pen b = new Pen(c, 2);
                g.DrawRectangle(b, new Rectangle((int)element.Current.BoundingRectangle.Left, (int)element.Current.BoundingRectangle.Top, (int)element.Current.BoundingRectangle.Width, (int)element.Current.BoundingRectangle.Height));

                g.Dispose();
                ReleaseDC(IntPtr.Zero, desktopPtr);
            } catch { }
        }


        /// <summary>
        /// 获取当前鼠标点击的窗口信息 //todo
        /// </summary>
        /// <returns></returns>
        public bool getWindowInfoFromCursor(int x, int y, JObject window_obj) {
            AutomationElement focused_element = getElementFromCursor(x, y);
            
            var window = GetParentWindow(focused_element);
            if (window == null) {
                Console.WriteLine("null parent window");
                return false;
            }
            focused_window = window;
            return getWindowInfo(window, window_obj);
        }



        public bool getWindowInfo(AutomationElement window, JObject window_info) {
            if (window == null) return false;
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
            return true;
        }

        /// <summary>
        /// 获取最顶层的窗口信息
        /// </summary>
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow(); 
        public JObject get_top_window()
        {
            IntPtr handle = GetForegroundWindow();
            while (true) {
                IntPtr parent = GetParent(handle);
                if (parent != IntPtr.Zero) {
                    handle = parent;
                } else break;
            }
            JArray autoids = new JArray();
            string process_name = "";
            string title = "";
            string path = "";
            //JObject uitree = new JObject();
            if(handle != null && handle != IntPtr.Zero)
            {
                AutomationElement top_window = null;
                try {
                    top_window = AutomationElement.FromHandle(handle);
                } catch { }
                
                if (top_window != null) {
                    autoids = getAutoIds(top_window);

                    Process p = Process.GetProcessById(top_window.Current.ProcessId);
                    process_name = p.ProcessName;
                    title = p.MainWindowTitle;
                    path = p.MainModule.FileName;
                    //uitree = DumpUIATree(top_window);
                }

            }
            JObject top_window_info = new JObject();
            top_window_info.Add("autoids",autoids);
            top_window_info.Add("handle",handle.ToInt64());
            top_window_info.Add("process_name", process_name);
            top_window_info.Add("title", title);
            top_window_info.Add("path", path);
            top_window_info.Add("changed","false");

            //top_window_info.Add("uitree", uitree);

            return top_window_info;
            
        }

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
            /*
            List<AutomationElement> collection = getAllWindow();
            List<string> windows_list = new List<string>();
            foreach (AutomationElement window in collection) {
                windows_list.Add(window.Current.Name);
            }*/

            //List<WindowInfo> wndList = new List<WindowInfo>();
            List<string> windows_list = new List<string>();
            //enum all desktop windows 
            EnumWindows(delegate (IntPtr hWnd, int lParam) {
                WindowInfo wnd = new WindowInfo();
                StringBuilder sb = new StringBuilder(256);

                //get hwnd
                wnd.hWnd = hWnd;


                //get window name
                GetWindowTextW(hWnd, sb, sb.Capacity);
                wnd.szWindowName = sb.ToString();
                if (wnd.szWindowName.Length != 0 && IsAltTabWindow(wnd.hWnd))
                    windows_list.Add(wnd.szWindowName);
                
                //get window class 
                //GetClassNameW(hWnd, sb, sb.Capacity);
                //wnd.szClassName = sb.ToString();

                return true;
            }, 0);


            //去掉“任务切换”窗口
            if (windows_list.Exists(t => t == "任务切换")) {
                windows_list.Remove("任务切换");
            }
            o.Add("windows_cnt", windows_list.Count); //当前窗口数量
            JArray windows_array = new JArray(windows_list);
            o.Add("windows_list", windows_array);
            o.Add("changed", "false");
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

        public JArray get_clipboard() {
            JArray clipboard_obj = new JArray();

            // GetDataObject获取当前剪贴板上的数据
            IDataObject data = Clipboard.GetDataObject();
            string text = "";
            // 将数据与指定的格式进行匹配，返回bool
            if (data.GetDataPresent(DataFormats.Text)) {
                // GetData检索数据并指定一个格式  
                text = (string)data.GetData(DataFormats.Text);
                clipboard_obj.Add(text);
            } else if (data.GetDataPresent(typeof(Bitmap))) {
                Bitmap map = (Bitmap)data.GetData(typeof(Bitmap));//将图片数据存到位图中
                string path = "./tmp/pic.bmp";
                //map.Save(path);//保存图片
                clipboard_obj.Add(path);
            } else if (data.GetDataPresent(DataFormats.FileDrop)) {
                string[] file_paths = (string[])data.GetData(DataFormats.FileDrop);
                foreach (string file_path in file_paths) {
                    clipboard_obj.Add(file_path);
                }
            }
            return clipboard_obj;
        }






        string get_cursor_type() {
            CURSORINFO vCurosrInfo;
            vCurosrInfo.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
            GetCursorInfo(out vCurosrInfo);
            if ((vCurosrInfo.flags & CURSOR_SHOWING) != CURSOR_SHOWING) return "invalid";
            Console.WriteLine(vCurosrInfo.hCursor);
            
            var wait = Cursors.WaitCursor.Handle;
            
            //return pci.hCursor == h;
            return "";
        }





        // dump with cache request and multi thread



        public static void record_uitree(List<JObject> uitree_arr, int event_idx) {

            IntPtr handle = GetForegroundWindow();
            while (true) {
                IntPtr parent = GetParent(handle);
                if (parent != IntPtr.Zero) {
                    handle = parent;
                } else break;
            }

            AutomationElement top_window = null;

            
            // Set up the request.
            CacheRequest cacheRequest = new CacheRequest();

            // Do not get a full reference to the cached objects, only to their cached properties and patterns.
            cacheRequest.AutomationElementMode = AutomationElementMode.Full;

            // Cache all elements, regardless of whether they are control or content elements.
            cacheRequest.TreeFilter = Automation.RawViewCondition;
            cacheRequest.TreeScope = TreeScope.Subtree;

            // Property and pattern to cache.
            cacheRequest.Add(AutomationElement.NameProperty);
            cacheRequest.Add(AutomationElement.ClassNameProperty);
            cacheRequest.Add(AutomationElement.AutomationIdProperty);
            cacheRequest.Add(AutomationElement.ControlTypeProperty);
            cacheRequest.Add(AutomationElement.BoundingRectangleProperty);
            //cacheRequest.Add(SelectionItemPattern.Pattern);

            // Activate the request.
            cacheRequest.Push();

            

            if (handle != null && handle != IntPtr.Zero) {
                try {
                    top_window = AutomationElement.FromHandle(handle);
                } catch { }
                
                if (top_window != null) {
                    //traverse(top_window, cacheRequest);
                }


            }


            // Obtain an element and cache the requested items.
            //Condition cond = new PropertyCondition(AutomationElement.IsSelectionItemPatternAvailableProperty, true);
            //AutomationElement elementListItem = elementList.FindFirst(TreeScope.Children, cond);

            // At this point, you could call another method that creates a CacheRequest and calls Push/Pop.
            // While that method was retrieving automation elements, the CacheRequest set in this method 
            // would not be active. 

            // Deactivate the request.
            cacheRequest.Pop();

            // Retrieve the cached property and pattern.
            //String itemName = elementListItem.Cached.Name;
            //SelectionItemPattern pattern = elementListItem.GetCachedPattern(SelectionItemPattern.Pattern) as SelectionItemPattern;

            // The following is an alternative way of retrieving the Name property.
            //itemName = elementListItem.GetCachedPropertyValue(AutomationElement.NameProperty) as String;

            // This is yet another way, which returns AutomationElement.NotSupported if the element does
            // not supply a value. If the second parameter is false, a default name is returned.
            //object objName = elementListItem.GetCachedPropertyValue(AutomationElement.NameProperty, true);
            //if (objName == AutomationElement.NotSupported) {
            //    itemName = "Unknown";
            //} else {
            //    itemName = objName as String;
            //}
            //top_window, 
            Thread t = new Thread(new ThreadStart(() => DumpUIATree(uitree_arr, event_idx)));//record_uitree_run(top_window, cacheRequest, uitree_arr, event_idx)));
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }



        public static void traverse(AutomationElement root, CacheRequest cacheRequest) {
            TreeWalker walker = TreeWalker.ControlViewWalker;
            AutomationElement child = null;
            if (root == null) { Console.WriteLine("root = null"); }
            else child = walker.GetFirstChild(root);
            while (child != null) {
                child = walker.GetNextSibling(child);
                traverse(child, cacheRequest);
            }
        }


        public static void record_uitree_run(AutomationElement top_window, CacheRequest cacheRequest, List<JObject> uitree_arr, int event_idx) {
            JObject uitree = new JObject();
            Console.WriteLine("record uitree run");
            try {
            
                dump_element_info(top_window, ref uitree, cacheRequest);
                record_uitree_recursively(top_window, 1, ref uitree, cacheRequest);
            } catch {
                uitree.RemoveAll();
            }

            JObject uitree_obj = new JObject();
            uitree_obj.Add("event_index", event_idx);
            uitree_obj.Add("uitree", uitree);
            uitree_arr.Add(uitree_obj);
        }



        public static void record_uitree_recursively(AutomationElement node, int level, ref JObject obj, CacheRequest cacheRequest) {
            Console.WriteLine("record_uitree_recursively");
            TreeWalker walker = TreeWalker.ControlViewWalker;
            AutomationElement child = walker.GetFirstChild(node, cacheRequest);
            JArray children_array = new JArray();
            
            while (child != null) {
                Console.WriteLine("has child");
                JObject obj_child = new JObject();
                dump_element_info(child, ref obj_child, cacheRequest);
                record_uitree_recursively(child, level + 1, ref obj_child, cacheRequest);

                children_array.Add(obj_child);

                child = walker.GetNextSibling(child, cacheRequest);
            }
            obj.Add("children", children_array);
        }


        public static void dump_element_info(AutomationElement element, ref JObject obj, CacheRequest cacheRequest) {
            obj.Add("name", element.Cached.Name);
            obj.Add("classname", element.Cached.ClassName);
            obj.Add("autoid", element.Cached.AutomationId);
            obj.Add("control_type", element.Cached.ControlType.ProgrammaticName);
            obj.Add("left", element.Cached.BoundingRectangle.Left);
            obj.Add("right", element.Cached.BoundingRectangle.Right);
            obj.Add("top", element.Cached.BoundingRectangle.Top);
            obj.Add("bottom", element.Cached.BoundingRectangle.Bottom);

        }









        // ----------------------- dump without cache request

        public static JObject DumpUIATree(List<JObject> uitree_arr, int event_idx) {//AutomationElement element, 
            Thread.Sleep(500);
            IntPtr handle = GetForegroundWindow();
            while (true) {
                IntPtr parent = GetParent(handle);
                if (parent != IntPtr.Zero) {
                    handle = parent;
                } else break;
            }

            AutomationElement top_window = null;

            if (handle != null && handle != IntPtr.Zero) {
                try {
                    top_window = AutomationElement.FromHandle(handle);
                } catch { }
            }


            JObject obj = new JObject();
            try {
                if (top_window != null) {
                    dump_element_info(top_window, ref obj);
                    DumpChildrenRecursively(top_window, 1, ref obj);
                }
            } catch {
                obj.RemoveAll();
            }

            JObject uitree_obj = new JObject();
            uitree_obj.Add("event_index", event_idx);
            uitree_obj.Add("uitree", obj);
            uitree_arr.Add(uitree_obj);
            return obj;
        }

        private static void DumpChildrenRecursively(AutomationElement node, int level, ref JObject obj) {
            var children = GetChildNodes(node);
            JArray children_array = new JArray();
            foreach (var child in children) {
                if (child != null) {
                    //for (int i = 0; i < level; i++) s += "-";
                    JObject obj_child = new JObject();
                    dump_element_info(child, ref obj_child);
                    DumpChildrenRecursively(child, level + 1, ref obj_child);

                    children_array.Add(obj_child);
                }
            }
            obj.Add("children", children_array);
        }

        public static void dump_element_info(AutomationElement element, ref JObject obj) {
            /*
            foreach (var prop in element.GetSupportedProperties()) {
                string value = "";
                if (element.GetCurrentPropertyValue(prop) != null) {
                    value = element.GetCurrentPropertyValue(prop).ToString();
                }
                obj.Add(prop.ProgrammaticName, value);
            }
            */
                obj.Add("name", element.Current.Name);
                obj.Add("classname", element.Current.ClassName);
                obj.Add("autoid", element.Current.AutomationId);
                obj.Add("control_type", element.Current.ControlType.ProgrammaticName);
                obj.Add("left", element.Current.BoundingRectangle.Left);
                obj.Add("right", element.Current.BoundingRectangle.Right);
                obj.Add("top", element.Current.BoundingRectangle.Top);
                obj.Add("bottom", element.Current.BoundingRectangle.Bottom);
            
        }

        private static List<AutomationElement> GetChildNodes(AutomationElement automationElement) {
            var children = new List<AutomationElement>();
            TreeWalker walker = TreeWalker.ControlViewWalker;
            AutomationElement child = walker.GetFirstChild(automationElement);
            while (child != null) {
                children.Add(child);
                child = walker.GetNextSibling(child);
            }
            return children;
        }

        

        









































        /// xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx user32.dll api xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx
        /// 

        public struct CursorPoint {
            public int X;
            public int Y;

            public CursorPoint(int x, int y) {
                X = x; Y = y; 
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool GetPhysicalCursorPos(ref CursorPoint lpPoint);



        private delegate bool WNDENUMPROC(IntPtr hWnd, int lParam);
        //用来遍历所有窗口 
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(WNDENUMPROC lpEnumFunc, int lParam);


        //获取窗口Text 
        [DllImport("user32.dll")]
        private static extern int GetWindowTextW(IntPtr hWnd, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder lpString, int nMaxCount);

        //获取窗口类名 
        [DllImport("user32.dll")]
        private static extern int GetClassNameW(IntPtr hWnd, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder lpString, int nMaxCount);


        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        public struct WindowInfo {
            public IntPtr hWnd;
            public string szWindowName;
            public string szClassName;
        }



        public delegate bool Win32Callback(IntPtr hwnd, IntPtr lParam);


        enum GetAncestorFlags {
            /// <summary>
            /// Retrieves the parent window. This does not include the owner, as it does with the GetParent function.
            /// </summary>
            GetParent = 1,
            /// <summary>
            /// Retrieves the root window by walking the chain of parent windows.
            /// </summary>
            GetRoot = 2,
            /// <summary>
            /// Retrieves the owned root window by walking the chain of parent and owner windows returned by GetParent.
            /// </summary>
            GetRootOwner = 3
        }
        public enum GWL {
            GWL_WNDPROC = (-4),
            GWL_HINSTANCE = (-6),
            GWL_HWNDPARENT = (-8),
            GWL_STYLE = (-16),
            GWL_EXSTYLE = (-20),
            GWL_USERDATA = (-21),
            GWL_ID = (-12)
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT {
            public int Left, Top, Right, Bottom;

            public RECT(int left, int top, int right, int bottom) {
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
            }

            public RECT(System.Drawing.Rectangle r) : this(r.Left, r.Top, r.Right, r.Bottom) { }

            public int X {
                get { return Left; }
                set { Right -= (Left - value); Left = value; }
            }

            public int Y {
                get { return Top; }
                set { Bottom -= (Top - value); Top = value; }
            }

            public int Height {
                get { return Bottom - Top; }
                set { Bottom = value + Top; }
            }

            public int Width {
                get { return Right - Left; }
                set { Right = value + Left; }
            }

            public System.Drawing.Point Location {
                get { return new System.Drawing.Point(Left, Top); }
                set { X = value.X; Y = value.Y; }
            }

            public System.Drawing.Size Size {
                get { return new System.Drawing.Size(Width, Height); }
                set { Width = value.Width; Height = value.Height; }
            }

            public static implicit operator System.Drawing.Rectangle(RECT r) {
                return new System.Drawing.Rectangle(r.Left, r.Top, r.Width, r.Height);
            }

            public static implicit operator RECT(System.Drawing.Rectangle r) {
                return new RECT(r);
            }

            public static bool operator ==(RECT r1, RECT r2) {
                return r1.Equals(r2);
            }

            public static bool operator !=(RECT r1, RECT r2) {
                return !r1.Equals(r2);
            }

            public bool Equals(RECT r) {
                return r.Left == Left && r.Top == Top && r.Right == Right && r.Bottom == Bottom;
            }

            public override bool Equals(object obj) {
                if (obj is RECT)
                    return Equals((RECT)obj);
                else if (obj is System.Drawing.Rectangle)
                    return Equals(new RECT((System.Drawing.Rectangle)obj));
                return false;
            }

            public override int GetHashCode() {
                return ((System.Drawing.Rectangle)this).GetHashCode();
            }

            public override string ToString() {
                return string.Format(System.Globalization.CultureInfo.CurrentCulture, "{{Left={0},Top={1},Right={2},Bottom={3}}}", Left, Top, Right, Bottom);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct TITLEBARINFO {
            public const int CCHILDREN_TITLEBAR = 5;
            public uint cbSize;
            public RECT rcTitleBar;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = CCHILDREN_TITLEBAR + 1)]
            public uint[] rgstate;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        static extern IntPtr GetAncestor(IntPtr hwnd, GetAncestorFlags flags);

        [DllImport("user32.dll")]
        static extern IntPtr GetLastActivePopup(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetTitleBarInfo(IntPtr hwnd, ref TITLEBARINFO pti);


        public const int STATE_SYSTEM_INVISIBLE = 0x00008000;
        static readonly int GWL_EXSTYLE = -20;

        public const uint WS_EX_TOOLWINDOW = 0x00000080;
        public const uint WS_EX_APPWINDOW = 0x00040000;
        public const uint WS_VSCROLL = 0x00200000;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        // private static extern IntPtr GetWindowLong(IntPtr hWnd, int nIndex);
        public static extern uint GetWindowLong(IntPtr hWnd, int nIndex);


        bool IsAltTabWindow(IntPtr hwnd) {
            TITLEBARINFO ti = new TITLEBARINFO();
            IntPtr hwndTry, hwndWalk = IntPtr.Zero;

            if (!IsWindowVisible(hwnd))
                return false;

            hwndTry = GetAncestor(hwnd, GetAncestorFlags.GetRootOwner);
            while (hwndTry != hwndWalk) {
                hwndWalk = hwndTry;
                hwndTry = GetLastActivePopup(hwndWalk);
                if (IsWindowVisible(hwndTry))
                    break;
            }
            if (hwndWalk != hwnd)
                return false;

            /*
            // the following removes some task tray programs and "Program Manager"
            ti.cbSize = (uint)Marshal.SizeOf(ti);
            GetTitleBarInfo(hwnd, ref ti);
            if (ti.rgstate[0] == STATE_SYSTEM_INVISIBLE)
                return false;


            // Tool windows should not be displayed either, these do not appear in the
            // task bar.
            uint style = GetWindowLong(hwnd, GWL_EXSTYLE);
            if (style == WS_EX_TOOLWINDOW || style == WS_VSCROLL) {
                return false;
            }
               */

            return true;
        }




        [DllImport("User32.dll")]
        public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("User32.dll")]
        public static extern void ReleaseDC(IntPtr hwnd, IntPtr dc);

        [System.Runtime.InteropServices.DllImport("User32.dll")]
        static extern int SendMessage(int hWnd, int uMsg, int wParam, string lParam);
        const int WM_SETTEXT = 0x000C;

        [DllImport("user32.dll", EntryPoint = "GetParent")]
        public static extern IntPtr GetParent(IntPtr hWnd);



        [StructLayout(LayoutKind.Sequential)]
        struct CURSORINFO {
            public int cbSize;
            public int flags;
            public IntPtr hCursor;
            public Point ptScreenPos;
        }
        [DllImport("user32.dll")]
        static extern bool GetCursorInfo(out CURSORINFO pci);
        private const int CURSOR_SHOWING = 0x00000001;
    }




}
