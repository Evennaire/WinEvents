import glob
import json
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd
import sys
import os

data = [['Google',10],['Runoob',12],['Wiki',13]]


import matplotlib as mpl
mpl.rcParams['font.sans-serif'] = ["SimHei"]
mpl.rcParams["axes.unicode_minus"] = False

operation_cnt = {}
ops = []
op_params = []
tokens = []
actions_dict = []

filename = 'log_bg.json'
if len(sys.argv) > 1:
    filename = sys.argv[1]
else:
    # 找log文件夹里最新的op.json
    list_of_files = glob.glob('../bin/Debug/log/*_op.json') # * means all if need specific format then *.csv
    filename = max(list_of_files, key=os.path.getctime)
    print(filename)

    # print(os.listdir("../bin/Debug/log/"))
    # filename = max(os.listdir("../bin/Debug/log/"), key=os.path.getctime)
    # print(filename)


log = json.load(open(filename, encoding="utf-8"))
for i, operation in enumerate(log):
    timestamp = float(operation["timestamp_ms"]) / 1000.0
    op = operation["operation"] if "operation" in operation.keys() else operation["type"]
    param = operation["param"]
    top_window = operation["top_window"]["process_name"] if operation.get("top_window") else None

    # 建立op对应token
    if op in operation_cnt.keys():
        operation_cnt[op] += 1
    else:
        operation_cnt[op] = 1
    
    print(f"{i}\t{op}\t{top_window}\t{param.keys()}")

    element = param["element"]["autoids"][0]["autoid"] if ("element" in param.keys() and len(param["element"]["autoids"]) > 0)else None
    element_chrome = param["element_chrome"] if "element_chrome" in param.keys() else None
    if element_chrome:
        element_chrome.pop("XPath")
        element_chrome.pop("top")
        element_chrome.pop("bottom")
        element_chrome.pop("left")
        element_chrome.pop("right")
        # nodeName, class, value, type, text
        info_list = ["nodeName", "class", "value", "type", "text"]
        element_chrome = " \n".join([element_chrome.get(info, "") for info in info_list])
        #element_chrome = " ".join([str(i) for i in element_chrome.values()])
    to_element = param["to_element"] if "to_element" in param.keys() else None
    from_element = param["from_element"] if "from_element" in param.keys() else None
    window = param["window"]["title"] if "window" in param.keys() else None
    text = param["text"] if "text" in param.keys() else None
    url = param["url"] if "url" in param.keys() else None

    actions_dict.append([i, timestamp, op,  top_window, element, element_chrome, text, url, to_element, from_element,  window])
    
    ops.append(op)
    op_params.append((op, param))


print(operation_cnt)
op_sort = sorted(operation_cnt.items(), key=lambda i:i[1], reverse=True)
op_dict = {v[0]:i for i, v in enumerate(op_sort)}
print(op_dict)


for op in ops:
    tokens.append(op_dict[op])




# plt.plot(range(len(tokens)), tokens)
# # for i in range(len(op_datas)):
# #     plt.text(i-0.5, tokens[i]-0.1, op_datas[i][1])
# plt.scatter(loop1_top, tokens[loop1_top])
# plt.scatter(loop2_top, tokens[loop2_top])
# plt.scatter([start, loop_end, end], [len(op_dict)]*3)
# plt.show()


df = pd.DataFrame(actions_dict, columns=['index','timestamp_s', 'op', 'top_window', 'element', 'element_chrome', 'text', 'url', 'to_element', 'from_element', 'window'])
print(df)

df.to_excel('log_bg.xlsx', index=False)