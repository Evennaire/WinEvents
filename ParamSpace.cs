using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace WinEvents {
    
    public class ParamSpace {

        /// <summary>
        /// 比较两个topwindow（标题，内容）是否相同，用于在窗口中重新找到元素
        /// </summary>
        /// <param name="window1"></param>
        /// <param name="window2"></param>
        /// <returns></returns>
        public static bool compare_window(JObject uitree, JObject top_window) {
            //Console.WriteLine("compare window");
            //数据不全，返回false
            if (top_window == null || top_window["autoids"] == null || top_window["autoids"][0] == null || uitree == null || uitree.ToString() == "{}" || uitree["children"].ToString() == "[]")
                return false;
            //name、classname、control_type如果非空，就要进行比较
            //只要存在一次比较不相等，就返回false
            if (top_window["autoids"][0]["name"].ToString() != "" && uitree.ContainsKey("name") && uitree["name"] != null &&  uitree["name"].ToString() != ""){
                if (top_window["autoids"][0]["name"].ToString() != uitree["name"].ToString()){
                    return false;
                }
                    
            }
            if (top_window["autoids"][0]["classname"].ToString() != "" && uitree.ContainsKey("classname") && uitree["classname"] != null && uitree["classname"].ToString() != ""){
                if (top_window["autoids"][0]["classname"].ToString() != uitree["classname"].ToString()){
                    return false;
                }
            }
            if (top_window["autoids"][0]["autoid"].ToString() != "" && uitree.ContainsKey("autoid") && uitree["autoid"] != null && uitree["autoid"].ToString() != ""){
                if (top_window["autoids"][0]["autoid"].ToString() != uitree["autoid"].ToString()){
                    return false;
                }
            }

            

            // todo:判断excel的sheet，sheet不同，window也不同
            string sheet_name = top_window["sheet"].ToString();
            if (sheet_name != "") {
                string uitree_sheet = UITree.get_sheet(uitree);
                if (uitree_sheet != "" && uitree_sheet != sheet_name) {
                    return false;
                }
               /*
                var sheet_children = uitree.SelectToken("$.children[4].children[3].children[?(@.autoid == '"+ sheet_name+"')].children");
                
                if (sheet_children == null) {
                    return false;
                } else {
                    Console.WriteLine("found sheet children count" + ((JArray)sheet_children).Count);
                    if (sheet_children.ToString() == "[]") return false;
                }
               */

            }


            //否则返回true
            return true;
        }


        /// <summary>
        /// 根据window生成参数
        /// </summary>
        /// <param name="param1"></param>
        /// <param name="param2"></param>
        /// <param name="top_window1"></param>
        /// <param name="top_window2"></param>
        public static List<JObject> extend_param(JObject param1, JObject param2, JObject top_window1, JObject top_window2, JObject uitree1, JObject uitree2 ,int min_iter_num, List<JObject> topwindow_loop1_list, List<JObject> topwindow_loop2_list, int window_record_index, ref int window_tobe_record) {
            /// 判断topwindow类型（文件/excel）
            /// 比较是否相等（是否是同一个space）
            /// 如果是，根据不同的window类型，提取两个参数的特征
            /// 生成参数
            //数据不全，直接返回
            if (param1 == null || param2 == null || top_window1 == null || top_window2 == null || uitree1 == null || uitree2 == null || min_iter_num <= 0) {
                return new List<JObject>();
            }
            
            //否则开始生成参数
            if (top_window1["process_name"]!=null && top_window2["process_name"] != null && top_window1["process_name"].ToString()== top_window2["process_name"].ToString()){ //如果两个topwindow是同一个space
                //类型1：文件夹
                if(top_window1["process_name"].ToString() == "explorer"){
                    //Debug.WriteLine("类型1：explorer");
                    //构造出min_iter_num个空白新参数
                    List<JObject> res = new List<JObject>();
                    for(int i=0; i<min_iter_num; i++)
                        res.Add(new JObject());
                    //迭代【top_window】、(如果是functionkey)【keydata】
                    for(int i=0; i<min_iter_num; i++) { 
                        JObject cur_topwindow = new JObject();
                            cur_topwindow.Add("process_name",top_window1["process_name"].ToString());
                        res[i].Add("top_window",cur_topwindow);
                        if(param1.ContainsKey("keydata") && param2.ContainsKey("keydata") && param1["keydata"].ToString() == param2["keydata"].ToString())
                            res[i].Add("keydata",param1["keydata"]);
                    }
                    //1-1:param均含element，且为单个文件图标类型(ControlType.Edit)
                     if(param1.ContainsKey("element") && param2.ContainsKey("element") && param1["element"]!=null && param2["element"]!=null
                         && param1["element"]["autoids"]!=null && param2["element"]["autoids"]!=null 
                         && param1["element"]["autoids"][0]!=null && param1["element"]["autoids"][0]["controltype"].ToString() == "ControlType.Edit"
                          && param2["element"]["autoids"][0]!=null && param2["element"]["autoids"][0]["controltype"].ToString() == "ControlType.Edit"){
                         JObject ele1 = UITree.tryFindElementByAutoIds((JArray)param1["element"]["autoids"], uitree1);
                         JObject ele2 = UITree.tryFindElementByAutoIds((JArray)param2["element"]["autoids"], uitree2);
                         JObject file1 = UITree.get_parent(ele1);
                         JObject file2 = UITree.get_parent(ele2);
                         JObject DCA = get_DCA(ele1, ele2);
                         var path1 = LoopTask.get_path(ele1, DCA);
                         var path2 = LoopTask.get_path(ele2, DCA);
                        //bug:path2获取不正确，无法通过child != root停止
                         string path1_str = param1["element"]["path"].ToString();
                         string path2_str = param2["element"]["path"].ToString();
                         bool iter_level_1 = FileExplorer.iter_level_is_one(path1_str,path2_str);

                         //case1：DCA与ele1之间有多层【多级迭代】
                         if(!iter_level_1){
                            //Debug.WriteLine("##DCA与ele1之间有多层 start");
                            string suffix1 = FileExplorer.get_suffix(file1);
                            string suffix2 = FileExplorer.get_suffix(file2);
                            string control_type1 = file1["control_type"].ToString();
                            string control_type2 = file2["control_type"].ToString();
                            //后缀相同
                            if(suffix1 == suffix2 && control_type1 == control_type2){
                                //从上而下第几个
                                int order1 = FileExplorer.get_order_by_suffix_and_controltype(suffix1,control_type1,file1);
                                int order2 = FileExplorer.get_order_by_suffix_and_controltype(suffix2,control_type2,file2);
                                int iter_time = 1;
                                while (iter_time <= min_iter_num){
                                    int new_order = order2 + (order2 - order1) * iter_time;
                                    JObject cur_element = new JObject();
                                    cur_element.Add("type","explorer");
                                    cur_element.Add("control_type",control_type1);
                                    cur_element.Add("suffix",suffix1);
                                    cur_element.Add("order",new_order);
                                    res[iter_time-1].Add("element",cur_element);
                                    iter_time += 1;
                                }

                            }
                            //后缀不同
                            else if(suffix1 != suffix2 && control_type1 == control_type2){
                                int order1 = FileExplorer.get_order_by_controltype(control_type1,file1);
                                int order2 = FileExplorer.get_order_by_controltype(control_type2,file2);
                                int iter_time = 1;
                                while (iter_time <= min_iter_num){
                                    int new_order = order2 + (order2 - order1) * iter_time;
                                    JObject cur_element = new JObject();
                                    cur_element.Add("type","explorer");
                                    cur_element.Add("control_type",control_type1);
                                    cur_element.Add("suffix",""); //""代表suffix不充当筛选条件
                                    cur_element.Add("order",new_order);
                                    res[iter_time-1].Add("element",cur_element);
                                    iter_time += 1;
                                }
                            }
                            //control_type1 ！= control_type2时认为数据错误
                         }
                        //case2：DCA与ele1之间只有2层【1级迭代】
                        else{
                            //Debug.WriteLine("##DCA与ele1之间只有2层 start");
                            string suffix1 = FileExplorer.get_suffix(file1);
                            string suffix2 = FileExplorer.get_suffix(file2);
                            //直接从DCA开始
                            if(suffix1 == suffix2 && suffix1 != "") {
                                //如果后缀名相同，根据后缀名找目标
                                List<JObject> res_elements = get_last_element_from_suffix(DCA, suffix1, uitree1);
                                int iter_time =1;
                                foreach(JObject element in res_elements){
                                    //Debug.WriteLine(element, "element");
                                    if (iter_time <= min_iter_num && (UITree.equals(file1,file2)|| ( (!UITree.equals(element,file1)) && (!UITree.equals(element,file2)) ))){//如果file1、file2不同，那么迭代出的参数也要不同于file1\file2
                                        JObject cur_element = new JObject();
                                        cur_element.Add("type","autoids");
                                        cur_element.Add("autoids",UITree.getAutoIds(element, uitree1));
                                        res[iter_time-1].Add("element",cur_element);
                                        iter_time += 1;
                                    }
                                } 
                            }
                            else{
                                //否则根据路径找目标
                                Debug.WriteLine("根据路径找目标");
                                JObject parent = get_next_parent_from_interval(path1, path2, file2);
                                int iter_time = 1;
                                while(iter_time <= min_iter_num && parent != null){
                                    JObject cur_element = new JObject();
                                    cur_element.Add("type","autoids");
                                    cur_element.Add("autoids",UITree.getAutoIds(parent, uitree1));
                                    res[iter_time-1].Add("element",cur_element);
                                    parent = get_next_parent_from_interval(path1, path2, parent);
                                    iter_time += 1;
                                } 
                            }
                        } 
                     }
                    //1-2：param均含window
                    else if(param1.ContainsKey("window") && param2.ContainsKey("window") && param1["window"]!=null && param2["window"]!=null){
                        //case1:window1==window2
                        //type:autoids
                        if(param1["window"]["handle"] == param2["window"]["handle"]){
                            JObject cur_window = new JObject();
                            cur_window.Add("type","autoids");
                            cur_window.Add("autoids",param1["window"]["autoids"]);
                            for(int i=0; i<min_iter_num; i++) { 
                                res[i].Add("window",cur_window);
                            }
                        }
                        //case2:window1!=window2
                        //type:record
                        else{
                            int cur_window_index =  topwindow_loop1_list.Count - 1;
                            while(cur_window_index >= 0){ //依次向前找,寻找相同window
                                if(topwindow_loop1_list[cur_window_index]!= null && ((JObject)topwindow_loop1_list[cur_window_index]).ContainsKey("handle")
                                   && topwindow_loop2_list[cur_window_index]!= null && ((JObject)topwindow_loop2_list[cur_window_index]).ContainsKey("handle")
                                   && param1["window"]["handle"] == topwindow_loop1_list[cur_window_index]["handle"] && param2["window"]["handle"] == topwindow_loop2_list[cur_window_index]["handle"]){
                                    //找到top_window：param1=loop1；param2=loop2，则进行参数迭代
                                    for(int i=0; i<min_iter_num; i++) { 
                                        JObject cur_window = new JObject();
                                        cur_window.Add("type","record");
                                        cur_window.Add("index",window_record_index+i);
                                        res[i].Add("window",cur_window);
                                    }
                                    window_tobe_record = cur_window_index;
                                    break;
                                }
                                cur_window_index -= 1;
                            }
                        }
                    }
                    return res;
                }
                //类型2：excel
                else if (top_window1["process_name"].ToString() == "EXCEL"){
                     //Debug.WriteLine("类型2：excel");
                    //构造出min_iter_num个空白新参数
                    List<JObject> res = new List<JObject>();
                    for(int i=0; i<min_iter_num; i++) 
                        res.Add(new JObject());
                    //迭代【top_window】、(如果是functionkey)【keydata】
                    for(int i=0; i<min_iter_num; i++) { 
                        JObject cur_topwindow = new JObject();
                            cur_topwindow.Add("process_name",top_window1["process_name"].ToString());
                        res[i].Add("top_window",cur_topwindow);
                        if(param1.ContainsKey("keydata") && param2.ContainsKey("keydata") && param1["keydata"].ToString() == param2["keydata"].ToString())
                            res[i].Add("keydata",param1["keydata"]);
                    }
                    //2-1-1:param均含element，且为单个格子类型，迭代【element】
                    if(param1.ContainsKey("element") && param2.ContainsKey("element") && param1["element"]!=null && param2["element"]!=null
                         && param1["element"]["autoids"]!=null && param2["element"]["autoids"]!=null 
                         && param1["element"]["autoids"][0]!=null && param1["element"]["autoids"][0]["controltype"].ToString() == "ControlType.DataItem"
                          && param2["element"]["autoids"][0]!=null && param2["element"]["autoids"][0]["controltype"].ToString() == "ControlType.DataItem"){
                         //Debug.WriteLine("找单个格子");
                         bool sheet_is_same = true;
                         if(((JArray)param1["element"]["autoids"]).Count >= 3 && ((JArray)param2["element"]["autoids"]).Count >= 3){
                             string sheet1_str = param1["element"]["autoids"][2]["autoid"].ToString();
                             string sheet2_str = param2["element"]["autoids"][2]["autoid"].ToString();
                             if(sheet1_str != sheet2_str) sheet_is_same = false;
                         }
                        else
                            return new List<JObject>();
                        //sheet相同
                        // sheet_is_same
                        if (false){
                            Console.WriteLine(((JArray)param1["element"]["autoids"]).ToString());
                            Console.WriteLine(uitree1.ToString());
                            JObject ele1 = UITree.tryFindElementByAutoIds((JArray)param1["element"]["autoids"], uitree1);
                            JObject ele2 = UITree.tryFindElementByAutoIds((JArray)param2["element"]["autoids"], uitree2);
                            int is_blank = Excel.gird_is_blank(ele1,ele2);
                            JObject grid = UITree.get_parent(ele1);
                            int iter_time = 1 ;
                            while(iter_time <= min_iter_num && grid != null){
                                JObject element = Excel.get_last_element_from_coordinate(grid,ele1,ele2,iter_time);
                                JObject cur_element = new JObject();
                                cur_element.Add("type","autoids");
                                cur_element.Add("autoids",UITree.getAutoIds(element, uitree1));
                                JObject cur_topwindow = new JObject();
                                cur_topwindow.Add("process_name",top_window1["process_name"].ToString());
                                JObject cur_res = new JObject();
                                cur_res.Add("element",cur_element);
                                cur_res.Add("top_window",cur_topwindow);
                                if(param1.ContainsKey("keydata") && param2.ContainsKey("keydata") && param1["keydata"].ToString() == param2["keydata"].ToString())
                                   cur_res.Add("keydata",param1["keydata"]);
                                res.Add(cur_res);
                                iter_time += 1;
                                //todo:根据is_blank筛选
                            }
                         }
                        //sheet不同
                        else{
                             string autoid1 = param1["element"]["autoids"][0]["autoid"].ToString();
                             string autoid2 = param2["element"]["autoids"][0]["autoid"].ToString();
                             string controltype1 = param1["element"]["autoids"][0]["controltype"].ToString();
                             int iter_time = 1 ;
                             while(iter_time <= min_iter_num){
                                JObject cur_element = new JObject();
                                cur_element.Add("type","excel");
                                cur_element.Add("autoid",Excel.get_last_autoid_from_coordinate(autoid1,autoid2,iter_time));
                                cur_element.Add("controltype", controltype1);
                                res[iter_time-1].Add("element",cur_element);
                                iter_time += 1;
                             }
                        }
                    }
                     //2-1-2:param均含element，且为选择sheet按键类型，迭代element
                    else if(param1.ContainsKey("element") && param2.ContainsKey("element") && param1["element"]!=null && param2["element"]!=null
                         && param1["element"]["autoids"]!=null && param2["element"]["autoids"]!=null 
                         && param1["element"]["autoids"][0]!=null && param1["element"]["autoids"][0]["controltype"].ToString() == "ControlType.TabItem"
                          && param2["element"]["autoids"][0]!=null && param2["element"]["autoids"][0]["controltype"].ToString() == "ControlType.TabItem"){
                        JObject ele1 = UITree.tryFindElementByAutoIds((JArray)param1["element"]["autoids"], uitree1);
                        JObject ele2 = UITree.tryFindElementByAutoIds((JArray)param2["element"]["autoids"], uitree2);
                        if (ele2 == null) Console.WriteLine(((JArray)param2["element"]["autoids"]).ToString() + uitree2.ToString());
                        int interval = Excel.get_ele_interval(ele1,ele2);
                         var cur_ele = ele2;
                         int iter_time = 1;
                        
                         while(iter_time <= min_iter_num && cur_ele != null){
                            cur_ele = UITree.get_next_n_sibling(cur_ele,interval);
                            JObject cur_element = new JObject();
                            cur_element.Add("type","autoids");
                            cur_element.Add("autoids",UITree.getAutoIds(cur_ele, uitree1));
                            res[iter_time-1].Add("element",cur_element);
                            iter_time += 1;
                         }
                    }
                    //2-2：param均含from_element、to_element，且为单个格子类型，迭代【from_element、to_element】
                    else if(param1.ContainsKey("from_element") && param2.ContainsKey("from_element") && param1["from_element"]!=null && param2["from_element"]!=null
                         && param1["from_element"]["autoids"]!=null && param2["from_element"]["autoids"]!=null 
                         && param1["from_element"]["autoids"][0]!=null && param1["from_element"]["autoids"][0]["controltype"].ToString() == "ControlType.DataItem"
                          && param2["from_element"]["autoids"][0]!=null && param2["from_element"]["autoids"][0]["controltype"].ToString() == "ControlType.DataItem"
                          &&param1.ContainsKey("to_element") && param2.ContainsKey("to_element") && param1["to_element"]!=null && param2["to_element"]!=null
                         && param1["to_element"]["autoids"]!=null && param2["to_element"]["autoids"]!=null 
                         && param1["to_element"]["autoids"][0]!=null && param1["to_element"]["autoids"][0]["controltype"].ToString() == "ControlType.DataItem"
                          && param2["to_element"]["autoids"][0]!=null && param2["to_element"]["autoids"][0]["controltype"].ToString() == "ControlType.DataItem"){
                        //from_element
                        string from_autoid1 = param1["from_element"]["autoids"][0]["autoid"].ToString();
                        string from_autoid2 = param2["from_element"]["autoids"][0]["autoid"].ToString();
                        string from_controltype1 = param1["from_element"]["autoids"][0]["controltype"].ToString();
                        int from_iter_time = 1 ;
                        while(from_iter_time <= min_iter_num){
                            JObject cur_from_element = new JObject();
                            cur_from_element.Add("type","excel");
                            cur_from_element.Add("autoid",Excel.get_last_autoid_from_coordinate(from_autoid1,from_autoid2,from_iter_time));
                            cur_from_element.Add("controltype", from_controltype1);
                            res[from_iter_time-1].Add("from_element",cur_from_element);
                            from_iter_time += 1;
                        }
                        //to_element
                        string to_autoid1 = param1["to_element"]["autoids"][0]["autoid"].ToString();
                        string to_autoid2 = param2["to_element"]["autoids"][0]["autoid"].ToString();
                        string to_controltype1 = param1["to_element"]["autoids"][0]["controltype"].ToString();
                        int to_iter_time = 1 ;
                        while(to_iter_time <= min_iter_num){
                            JObject cur_to_element = new JObject();
                            cur_to_element.Add("type","excel");
                            cur_to_element.Add("autoid",Excel.get_last_autoid_from_coordinate(to_autoid1,to_autoid2,to_iter_time));
                            cur_to_element.Add("controltype", to_controltype1);
                            res[to_iter_time-1].Add("to_element",cur_to_element);
                            to_iter_time += 1;
                        }
                    }
                    //2-3：param均含window，迭代【window】
                    else if(param1.ContainsKey("window") && param2.ContainsKey("window") && param1["window"]!=null && param2["window"]!=null
                        && ((JObject)param1["window"]).ContainsKey("handle") && ((JObject)param2["window"]).ContainsKey("handle")) {
                       //case1:window1==window2
                        //type:autoids
                        // bug
                        if(param1["window"]["handle"].ToString() == param2["window"]["handle"].ToString()){
                            JObject cur_window = new JObject();
                            cur_window.Add("type","autoids");
                            cur_window.Add("autoids",param1["window"]["autoids"]);
                            for(int i=0; i<min_iter_num; i++) { 
                                res[i].Add("window",cur_window);
                            }
                        }
                        //case2:window1!=window2
                        //type:record
                        else{
                            int cur_window_index =  topwindow_loop1_list.Count - 1;
                            while(cur_window_index >= 0){ //依次向前找,寻找相同window
                                if(topwindow_loop1_list[cur_window_index]!= null && ((JObject)topwindow_loop1_list[cur_window_index]).ContainsKey("handle")
                                   && topwindow_loop2_list[cur_window_index]!= null && ((JObject)topwindow_loop2_list[cur_window_index]).ContainsKey("handle")
                                   && param1["window"]["handle"].ToString() == topwindow_loop1_list[cur_window_index]["handle"].ToString() && param2["window"]["handle"].ToString() == topwindow_loop2_list[cur_window_index]["handle"].ToString()){
                                    //找到top_window：param1=loop1；param2=loop2，则进行参数迭代
                                    for(int i=0; i<min_iter_num; i++) { 
                                        JObject cur_window = new JObject();
                                        cur_window.Add("type","record");
                                        cur_window.Add("index",window_record_index+i);
                                        res[i].Add("window",cur_window);
                                    }
                                    window_tobe_record = cur_window_index;
                                    break;
                                }
                                cur_window_index -= 1;
                            }
                        }
                    }
                    return res;
                }
            }
            return new List<JObject>();
        }


        /// <summary>
        /// 找到ele1与ele2的最深公共祖先
        /// </summary>
        /// <param name="ele1"></param>
        /// <param name="ele2"></param>
        public static JObject get_DCA(JObject ele1, JObject ele2) {
            //数据不全，返回空
            if(ele1 == null || ele2 == null)
                return null;
            // 找DCA, todo: 层数不一样
            var parent1 = UITree.get_parent(ele1);//TreeWalker.ControlViewWalker.GetParent(ele1);
            var parent2 = UITree.get_parent(ele2);//TreeWalker.ControlViewWalker.GetParent(ele2);
            var child1 = ele1;
            var child2 = ele2;
            while (parent1 != null && parent2 != null 
                && !parent1["control_type"].Equals(ControlType.Window.ProgrammaticName) // 找到窗口层级
                && !parent2["control_type"].Equals(ControlType.Window.ProgrammaticName)
                && !UITree.equals(parent1, parent2)) {
                child1 = parent1;
                child2 = parent2;
                parent1 = UITree.get_parent(parent1);//TreeWalker.ControlViewWalker.GetParent(parent1);
                parent2 = UITree.get_parent(parent2);//TreeWalker.ControlViewWalker.GetParent(parent2);
            }
            //找DCA失败，返回空
            if (parent1 == null || parent2 == null || !UITree.equals(parent1, parent2)) {
                return null;
            }
            //找DCA成功，返回DCA
            return parent1;
        }


        /// <summary>
        /// 根据后缀名条件，从某层元素寻找符合条件的下一层元素
        /// </summary>
        /// <param name="ele_2last">某层元素</param>
        /// <param name="suffix">后缀名条件</param>
        public static List<JObject> get_last_element_from_suffix(JObject ele_2last, string suffix, JObject uitree1){
            List<JObject> res = new List<JObject>();
            //数据不全，返回空
            if(ele_2last == null || suffix == "")
                return res;
            //遍历下一层元素，逐一筛选
            JObject elementNode = UITree.get_fisrt_child(ele_2last);
            while (elementNode != null) {
                if(FileExplorer.get_suffix(elementNode) == suffix){
                    res.Add(elementNode);
                }
                elementNode = UITree.get_next_sibling(elementNode);
            }
            return res;
        }

        /// <summary>
        /// 根据两条路径间的interval，获取下一个迭代的顶层节点
        /// </summary>
        /// <param name="path1"></param>
        /// <param name="path2"></param>
        ///<param name="parent2"></param>
        public static JObject get_next_parent_from_interval(List<Tuple<int, string>> path1, List<Tuple<int, string>> path2, JObject parent2){
            //数据不足，返回空
            if(path1 == null || path2 == null || path1.Count == 0 || path2.Count == 0 || parent2 == null)
                return null;
            //计算interval
            int interval = path2[0].Item1 - path1[0].Item1;
            //寻找下一个parent
            var parent = parent2;
            for (int i = 0; i < interval; i++) {
                parent = UITree.get_next_sibling(parent);
            }
            return parent;
        }

        
         
        /// <summary>
        /// deprecated; for reference
        /// </summary>
        /// <param name="window"></param>
        /// <param name="window_info"></param>
        /// <returns></returns>
        public bool getWindowInfo(AutomationElement window, JObject window_info) {
            if (window == null) return false;
            JObject autoids = new JObject();
            //获取autoids
            string window_name = "";
            try {
                if (window != null)
                    window_name = window.GetCurrentPropertyValue(AutomationElement.NameProperty) as string; // todo: Managed Debugging Assistant:DistconnetedContext
            } catch (ElementNotAvailableException) { }
            autoids.Add("name", window_name);
            string window_autoid = "";
            try {
                if (window != null)
                    window_autoid = window.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string; // todo: Managed Debugging Assistant:DistconnetedContext
            } catch (ElementNotAvailableException) { }
            autoids.Add("autoid", window_autoid);
            string window_classname = "";
            try {
                if (window != null)
                    window_classname = window.GetCurrentPropertyValue(AutomationElement.ClassNameProperty) as string; // todo: Managed Debugging Assistant:DistconnetedContext
            } catch (ElementNotAvailableException) { }
            autoids.Add("classname", window_classname);
            //当文件为txt/edge/excel/file，额外获取信息
            try {
                if (window_name.Contains("txt")) {
                    var txt = new Txt(window);
                    window_info = txt.getInfo();
                } else if (window.Current.Name.Contains("edge")) {
                    var browser = new Browser(window);
                    window_info = browser.getElements();

                } else if (window.Current.Name.Contains("xlsx")) {
                    var excel = new Excel(window);
                    window_info = excel.getInfo();
                    /*   }else if (window.Current.Name.Contains("docx")) {
                          var word = new Word(window);
                          return word.getInfo();
                      } else if (window.Current.Name.Contains("pptx")) {
                          var ppt = new Ppt(window);
                          return ppt.getInfo();
                      */
                } else if (Process.GetProcessById(window.Current.ProcessId).ProcessName.Contains("explorer")) {
                    var file_explorer = new FileExplorer(window);
                    window_info = file_explorer.getInfo();
                }
            } catch {
            }

            window_info.Add("autoids", autoids);
            return true;
        }

    }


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


        public JObject getInfo() {
            if (txt == null) return null;
            JObject o = new JObject();
            o.Add("type", "txt");
            // 记事本名称
            o.Add("name", txt.Current.Name);


            // 记事本内容
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document);
            var document = txt.FindFirst(TreeScope.Children, condition);

            object patternObj;
            if (document.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {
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
    class FileExplorer {
        AutomationElement fileExplorer = null;
        public FileExplorer(AutomationElement _fileExplorer = null) {
            fileExplorer = _fileExplorer;
        }

        /// <summary>
        /// 获取当前可见的第一个本地文件夹窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getFileExplorer(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows) {
                Process p = Process.GetProcessById(window.Current.ProcessId);
                if (p.ProcessName.Contains("explorer")) {
                    fileExplorer = window;
                    return true;
                }
            }
            return false;
        }


        public bool isNULL() {
            return (fileExplorer == null);
        }


        public JObject getInfo() {
            if (fileExplorer == null) return null;
            JObject o = new JObject();
            o.Add("type", "file_explorer");
            // 当前文件夹名
            o.Add("name", fileExplorer.Current.Name);
            // 当前文件夹路径
            string path = "null";
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ProgressBar);
            var progressBar = fileExplorer.FindFirst(TreeScope.Descendants, condition);
            if (progressBar != null) {
                condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Pane);
                var pane = progressBar.FindFirst(TreeScope.Children, condition);
                if (pane != null) {
                    condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ToolBar);
                    var toolBar = pane.FindFirst(TreeScope.Children, condition);
                    if (toolBar != null) {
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
            if (filelist != null) {
                condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem);
                AutomationElementCollection children = filelist.FindAll(TreeScope.Children, condition);
                foreach (AutomationElement listitem in children) {
                    JObject item = new JObject();
                    //item.Add("name", listitem.Current.Name);
                    condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit);
                    AutomationElementCollection info = listitem.FindAll(TreeScope.Children, condition);
                    foreach (AutomationElement infoitem in info) {
                        object patternObj;
                        if (infoitem.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj)) {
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


        /// <summary>
        /// 找到元素的后缀名
        /// </summary>
        /// <param name="param">文件类型的图标</param>
        public static string get_suffix(JObject element){
            //信息全
            if(element !=null && element["name"] != null){
                //用.分割字符串，返回最后一个
                string ele_text = element["name"].ToString();
                string[] words = ele_text.Split('.');
                //case1：没有后缀
                if(words.Length == 1)
                    return "";
                //case2：有后缀
                return words[words.Length-1];
            }
            //信息不全，返回“”
            return "";
        }

        ///new
        public static string get_suffix(string ele_text){
            //用.分割字符串，返回最后一个
            string[] words = ele_text.Split('.');
            //case1：没有后缀
            if(words.Length == 1)
                return "";
            //case2：有后缀
            return words[words.Length-1];
        }

        /// <summary>
        /// 离线处理数据！
        /// 有后缀名条件时，获得文件在文件夹窗口中位于自上而下第几个
        /// </summary>
        /// <returns>从0开始</returns>
        public static int get_order_by_suffix_and_controltype(string key_suffix, string key_control_type, JObject file){
            int order = 0;
            JObject cur_ele = UITree.get_previous_sibling(file);
            //依次向前找同级元素，计算有多少个符合suffix和control_type条件
            while(cur_ele != null){
                if(get_suffix(cur_ele) == key_suffix && cur_ele["control_type"].ToString() == key_control_type)
                    order += 1;
                cur_ele = UITree.get_previous_sibling(cur_ele);
            }
            return order;
        }


        /// <summary>
        /// 离线处理数据！
        /// 无后缀名条件时，获得文件在文件夹窗口中位于自上而下第几个
        /// </summary>
        /// <returns>从0开始</returns>
        public static int get_order_by_controltype(string key_control_type, JObject file){
            int order = 0;
            JObject cur_ele = UITree.get_previous_sibling(file);
            //依次向前找同级元素，计算有多少个符合control_type条件
            while(cur_ele != null){
                if(cur_ele["control_type"].ToString() == key_control_type)
                    order += 1;
                cur_ele = UITree.get_previous_sibling(cur_ele);
            }
            return order;
        }

        /// <summary>
        /// 离线处理数据！
        /// 无后缀名条件时，获得文件在文件夹窗口中位于自上而下第几个
        /// </summary>
        /// <returns>从0开始</returns>
        public static bool iter_level_is_one(string path1, string path2){
            if(path1 == null || path2 == null) 
                return false;
            string[] path1_split = path1.Split(new string[]{"\\"}, StringSplitOptions.None);
            string[] path2_split = path2.Split(new string[]{"\\"}, StringSplitOptions.None);
            //数据不符合要求
            if(path1_split.Length <= 1 || path2_split.Length <= 1 || path1_split.Length != path2_split.Length)
                return false;
            //如果从倒数第二个分组开始每个分组均相等，则为1级迭代
            for(int i = path1_split.Length -2; i >=0; i-- ){
                //只要出现不相等，就是多级迭代
                if(path1_split[i] != path2_split[i])
                    return false;
            }
            return true;
        }
    }

    class Excel {
        AutomationElement excel = null;
        public Excel(AutomationElement _excel = null) {
            excel = _excel;
        }

        /// <summary>
        /// 获取当前可见的第一个excel窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getExcel(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows) {
                if (window.Current.Name.Contains("xlsx")) {
                    excel = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL() {
            return (excel == null);
        }

        public JObject getInfo() {
            if (excel == null) return null;
            JObject o = new JObject();
            o.Add("type", "excel");
            // excel名称
            o.Add("name", excel.Current.Name);
            // excel内容
            var condition1 = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem);
            var condition2 = new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty, true);
            Condition conditions = new AndCondition(condition1, condition2);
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
            if (grid_select != null) {
                if (grid_select.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj)) {
                    var valuePattern = (ValuePattern)patternObj;
                    JObject parent_first = new JObject();
                    try {
                        string autoid = grid_select.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string;
                        select_o.Add("pos", autoid);
                        parent_first.Add("autoid", autoid);

                    } catch {
                        select_o.Add("pos", "notfound");
                        parent_first.Add("autoid", "notfound");
                    }
                    try {
                        select_o.Add("value", valuePattern.Current.Value);
                    } catch {
                        select_o.Add("value", "notfound");
                    }
                    try {
                        string name = grid_select.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                        string classname = grid_select.GetCurrentPropertyValue(AutomationElement.ClassNameProperty) as string;
                        parent_first.Add("name", name);
                        parent_first.Add("classname", classname);
                    } catch {
                        parent_first.Add("name", "notfound");
                        parent_first.Add("classname", "notfound");
                    }
                    parent.Add(parent_first);
                    //回溯祖先信息
                    try {
                        AutomationElement cur = grid_select;
                        AutomationElement parent_cur;
                        while (true) {
                            if (cur == AutomationElement.RootElement) break;
                            TreeWalker walker = TreeWalker.ControlViewWalker;
                            parent_cur = walker.GetParent(cur);
                            if (parent_cur == null) break; // todo?
                            string autoid_parent = parent_cur.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty) as string;
                            string name_parent = parent_cur.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                            string class_parent = parent_cur.GetCurrentPropertyValue(AutomationElement.ClassNameProperty) as string;
                            JObject par = new JObject();
                            par.Add("autoid", autoid_parent);
                            par.Add("name", name_parent);
                            par.Add("classname", class_parent);
                            parent.Add(par);
                            cur = parent_cur;
                        }

                    } catch {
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


        /// <summary>
        /// 离线处理数据！
        /// 判断两个excel格子是否空白
        /// </summary>
        /// <returns> 0-都是空/1-一个空一个不空/2-都不空/</returns>
        public static int gird_is_blank(JObject ele1, JObject ele2){
            //信息全
            if(ele1 !=null && ele1["element"] != null &&  ((JObject)ele1["element"]).ContainsKey("text") && ele1["element"]["text"] != null
                && ele2 !=null && ele2["element"] != null &&  ((JObject)ele2["element"]).ContainsKey("text") && ele2["element"]["text"] != null){
                int count =0;
                if(ele1["element"]["text"].ToString() != "")
                    count += 1;
                if(ele2["element"]["text"].ToString() != "")
                    count += 1;
                return count;
            }
            //信息不全，返回1
            return 1;
        }

        /// <summary>
        /// 离线处理数据！
        /// 获取两个同层element的序号间隔
        /// </summary>
        public static int get_ele_interval(JObject ele1, JObject ele2){
            if(UITree.equals(ele1,ele2))
                return 0;
             else if(ele1 != null && ele2 != null){
                 var cur_ele = ele1;
                 int interval = 0;
                 while((!UITree.equals(cur_ele,ele2)) && cur_ele != null){
                    interval += 1;
                    cur_ele = UITree.get_next_sibling(cur_ele);
                 }
                 if(cur_ele != null)
                     return interval;
             }
             //获取失败，返回0
             return 0;
        }



        /// <summary>
        /// 离线处理数据！
        /// 获取两个element对应的sheet的序号间隔
        /// </summary>
        public static int get_sheet_interval(JObject ele1, JObject ele2){
            //数据不全，返回0
            if(ele1 == null || ele2 == null)
                return 0;
            //获得取sheet1、2
             var sheet1 = UITree.get_parent(UITree.get_parent(ele1));
             var sheet2 = UITree.get_parent(UITree.get_parent(ele2));
             return get_ele_interval(sheet1, sheet2);
        }

        /// <summary>
        /// 离线处理数据！
        /// 获取下一个sheet,获取不到则返回空
        /// </summary>
        public static JObject get_next_sheet(JObject cur_sheet, int interval){
            string sheet_str = cur_sheet["autoid"].ToString();
            int sheet_num = int.Parse(sheet_str.Remove(0,5)) + interval;
            string next_sheet_str = "Sheet" + sheet_num.ToString();
            JObject element = UITree.get_next_sibling(cur_sheet);
            while(element != null){
                if(element["autoid"] != null && element["autoid"].ToString() == next_sheet_str)
                    return element;
                element = UITree.get_next_sibling(element);
            }
            return null;
        }


        // <summary>
        /// 离线处理数据！
        /// 通过前两个坐标autoid，迭代出更多坐标autoid,如无返回null
        /// </summary>
        public static string get_last_autoid_from_coordinate(string position1, string position2, int iter_time){
            //找坐标规律
            int x1=(int)(System.Text.Encoding.ASCII.GetBytes(position1.Substring(0,1))[0]);
            int y1=Int32.Parse(position1.Remove(0,1));
            int x2=(int)(System.Text.Encoding.ASCII.GetBytes(position2.Substring(0,1))[0]);
            int y2=Int32.Parse(position2.Remove(0,1));
            //构造新autoid
            int new_x = x2 + (x2 - x1) * iter_time;
            int new_y = y2 + (y2 - y1) * iter_time;
            byte[] tmp = new byte[1];
            tmp[0] = (byte)(Convert.ToInt32(new_x));
            string new_x_str = Convert.ToString(System.Text.Encoding.ASCII.GetString(tmp));
            string new_y_str = new_y.ToString();
            string new_autoid = new_x_str + new_y_str;
            return new_autoid;
        }



        /// <summary>
        /// 离线处理数据！
        /// 根据坐标从倒数第二个元素开始，找到目标节点，如无返回null
        /// </summary>
        public static JObject get_last_element_from_coordinate(JObject parent, JObject ele1, JObject ele2, int iter_time){
             if(ele1 == null || ele1["autoid"] == null || ele2 == null || ele2["autoid"] == null)
                return null;
            string position1 = ele1["autoid"].ToString();
            string position2 = ele2["autoid"].ToString();
            string new_autoid = get_last_autoid_from_coordinate(position1,position2,iter_time);
            if(new_autoid == "") return null;
            //遍历寻找
            var child = UITree.get_fisrt_child(parent);
            while(child != null){
                if(child["autoid"].ToString() == new_autoid)
                    return child;
                child = UITree.get_next_sibling(child);
            }
            return null;
        }
    }


    class Word {
        AutomationElement word = null;
        public Word(AutomationElement _word = null) {
            word = _word;
        }

        /// <summary>
        /// 获取当前可见的第一个word窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getWord(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows) {
                if (window.Current.Name.Contains("docx")) {
                    word = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL() {
            return (word == null);
        }

        private string GetFontNameAttribute(AutomationElement targetTextElement) {
            string fontname = "";
            TextPattern textPattern = targetTextElement.GetCurrentPattern(TextPattern.Pattern) as TextPattern;
            if (textPattern == null) {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            }
            TextPatternRange[] textRanges;
            if (textPattern.SupportedTextSelection == SupportedTextSelection.None) {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            } else {
                textRanges = textPattern.GetSelection();
            }

            foreach (TextPatternRange textRange in textRanges) {
                Object textAttribute = textRange.GetAttributeValue(TextPattern.FontNameAttribute);
                if (textAttribute == TextPattern.MixedAttributeValue) {
                    // Returns MixedAttributeValue if the value of the
                    // specified attribute varies over the text range.
                    fontname += "Mixed fonts.";
                } else if (textAttribute == AutomationElement.NotSupported) {
                    fontname += "FontNameAttribute not supported by provider.";
                } else {
                    fontname += textAttribute.ToString();
                }
                fontname += "\n";
            }
            return fontname;
        }
        public string getInfo() {
            if (word == null) return "NULL";
            // word名称
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(word.Current.Name).Append(Environment.NewLine);
            // word内容
            var condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Custom);
            var pages = word.FindAll(TreeScope.Descendants, condition);  //grid_data 包含了拿到的所有表格内容
            object patternObj;
            if (pages != null) {
                foreach (AutomationElement page in pages) {
                    //Text
                    string page_num = page.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                    stringBuilder.Append(page_num).Append(":").Append("\r\n");
                    if (page.TryGetCurrentPattern(TextPattern.Pattern, out patternObj)) {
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

    class Ppt {
        AutomationElement ppt = null;
        public Ppt(AutomationElement _ppt = null) {
            ppt = _ppt;
        }

        /// <summary>
        /// 获取当前可见的第一个ppt窗口元素
        /// </summary>
        /// <returns></returns>
        public bool getPpt(UIElement ui) {
            var windows = ui.getVisibleWindowElements();
            foreach (AutomationElement window in windows) {
                if (window.Current.Name.Contains("pptx")) {
                    ppt = window;
                    return true;
                }
            }
            return false;
        }

        public bool isNULL() {
            return (ppt == null);
        }

        private string GetFontNameAttribute(AutomationElement targetTextElement) {
            string fontname = "";
            TextPattern textPattern = targetTextElement.GetCurrentPattern(TextPattern.Pattern) as TextPattern;
            if (textPattern == null) {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            }
            TextPatternRange[] textRanges;
            if (textPattern.SupportedTextSelection == SupportedTextSelection.None) {
                fontname = "Target control doesn't support TextPattern.";
                return fontname;
            } else {
                textRanges = textPattern.GetSelection();
            }

            foreach (TextPatternRange textRange in textRanges) {
                Object textAttribute = textRange.GetAttributeValue(TextPattern.FontNameAttribute);
                if (textAttribute == TextPattern.MixedAttributeValue) {
                    // Returns MixedAttributeValue if the value of the
                    // specified attribute varies over the text range.
                    fontname += "Mixed fonts.";
                } else if (textAttribute == AutomationElement.NotSupported) {
                    fontname += "FontNameAttribute not supported by provider.";
                } else {
                    fontname += textAttribute.ToString();
                }
                fontname += "\n";
            }
            return fontname;
        }
        public string getInfo() {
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
        public JObject getElements() {
            if (browser != null) {
                var document = getDocument();
                if (document != null) {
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
                    foreach (AutomationElement ele in elementCollection) {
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



}
