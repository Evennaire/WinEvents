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
using System.Collections.Generic;

using Emgu.CV;
using Emgu.Util;
using Emgu.CV.Util;
using Emgu.CV.Structure;
using Emgu.CV.CvEnum;
using System.Drawing;

using Tesseract;
using Baidu.Aip.Ocr;


namespace WinEvents {
    public delegate void Entrust(JObject o);
    public class UIElement {

        //public IUIAutomationElement element = null;
        public AutomationElement focused_window = null;
        public static Dictionary<string, int> uiname = new Dictionary<string, int>();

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

                if (element.Current.ClassName.ToString() == "EXCEL6") {
                    // excel无法直接从这里拿到，先记录下单元格然后再拿
                    JObject element_obj = new JObject();
                    element_obj.Add("is_excel_edit", true);
                    return element_obj;
                }

                string text = isText(element);
                if (text != null) { // removed: && text != ""
                    JObject element_obj = new JObject();
                    element_obj.Add("text", text);
                    element_obj.Add("original_text", current_focused_element_info["text"]);
                    element_obj.Add("autoids", getAutoIds(element));
                    element_obj.Add("is_excel_edit", false);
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
            try { 
            if (text == null) {
                text = "";
                if(element != null) { 
                var elementCollection = element.FindAll(TreeScope.Children, Condition.TrueCondition);
                if (elementCollection != null) {
                    //System.Diagnostics.Debug.WriteLine("children is not null -----");
                    foreach (AutomationElement e in elementCollection) {
                        text += getTextOnly(e);
                    }
                }
                }
            }
            }
            catch { }
            //System.Diagnostics.Debug.WriteLine("ELEMENT");
            //System.Diagnostics.Debug.WriteLine(text);
            //System.Diagnostics.Debug.WriteLine("------------------");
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

                    if(text == null)
                    {
                        //System.Diagnostics.Debug.WriteLine("try get element valuepattern");
                        if (element.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                        {
                            //System.Diagnostics.Debug.WriteLine("can get element valuepattern");
                            //var textPattern = (TextPattern)patternObj;
                            //text = textPattern.DocumentRange.GetText(-1).TrimEnd('\r'); // often there is an extra '\r' hanging off the end.
                        }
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

            
            //UIElement.highlight(element);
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

            //get_cursor_type();

            if (thread) {
                element_obj.Parent.Parent["uncomplete"] = (int)element_obj.Parent.Parent["uncomplete"] - 1;
            }

            return true;
        }

        public static void highlight(AutomationElement element, string color="red") {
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
        /// (deprecated)获取当前鼠标点击的窗口信息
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
            return true;//getWindowInfo(window, window_obj);
        }


        /// <summary>
        /// 获取最顶层的窗口信息
        /// </summary>
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow(); 
        public AutomationElement top_window_test()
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
            AutomationElement top_window = null;
            if(handle != null && handle != IntPtr.Zero)
            {
                try {
                    top_window = AutomationElement.FromHandle(handle);
                } catch { }
            }
            return top_window;
        }
        public IntPtr get_handle()
        {
            return GetForegroundWindow();
        }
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
            AutomationElement top_window = null;
            if(handle != null && handle != IntPtr.Zero)
            {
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
            //top_window_info.Add("topwindow", top_window);

            //System.Diagnostics.Debug.WriteLine("topwindow current name" + top_window.Current.Name.ToString());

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



        //尝试；暂时用于测试
        static int numbers = 0;

        // dump with cache request and multi thread

        static int last_top_window = int.MinValue;
        public static void record_uitree(List<JObject> uitree_arr, int event_idx, AutomationElement top_window, int mouse_x, int mouse_y, bool iskeyboard=false) {
            //System.Diagnostics.Debug.WriteLine("-------------------修改后版本--------------------");
            Stopwatch watch = new Stopwatch();
            Stopwatch alltime = new Stopwatch();
            watch.Start();//开始或继续测量运行时间。
            alltime.Start();
            string this_frame = UITree.capture_screen(event_idx);
            Point mouse_point = new Point(mouse_x,mouse_y);

            ///尝试：打开录制的图片并进行参数迭代
            if(numbers < 1) {  //只处理第1张截图，便于测试
                //1.Bouding Rectangle
                Mat image1 = CvInvoke.Imread(this_frame);
                Mat dst = image1.Clone();
                Mat image0 =image1.Clone();
                // 转为灰度
                Mat image2 = new Mat();
                CvInvoke.CvtColor(image0.Clone(), image2, ColorConversion.Bgr2Gray);
                //图片降噪
                /*Mat image3 = new Mat();
                CvInvoke.GaussianBlur(image0.Clone(), image3, new Size(3, 3), 4);
                CvInvoke.Blur(image3, image3, new Size(3, 3), new Point(-1, -1));*/
                //Canny
                Mat image4 = new Mat();
                CvInvoke.Canny(image0.Clone(),image4,50,150);
                //CvInvoke.Imshow("Canny 50,150", image4);
                image4.Save( Global.log_dir + "canny"+".jpg");
                //dilate
                Mat kernel= CvInvoke.GetStructuringElement(ElementShape.Rectangle, new Size(5,5), new Point(-1, -1));
                CvInvoke.Dilate(image4, image4, kernel, new Point(-1, -1), 1, BorderType.Default, new MCvScalar());  //膨胀连通区域
                //CvInvoke.Imshow("dilate", image4);
                image4.Save( Global.log_dir + "dilate"+ ".jpg");
                //contour
                VectorOfVectorOfPoint contours = new VectorOfVectorOfPoint();
                VectorOfRect hierarchy = new VectorOfRect();
                CvInvoke.FindContours(image4, contours, hierarchy, RetrType.External, ChainApproxMethod.ChainApproxNone);
            
                Queue<Rectangle> rect_queue = new Queue<Rectangle>(); //待合并的长方形队列
                for(int i = 0; i < contours.Size; i++){
                    Rectangle rect = CvInvoke.BoundingRectangle(contours[i]);   //外接矩形
                    rect_queue.Enqueue(rect);
                    int width = rect.Width;
                    int height = rect.Height;
                    CvInvoke.Rectangle(dst, rect, new MCvScalar(0, 0, 255), 2);

                    //3.尝试使用Tesseract OCR
                    /*//创建作图区域
                    Bitmap ori_img = new Bitmap(this_frame);
                    Bitmap rect_img = new Bitmap(width, height);    //截取的图片   
                    Graphics g = Graphics.FromImage(rect_img);
                    g.DrawImage(ori_img, 0, 0, rect, GraphicsUnit.Pixel);
                    //ocr识别
                    var ocr = new TesseractEngine(Application.StartupPath, "chi_sim", EngineMode.Default);
                    BitmapToPixConverter b2p = new BitmapToPixConverter();
                    Pix rect_pix = b2p.Convert(rect_img);
                    var res_page = ocr.Process(rect_pix);
                    Debug.WriteLine("OCR:"+i.ToString());
                    Debug.WriteLine(res_page.GetText().Trim());
                    rect_pix.Dispose();
                    res_page.Dispose();*/

                }
                CvInvoke.Circle(dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
                CvInvoke.Imshow("bounding rectangle", dst);
                dst.Save( Global.log_dir + "BoundingRectangle"+".jpg"); //保存在log里

                //2.尝试合并Bouding Rectangle
                List<Rectangle> merged_list = new List<Rectangle>();
                while(rect_queue.Count > 0){    //队不为空时
                    //能合并，删除两个元素，新元素入队
                    Rectangle cur_rect = rect_queue.Dequeue();
                    bool if_merge = false;
                    for(int i = 0; i < merged_list.Count; i++){
                        if(check_merge_rect(cur_rect, merged_list[i])){
                            Rectangle new_rect = merge_rect(cur_rect, merged_list[i]);
                            rect_queue.Enqueue(new_rect);
                            merged_list.RemoveAt(i);
                            if_merge = true;
                            break;
                        }
                    }
                    //不能和现有元素合并，就插入merged_list
                    if (!if_merge){
                        merged_list.Add(cur_rect);
                    }
                }
                //画图
                Mat merged_dst = image1.Clone();
                foreach(Rectangle rect in merged_list){
                     if(rect.Width > 20 &&  rect.Height > 10){
                        CvInvoke.Rectangle(merged_dst, rect, new MCvScalar(0, 0, 255), 2);
                    }
                }
                CvInvoke.Circle(merged_dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
                CvInvoke.Imshow("merged bounding rectangle",merged_dst);
                merged_dst.Save( Global.log_dir + "MergedBoundingRectangle"+".jpg"); //保存在log里

                //3.尝试使用百度OCR
                /*var API_KEY = "bLPa9uaZsBjZ2V75WMHkaf5w";
                var SECRET_KEY = "1sx4baO3ZjBzb8MVYSyUMOdiBv35SDXG";
                var client = new Ocr(API_KEY, SECRET_KEY);
                var baidu_image = File.ReadAllBytes(this_frame);
                var result = client.GeneralBasic(baidu_image);  
                Debug.WriteLine(result);*/

                //4. 尝试判断list/table
                //找到鼠标所在的最小矩形
                Rectangle mouse_rect = new Rectangle(0,0,0,0);
                bool found = false;
                foreach(Rectangle rect in merged_list){
                    if (rect.Contains(mouse_point) && (mouse_rect.Width>rect.Width || mouse_rect.Width == 0)){
                        mouse_rect = rect;
                        found = true;
                    }
                }
                if (found){
                    //找所有x/y方向sibling
                    List<Rectangle> x_sibling_list = new List<Rectangle>();
                    List<Rectangle> y_sibling_list = new List<Rectangle>();
                    foreach(Rectangle rect in merged_list){
                        //垂直方向（x方向重叠）的sibling
                        if (check_overlap_x(rect, mouse_rect, 0.8) && rect.Width > 20 &&  rect.Height > 10 
                            && (check_line_align(rect.Left,mouse_rect.Left)||check_line_align(rect.Right,mouse_rect.Right)||check_line_align((rect.Left+rect.Right)/2,(mouse_rect.Left+mouse_rect.Right)/2))
                            && 0.6*((double)mouse_rect.Height)<(double)rect.Height && (double)rect.Height<1.4*((double)mouse_rect.Height)) 
                            x_sibling_list.Add(rect);
                        //水平方向（y方向重叠）的sibling
                        if(check_overlap_y(rect,mouse_rect,0.8) && rect.Width > 20 &&  rect.Height > 10
                            && (check_line_align(rect.Top,mouse_rect.Top)||check_line_align(rect.Bottom,mouse_rect.Bottom)||check_line_align((rect.Top+rect.Bottom)/2,(mouse_rect.Top+mouse_rect.Bottom)/2))
                            && 0.6*((double)mouse_rect.Width)<(double)rect.Width && (double)rect.Width<1.4*((double)mouse_rect.Width))  
                            y_sibling_list.Add(rect);
                    }
                    //画出sibling（暂时用于测试）
                    Mat xy_dst = image1.Clone();
                    foreach(Rectangle rect in x_sibling_list){
                        CvInvoke.Rectangle(xy_dst, rect, new MCvScalar(255, 0, 0), 2);
                    }
                    foreach(Rectangle rect in y_sibling_list){
                        CvInvoke.Rectangle(xy_dst, rect, new MCvScalar(0, 255, 0), 2);
                    }
                    CvInvoke.Circle(xy_dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
                    CvInvoke.Imshow("sibling_list",xy_dst);
                    xy_dst.Save( Global.log_dir + "sibling_list"+".jpg");
                    //根据个数判断list/table
                    if(x_sibling_list.Count >= 3 && y_sibling_list.Count >= 3)
                        Debug.WriteLine("table");
                    else if(x_sibling_list.Count >= 3)
                        Debug.WriteLine("竖直list");
                    else if(y_sibling_list.Count >= 3)
                        Debug.WriteLine("水平list");
                    else
                        Debug.WriteLine("不是list");
                }
                else{
                     Debug.WriteLine("没有找到鼠标所在的Bounding Rectangle");
                }
            }
            numbers ++;


            IntPtr handle = GetForegroundWindow();
            while (true) {
                IntPtr parent = GetParent(handle);
                if (parent != IntPtr.Zero) {
                    handle = parent;
                } else break;
            }

            //AutomationElement top_window = null;
            watch.Stop();
            TimeSpan ts = watch.Elapsed; //获取当前测量得出的总运行时间。
                                             //执行时间
            double exe = ts.TotalMilliseconds;//毫秒
            //System.Diagnostics.Debug.WriteLine("第一个while循环getparent执行时间：" + exe.ToString());
            watch.Reset();
            watch.Start();

            /*
            /// 如果是键盘，比较top window是否改变，没改变就不用记录
            try {
                top_window = AutomationElement.FromHandle(handle);
            } catch { }
            if (top_window != null) {
                if (iskeyboard) {
                    if (top_window.Current.ProcessId == last_top_window) return;
                    //Console.WriteLine("KEYBOARD record " + top_window.Current.Name);
                }
                last_top_window = top_window.Current.ProcessId;
            }
            */

            //top_window = null;
            watch.Stop();
            ts = watch.Elapsed; //获取当前测量得出的总运行时间。
                                         //执行时间
            exe = ts.TotalMilliseconds;//毫秒
            //System.Diagnostics.Debug.WriteLine("比较topwindow是否变化的时间：" + exe.ToString());
            watch.Reset();
            watch.Start();

            //TODO:在这里加速
            /// 为当前top_window元素建立缓存
            /*
            CacheRequest cacheRequest = new CacheRequest();
            cacheRequest.AutomationElementMode = AutomationElementMode.Full;
            cacheRequest.TreeFilter = Automation.RawViewCondition;
            cacheRequest.TreeScope = TreeScope.Subtree;

            cacheRequest.Add(AutomationElement.NameProperty);
            cacheRequest.Add(AutomationElement.ClassNameProperty);
            cacheRequest.Add(AutomationElement.AutomationIdProperty);
            cacheRequest.Add(AutomationElement.ControlTypeProperty);
            cacheRequest.Add(AutomationElement.BoundingRectangleProperty);
            //TODO:获取element的内容

            */
            watch.Stop();
            ts = watch.Elapsed; //获取当前测量得出的总运行时间。
                                //执行时间
            exe = ts.TotalMilliseconds;//毫秒
            //System.Diagnostics.Debug.WriteLine("建立缓存时间：" + exe.ToString());
            watch.Reset();
            watch.Start();
            /*
            cacheRequest.Push();
            
            if (handle != null && handle != IntPtr.Zero) {
                try {
                    top_window = AutomationElement.FromHandle(handle);
                } catch { }
            }
            
            cacheRequest.Pop();
            //TODO:topwindow怎么替代cacherequest替代
            */
            if (top_window == null) return;
            


            watch.Stop();
            ts = watch.Elapsed; //获取当前测量得出的总运行时间。
                                //执行时间
            exe = ts.TotalMilliseconds;//毫秒
            //System.Diagnostics.Debug.WriteLine("handle时间：" + exe.ToString());
            watch.Reset();
            watch.Start();

            /// 找上一个同样的topwindow对应的uitree // todo:目前比较window相同就是看标题
            int index_ref = -1;
            JObject last_uitree = null;
            try
            {
                //TODO:替代top_window.Cached.Name,获取当前topwindow的Name
                int index_uitree_arr = uiname[top_window.Current.Name];
                var this_ui_tree = uitree_arr[index_uitree_arr];
                index_ref = this_ui_tree.Value<int>("event_index");
                last_uitree = this_ui_tree.Value<JObject>("uitree");
            }
            catch
            {
                System.Diagnostics.Debug.WriteLine("未找到上一个topwindow对应的uitree");
            }
            
            for (int i = uitree_arr.Count - 1; i >= 0; i--) {
                var this_ui_tree = uitree_arr[i];
                if (((JObject)this_ui_tree["uitree"]).Property("name") != null) {
                    if (((JObject)this_ui_tree["uitree"])["name"].ToString() == top_window.Current.Name) {
                        index_ref = this_ui_tree.Value<int>("event_index");
                        last_uitree = this_ui_tree.Value<JObject>("uitree");
                        System.Diagnostics.Debug.WriteLine("找到上一个topwindow对应的uitree");
                        break;
                    }
                }
            }
            
            watch.Stop();
            ts = watch.Elapsed; //获取当前测量得出的总运行时间。
                                //执行时间
            exe = ts.TotalMilliseconds;//毫秒
            //System.Diagnostics.Debug.WriteLine("找上一个topwindow对应的uitree时间：" + exe.ToString());
            watch.Reset();
            watch.Start();

            Thread t;
            /// 如果找得到，再找到那个uitree对应的screenshot，和当前screenshot作diff图
            if (Global.cv_speedup && index_ref >= 0) {
                Stopwatch stopWatch = new Stopwatch();
                stopWatch.Start();//开始或继续测量运行时间。

                string frame_diff = UITree.compare_screen(event_idx, index_ref);
                stopWatch.Reset();
                stopWatch.Stop();//停止测量运行时间。
                ts = stopWatch.Elapsed; //获取当前测量得出的总运行时间。
                //执行时间
                double exetime = ts.TotalMilliseconds;//毫秒
                //System.Diagnostics.Debug.WriteLine("compare_screen执行时间：" + exetime.ToString());

                /// 传入top_window节点，uitree和diff图
                record_uitree_run(top_window, uitree_arr, event_idx, last_uitree, frame_diff);
                //t = new Thread(new ThreadStart(() => record_uitree_run(top_window, cacheRequest, uitree_arr, event_idx, last_uitree, frame_diff)));
            }
            /// 如果找不到就全部重新建uitree
            else {
                record_uitree_run(top_window, uitree_arr, event_idx);
                //t = new Thread(new ThreadStart(() => record_uitree_run(top_window, cacheRequest, uitree_arr, event_idx)));
            }

            /// 延迟0.5s后记录当前event发生后的UITree：DumpUIATree(uitree_arr, event_idx)));
            /// 即刻用cache记录当前event发生前的UITree：record_uitree_run(top_window, cacheRequest, uitree_arr, event_idx)));
            //t.SetApartmentState(ApartmentState.STA);
            //t.Start();
            watch.Stop();//停止测量运行时间。
            TimeSpan _ts = watch.Elapsed; //获取当前测量得出的总运行时间。
                                             //执行时间
            double _exetime = _ts.TotalMilliseconds;//毫秒
            //System.Diagnostics.Debug.WriteLine("record_uitree执行时间：" + _exetime.ToString());
            watch.Reset();
            alltime.Stop();
            TimeSpan tt = alltime.Elapsed;
            double at = tt.TotalMilliseconds;
            System.Diagnostics.Debug.WriteLine("总执行时间：" + at.ToString());
        }

        /// <summary>
        /// 检查两个矩形是否x轴有c程度的重合
        /// c取0-1
        /// </summary>
        public static bool check_overlap_x(Rectangle rect1, Rectangle rect2, double c){
            return ((rect2.Left<=rect1.Left && rect1.Left<=rect2.Right && (double)rect2.Right-(double)rect1.Left>=Math.Min((double)rect1.Width,(double)rect2.Width)*c)
                || (rect2.Left<=rect1.Right && rect1.Right <= rect2.Right && (double)rect1.Right-(double)rect2.Left>=Math.Min((double)rect1.Width,(double)rect2.Width)*c)
                ||(rect1.Left<=rect2.Left && rect2.Left<=rect1.Right && (double)rect1.Right-(double)rect2.Left>=Math.Min((double)rect2.Width,(double)rect1.Width)*c)
                ||(rect1.Left<=rect2.Right && rect2.Right <= rect1.Right && (double)rect2.Right-(double)rect1.Left>=Math.Min((double)rect2.Width,(double)rect1.Width)*c));
        }

        /// <summary>
        /// 检查两个矩形是否y轴有c程度的重合
        /// c取0-1
        /// </summary>
        public static bool check_overlap_y(Rectangle rect1, Rectangle rect2, double c){
            return((rect2.Top<=rect1.Top && rect1.Top<=rect2.Bottom && (double)rect2.Bottom-(double)rect1.Top>=Math.Min((double)rect1.Height,(double)rect2.Height)*c) 
                || (rect2.Top<=rect1.Bottom && rect1.Bottom <= rect2.Bottom && (double)rect1.Bottom-(double)rect2.Top>=Math.Min((double)rect1.Height,(double)rect2.Height)*c)
                ||(rect1.Top<=rect2.Top && rect2.Top<=rect1.Bottom && (double)rect1.Bottom-(double)rect2.Top>=Math.Min((double)rect2.Height,(double)rect1.Height)*c)
                ||(rect1.Top<=rect2.Bottom && rect2.Bottom <= rect1.Bottom && (double)rect2.Bottom-(double)rect1.Top>=Math.Min((double)rect2.Height,(double)rect1.Height)*c));
        }
        /// <summary>
        /// 检查两条线某方向坐标是否近似对齐
        /// </summary>
        public static bool check_line_align(int line1, int line2){
            const int threshold = 15;
            if(line1>line2)
                return (line1-line2 <= threshold);
            return (line2-line1 <= threshold);
        }


        /// <summary>
        /// 检查两个矩形边界是否可以合并
        /// </summary>
        public static bool check_merge_rect(Rectangle rect1, Rectangle rect2){
            const double c = 6;//todo修改参数
            //case0;具有包含关系的不合并
            if(rect1.Left>rect2.Left && rect1.Right<rect2.Right && rect1.Top>rect2.Top && rect1.Bottom<rect2.Bottom)
                return false;
            if(rect2.Left>rect1.Left && rect2.Right<rect1.Right && rect2.Top>rect1.Top && rect2.Bottom<rect1.Bottom)
                return false;
            //case1:垂直对齐有重合
            if(check_overlap_x(rect1,rect2,0.5)){
                if(rect1.Top<=rect2.Top && ((double)rect2.Top-(double)rect1.Bottom<= Math.Min((double)rect1.Height,(double)rect2.Height)/c) ) 
                    return true;
                else if(rect2.Top<rect1.Top && ((double)rect1.Top-(double)rect2.Bottom<= Math.Min((double)rect1.Height,(double)rect2.Height)/c) )
                    return true;
            }
            //case2：水平对齐有重合
            if(check_overlap_y(rect1,rect2,0.5)){
                if(rect1.Left<=rect2.Left && ((double)rect2.Left-(double)rect1.Right<=Math.Min((double)rect1.Width,(double)rect2.Width)/c))
                    return true;
                else if(rect2.Left<rect1.Left && ((double)rect1.Left-(double)rect2.Right<=Math.Min((double)rect1.Width,(double)rect2.Width)/c))
                    return true;
            }
            //否则不可以合并
            return false;
        }

        // <summary>
        /// 合并两个矩形
        /// </summary>
        public static Rectangle merge_rect(Rectangle rect1, Rectangle rect2){
            int new_x = Math.Min(rect1.X, rect2.X);
            int new_y = Math.Min(rect1.Y, rect2.Y);
            int max_x = Math.Max(rect1.X+rect1.Width, rect2.X+rect2.Width);
            int max_y = Math.Max(rect1.Y+rect1.Height, rect2.Y+rect2.Height);
            int new_width = max_x - new_x;
            int new_height = max_y - new_y;
            Rectangle res = new Rectangle(new_x, new_y, new_width, new_height);
            return res;
        }


        /// <summary>
        /// 全部重新遍历
        /// </summary>
        /// <param name="top_window"></param>
        /// <param name="cacheRequest"></param>
        /// <param name="uitree_arr"></param>
        /// <param name="event_idx"></param>
        public static void record_uitree_run(AutomationElement top_window, List<JObject> uitree_arr, int event_idx) {
            JObject uitree = new JObject();
            Console.WriteLine("record uitree RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
            //System.Diagnostics.Debug.WriteLine("record uitree RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
            try {
                dump_element_info(top_window, ref uitree);
                record_uitree_recursively(top_window, 1, ref uitree);
            } catch {
                uitree.RemoveAll();
            }

            JObject uitree_obj = new JObject();
            uitree_obj.Add("event_index", event_idx);
            uitree_obj.Add("uitree", uitree);
            uitree_arr.Add(uitree_obj);
            try { 
                if(((JObject)uitree_obj["uitree"]).Property("name") != null)
            uiname[((JObject)uitree_obj["uitree"])["name"].ToString()] = uitree_arr.Count - 1;
                }
            catch
            {
               if(((JObject)uitree_obj["uitree"]).Property("name") != null)
                uiname.Add(((JObject)uitree_obj["uitree"])["name"].ToString(), uitree_arr.Count - 1);
            }
            Console.WriteLine("record uitree end " + Thread.CurrentThread.ManagedThreadId.ToString());
        }

        public static void record_uitree_recursively(AutomationElement node, int level, ref JObject obj) {
            //Console.WriteLine("record_uitree_recursively");
            TreeWalker walker = TreeWalker.ControlViewWalker;
            AutomationElement child = walker.GetFirstChild(node);
            JArray children_array = new JArray();
            
            while (child != null) {
                //Console.WriteLine("has child");
                JObject obj_child = new JObject();
                dump_element_info(child, ref obj_child);
                record_uitree_recursively(child, level + 1, ref obj_child);

                children_array.Add(obj_child);

                child = walker.GetNextSibling(child);
            }
            obj.Add("children", children_array);
        }



        /// <summary>
        /// 对照上一个uitree剪枝遍历
        /// </summary>
        /// <param name="top_window"></param>
        /// <param name="cacheRequest"></param>
        /// <param name="uitree_arr"></param>
        /// <param name="event_idx"></param>
        /// <param name="last_uitree"></param>
        /// <param name="diff_path"></param>
        public static void record_uitree_run(AutomationElement top_window, List<JObject> uitree_arr, int event_idx, JObject last_uitree, string diff_path) {
            /// 找对应节点：同时往下遍历树？
            /// 如果当前节点在uitree中找得到对应的节点，并且diff图里基本没有变化，就整个搬过来
            /// 如果当前节点在uitree中找得到对应的节点，但diff图里有变化，就把当前节点信息搬过来，然后继续往下找节点
            /// 如果当前节点在uitree中找不到对应节点，就重新build
            Stopwatch stopWatch = new Stopwatch();
            stopWatch.Start();//开始或继续测量运行时间。

            JObject uitree = new JObject();
            Console.WriteLine("record uitree RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
            System.Diagnostics.Debug.WriteLine("record uitree RUN " + Thread.CurrentThread.ManagedThreadId.ToString());
            System.Diagnostics.Debug.WriteLine(diff_path);
            Console.WriteLine(diff_path);
            try {

                /// 信息相同，说明节点对应
                /// todo: 位置移动怎么办？也是获取当前window的name和classname
                if (last_uitree["name"].ToString() == top_window.Current.Name && 
                    last_uitree["classname"].ToString() == top_window.Current.ClassName) {
                    /// diff图没变化
                    /// TODO: is_diff降采样一下
                    if (!UITree.is_diff(diff_path, last_uitree.Value<int>("left"), last_uitree.Value<int>("right"), last_uitree.Value<int>("top"), last_uitree.Value<int>("bottom"))) {
                        uitree = last_uitree;
                    } 
                    /// diff图有变化
                    else {
                        dump_element_info(top_window, ref uitree, last_uitree);
                        record_uitree_recursively(top_window, 1, ref uitree, last_uitree, diff_path);
                    }
                } else {
                    dump_element_info(top_window, ref uitree);
                    record_uitree_recursively(top_window, 1, ref uitree);
                }

            } catch {
                uitree.RemoveAll();
            }

            stopWatch.Stop();//停止测量运行时间。
            TimeSpan ts = stopWatch.Elapsed; //获取当前测量得出的总运行时间。
                                             //执行时间
            double exetime = ts.TotalMilliseconds;//毫秒
            //System.Diagnostics.Debug.WriteLine("is_diff执行时间：" + exetime.ToString());
            JObject uitree_obj = new JObject();
            uitree_obj.Add("event_index", event_idx);
            uitree_obj.Add("uitree", uitree);
            uitree_arr.Add(uitree_obj);
            try { 
                            if(((JObject)uitree_obj["uitree"]).Property("name") != null)
                    uiname[((JObject)uitree_obj["uitree"])["name"].ToString()] = uitree_arr.Count - 1;
                }
            catch
            {
                                if(((JObject)uitree_obj["uitree"]).Property("name") != null)
                    uiname.Add(((JObject)uitree_obj["uitree"])["name"].ToString(), uitree_arr.Count - 1);
            }
            Console.WriteLine("record uitree end " + Thread.CurrentThread.ManagedThreadId.ToString());
        }


        public static void record_uitree_recursively(AutomationElement node, int level, ref JObject obj, JObject last_uitree, string diff_path) {
            //Console.WriteLine("record_uitree_recursively");
            TreeWalker walker = TreeWalker.ControlViewWalker;
            AutomationElement child = walker.GetFirstChild(node);

            JArray children_array = new JArray();
            JArray last_uitree_children = last_uitree.Value<JArray>("children");

            while (child != null) {
                JObject obj_child = new JObject();


                // 找到对应的child的last_uitree_child
                JObject last_uitree_child = (JObject)last_uitree_children.First;
                bool found_flag = false;
                while (last_uitree_child != null) {
                    if (last_uitree_child["name"].ToString() == child.Current.Name &&
                        last_uitree_child["classname"].ToString() == child.Current.ClassName) {
                        /// 找到了
                        last_uitree_children.Remove(last_uitree_child);
                        found_flag = true;
                        break;
                    }
                    last_uitree_child = (JObject)last_uitree_child.Next;
                }

                if (found_flag) {/// 有对应的节点
                    /// diff图没变化
                    if (!UITree.is_diff(diff_path, last_uitree_child.Value<int>("left"), last_uitree_child.Value<int>("right"),
                                                    last_uitree_child.Value<int>("top"), last_uitree_child.Value<int>("bottom"))) {
                        obj_child = last_uitree_child;
                    }
                    /// diff图有变化
                    else {
                        dump_element_info(child, ref obj_child, last_uitree_child);
                        record_uitree_recursively(child, level + 1, ref obj_child, last_uitree_child, diff_path);
                    }
                } else {
                    dump_element_info(child, ref obj_child);
                    record_uitree_recursively(child, level + 1, ref obj_child);

                }
                children_array.Add(obj_child);
                child = walker.GetNextSibling(child);
            }
            obj.Add("children", children_array);
        }


        public static void dump_element_info(AutomationElement element, ref JObject obj) {
            if (element != null)
            {
                obj.Add("name", element.Current.Name);
                obj.Add("classname", element.Current.ClassName);
                obj.Add("autoid", element.Current.AutomationId);
                obj.Add("control_type", element.Current.ControlType.ProgrammaticName);
                obj.Add("left", element.Current.BoundingRectangle.Left);
                obj.Add("right", element.Current.BoundingRectangle.Right);
                obj.Add("top", element.Current.BoundingRectangle.Top);
                obj.Add("bottom", element.Current.BoundingRectangle.Bottom);
             try { 
                
                UIElement ui = new UIElement();
                string text = ui.isText(element);
                obj.Add("text", text);
                if(text != "") { 
                    //System.Diagnostics.Debug.Write("------text:");
                    //System.Diagnostics.Debug.WriteLine(text);
                }
                
                }
            catch { obj.Add("text", "");}
            }
        }

        public static void dump_element_info(AutomationElement element, ref JObject obj, JObject last_uitree) {
            if (element != null)
            {
                obj.Add("name", last_uitree["name"]);
                obj.Add("classname", last_uitree["classname"]);
                obj.Add("autoid", last_uitree["autoid"]);
                obj.Add("control_type", last_uitree["control_type"]);
                obj.Add("left", last_uitree["left"]);
                obj.Add("right", last_uitree["right"]);
                obj.Add("top", last_uitree["top"]);
                obj.Add("bottom", last_uitree["bottom"]);
                obj.Add("text", last_uitree["text"]);
            }
        }






        /// (deprecated)
        public static void traverse(AutomationElement root, CacheRequest cacheRequest) {
            TreeWalker walker = TreeWalker.ControlViewWalker;
            AutomationElement child = null;
            if (root == null) { Console.WriteLine("root = null"); } else child = walker.GetFirstChild(root);
            while (child != null) {
                child = walker.GetNextSibling(child);
                traverse(child, cacheRequest);
            }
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
            try { 
                 if(((JObject)uitree_obj["uitree"]).Property("name") != null)           
                    uiname[((JObject)uitree_obj["uitree"])["name"].ToString()] = uitree_arr.Count - 1;
                }
            catch
            {
                 if(((JObject)uitree_obj["uitree"]).Property("name") != null)               
                    uiname.Add(((JObject)uitree_obj["uitree"])["name"].ToString(), uitree_arr.Count - 1);
            }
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
        /*
        public static void dump_element_info(AutomationElement element, ref JObject obj) {
            /*
            foreach (var prop in element.GetSupportedProperties()) {
                string value = "";
                if (element.GetCurrentPropertyValue(prop) != null) {
                    value = element.GetCurrentPropertyValue(prop).ToString();
                }
                obj.Add(prop.ProgrammaticName, value);
            }
            
                obj.Add("name", element.Current.Name);
                obj.Add("classname", element.Current.ClassName);
                obj.Add("autoid", element.Current.AutomationId);
                obj.Add("control_type", element.Current.ControlType.ProgrammaticName);
                obj.Add("left", element.Current.BoundingRectangle.Left);
                obj.Add("right", element.Current.BoundingRectangle.Right);
                obj.Add("top", element.Current.BoundingRectangle.Top);
                obj.Add("bottom", element.Current.BoundingRectangle.Bottom);
            try { 
                
                UIElement ui = new UIElement();
                string text = ui.isText(element);
                obj.Add("text", text);
                if(text != "") { 
                    //System.Diagnostics.Debug.Write("------text:");
                    //System.Diagnostics.Debug.WriteLine(text);
                }
                
                }
            catch { obj.Add("text", "");}
            
        }*/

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
