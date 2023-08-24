using Newtonsoft.Json.Linq;
using Sunny.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    public static class TaskGraph {

        // 校验任务设置是否正确
        public static bool check_task(JArray operations, JArray dependencies_normal, JArray dependencies_iterable, string defined_task_type) {
            if (defined_task_type == "iter") {
                // 1.如果是循环任务，检查循环次数
                if (get_iter_time(operations) == -1) {
                    return false;
                }
            }

            // 2. 检查是否有未设置的slot参数
            foreach (JObject op in operations) {
                if (op["param_type"].ToString() == "slot") {
                    // 选择参数
                    JObject param = op["param"] as JObject;
                    if (!op.ContainsKey("slot_value")) {
                        return false;
                    }
                    JObject slot_value = op["slot_value"] as JObject;

                    if (param.ContainsKey("text")) {// 参数是Text
                        if (slot_value.ContainsKey("text") && slot_value["text"].ToString() != "") {

                        } else {
                            return false;
                        }
                    } else { // 参数是Element
                        if (slot_value.ContainsKey("element") 
                            && slot_value["element"] is JArray
                            && (slot_value["element"] as JArray).Count > 0) {

                        } else {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        // 获取合法循环次数，不合法返回-1
        public static int get_iter_time(JArray operations) {
            int iter_time = -1;
            bool has_iter_op = false;
            foreach (JObject operation in operations) {
                
                if (operation["param_type"].ToString() == "iter") {
                    if (!((JObject)operation["param"]).ContainsKey("element") 
                        || ((JArray)operation["param"]["element"]).Count == 0) {
                        Console.WriteLine("循环操作不含元素参数");
                        return -1;
                    }
                    has_iter_op = true;
                    int op_iter_time = -1;
                    bool has_iter_element = false;
                    JArray elements = operation["param"]["element"] as JArray;
                    foreach (JObject element in elements) {
                        JObject list = element["list"] as JObject;
                        if (list.ContainsKey("direction") && list["direction"].ToString() != "none") {
                            has_iter_element = true;
                            string direction = list["direction"].ToString();
                            if (list.ContainsKey(direction) && list[direction].HasValues) {
                                JArray siblings = list[direction]["siblings"] as JArray;
                                int element_iter_time = 0;
                                foreach (JObject sibling in siblings) {
                                    if (sibling["selected"].ToString() == "true") {
                                        element_iter_time += 1;
                                    }
                                }

                                if (op_iter_time > 0 && element_iter_time != op_iter_time) {
                                    Console.WriteLine("操作内多个元素循环次数不同");
                                    return -1;
                                } else {
                                    op_iter_time = element_iter_time;
                                }
                            } else {
                                Console.WriteLine("某个元素循环方向数据缺失");
                                return -1;
                            }
                        }
                    }

                    if (!has_iter_element) {
                        Console.WriteLine("循环操作未包含循环元素");
                        return -1;
                    }

                    if (iter_time > 0 && op_iter_time != iter_time) {
                        Console.WriteLine("多个操作循环次数不同");
                        return -1;
                    } else {
                        iter_time = op_iter_time;
                    }

                }
            }
            if (!has_iter_op) {
                Console.WriteLine("未找到循环操作");
                return -1;
            }

            if (iter_time < 1) {
                Console.WriteLine("循环次数不合法");
                return -1;
            }
            return iter_time;
        }

        public static JObject build_graph(JArray data_arr, JArray dependencies_normal, JArray dependencies_iterable, string defined_task_type="") {
            
            string task_type = "normal";
            JArray operations = new JArray(data_arr);
            // 自动判断任务结构
            if (defined_task_type == "") {
                bool hasIter = false;
                for (int i = 0; i < operations.Count; i++) {
                    JObject op_data = operations[i] as JObject;
                    int index = i + 1;

                    // 判断iterable固有属性
                    bool isIterable = false;
                    if (((JObject)op_data["param"]).ContainsKey("element")) {
                        JObject element_list = op_data["param"]["element"][0]["list"] as JObject;
                        if (element_list != null && element_list.HasValues) {
                            isIterable = true;
                        }
                    }

                    List<string> non_iterable = new List<string>() {
                        Operation.Copy.ToString(),
                        Operation.Cut.ToString(),
                        Operation.Paste.ToString(),
                        Operation.TextInput.ToString(),
                    };

                    if (non_iterable.Contains(op_data["type"].ToString())) {
                        isIterable = false;
                    }

                    if (isIterable) {
                        op_data["iterable"] = "true";
                    } else {
                        op_data["iterable"] = "false";
                    }




                    // 如果该节点是任何Semantic dependencies的input且不为任何Semantic dependencies的output，则是slot
                    // 如果是slot且iterable，则为iterative
                    /*
                    bool isSlot = false;
                    foreach (var dependency in dependencies_normal) {
                        if (dependency["type"].ToString() == "Structure") {
                            continue;
                        }

                        JArray inputs = (JArray)dependency["inputs"];

                        bool isInput = false;
                        foreach (var item in inputs) {
                            if ((int)item == index) {
                                isInput = true;
                                break;
                            }
                        }
                        if (isInput) {
                            isSlot = true;
                            break;
                        }
                    }
                    */
                    bool isSlot = false;
                    bool isIter = false;
                    if (op_data.ContainsKey("standard")) {
                        isSlot = op_data["standard"].ToString() == "false";
                    }
                    // 排除所有dependency的output
                    JArray current_dependencies = dependencies_normal;
                    if (hasIter) current_dependencies = dependencies_iterable;
                    foreach (var dependency in current_dependencies) {
                        if (op_data["type"].ToString() == "TextInput") {
                            if (dependency["type"].ToString() == "Structure") {
                                continue;
                            } else {
                                Console.WriteLine(dependency);
                            }
                        } else {
                            if (dependency["type"].ToString() == "Structure" &&
                            dependency["additional"].ToString() == "same window") {
                                continue;
                            }
                        }
                        
                        int outputIndex = (int)dependency["output"];
                        if (outputIndex == index) {
                            isSlot = false;
                        }
                    }

                    if (isSlot && isIterable) {
                        isIter = true;
                        hasIter = true;
                    }

                    if (isIter) {
                        op_data["param_type"] = "iter";
                    } else if (isSlot) {
                        op_data["param_type"] = "slot";
                    } else {
                        op_data["param_type"] = "normal";
                    }

                }

                if (hasIter) {
                    task_type = "iter";
                }

            } else {
                // 手动调整任务结构
                task_type = defined_task_type;
            }


            JObject graph = new JObject() {
                { "type", task_type },
                { "operations", operations },
                { "dependencies", dependencies_normal },
                { "dependencies_iterable", dependencies_iterable }
            };
            return graph;
        }
    }
}
