import json
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd

data = [['Google',10],['Runoob',12],['Wiki',13]]


import matplotlib as mpl
mpl.rcParams['font.sans-serif'] = ["SimHei"]
mpl.rcParams["axes.unicode_minus"] = False

operation_cnt = {}
ops = []
op_params = []
tokens = []
actions_dict = []

log = json.load(open('log_bg.json', encoding="utf-8"))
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

    element = param["element"] if "element" in param.keys() else None
    to_element = param["to_element"] if "to_element" in param.keys() else None
    from_element = param["from_element"] if "from_element" in param.keys() else None
    window = param["window"] if "window" in param.keys() else None
    text = param["text"] if "text" in param.keys() else None
    url = param["url"] if "url" in param.keys() else None

    actions_dict.append([i, op, timestamp, top_window, element, to_element, from_element, window, text, url])
    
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


df = pd.DataFrame(actions_dict, columns=['index','op', 'timestamp_s', 'top_window', 'element', 'to_element', 'from_element', 'window', 'text', 'url'])
print(df)

df.to_excel('log_bg.xlsx', index=False)