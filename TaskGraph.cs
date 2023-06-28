using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    public static class TaskGraph {
        public static JObject build_graph(JArray data_arr, JArray dependencies, string defined_task_type="") {
            // 判断任务结构
            string task_type = "normal";

            JArray operations = new JArray(data_arr);
            for (int i = 0; i < operations.Count; i++) {
                JObject op_data = operations[i] as JObject;
                int index = i + 1;
                // 如果index是某一个dependency的input，且不是任何dependencies的output，则是slot
                // 如果是slot，而且判断为一个循环任务，而且op_data["param"]里有"element"且op_data["param"]["element"][0]["list"]中有内容，不为空，则为iterable

                bool isSlot = false;
                foreach (var dependency in dependencies) {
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
                foreach (var dependency in dependencies) {
                    int outputIndex = (int)dependency["output"];
                    if (outputIndex == index) {
                        isSlot = false;
                    }
                }


                bool isIterable = false;
                if (isSlot && ((JObject)op_data["param"]).ContainsKey("element")) {
                    JObject element_list = op_data["param"]["element"][0]["list"] as JObject;
                    if (element_list != null && element_list.HasValues) {
                        isIterable = true;
                    }
                }

                if (isIterable) {
                    op_data["param_type"] = "iterable";
                    task_type = "iterable";
                } else if (isSlot) {
                    op_data["param_type"] = "slot";
                } else {
                    op_data["param_type"] = "normal";
                }
            }

            if (defined_task_type != "") {
                task_type = defined_task_type;
            }


            JObject graph = new JObject() {
                { "type", task_type },
                { "operations", operations },
                { "dependencies", dependencies },
            };
            return graph;
        }
    }
}
