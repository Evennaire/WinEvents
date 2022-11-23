import glob
import json
import matplotlib.pyplot as plt
import numpy as np
import pandas as pd
import sys
import os

import matplotlib as mpl
mpl.rcParams['font.sans-serif'] = ["SimHei"]
mpl.rcParams["axes.unicode_minus"] = False

operation_cnt = {}
ops = []
op_params = []
tokens = []
actions_dict = []

THRESHOLD = 0.4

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

    ops.append(op)
    op_params.append((op, param))





    # visualize
    element = param["element"]["autoids"][0]["autoid"] if ("element" in param.keys() and len(param["element"]["autoids"]) > 0)else None
    element_chrome = param["element_chrome"] if "element_chrome" in param.keys() else None
    if element_chrome:
        # element_chrome.pop("XPath")
        # element_chrome.pop("top")
        # element_chrome.pop("bottom")
        # element_chrome.pop("left")
        # element_chrome.pop("right")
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
# print(df)

df.to_excel('log_bg.xlsx', index=False)













# todo: 看能不能直接判断能否进行参数泛化
def calc_similarity(op1, param1, op2, param2):
    if op1 != op2:
        return 0

    if param1.keys() != param2.keys():
        return 0
    if "element" in param1.keys() and "element" in param2.keys():
        if param1["element"] == param2["element"]:
            return 1
        if "autoids" in param1["element"].keys() and "autoids" in param2["element"].keys():
            if len(param1["element"]["autoids"]) > 0 and len(param2["element"]["autoids"]) > 0:
                cnt = 0
                if param1["element"]["autoids"][0]["controltype"] == param2["element"]["autoids"][0]["controltype"]:
                    cnt += 1
                if param1["element"]["autoids"][0]["autoid"] == param2["element"]["autoids"][0]["autoid"]:
                    cnt += 1
                if param1["element"]["autoids"][0]["name"] == param2["element"]["autoids"][0]["name"]:
                    cnt += 1
                if param1["element"]["autoids"][0]["classname"] == param2["element"]["autoids"][0]["classname"]:
                    cnt += 1
                return cnt / 4
            else:
                return 0

    if "element_chrome" in param1.keys() and "element_chrome" in param2.keys():
        element1 = param1["element_chrome"]
        element2 = param2["element_chrome"]
        same_cnt = 0
        for key in element1.keys():
            if key in element2.keys():
                if element1[key] == element2[key]:
                    same_cnt += 1
        list1 = list(element1.keys())
        list2 = list(element2.keys())
        list1.extend(list2)
        sim = same_cnt / len(set(list1))
        if sim < THRESHOLD:
            xpath1 = element1["XPath"].split("/")
            xpath2 = element2["XPath"].split("/")
            len1 = len(xpath1)
            len2 = len(xpath2)
            same_cnt = 0
            for i in range(len1):
                if i < len2:
                    if xpath1[i] == xpath2[i]:
                        same_cnt += 1
            if same_cnt == min(len1, len2) or same_cnt == max(len1, len2) - 1:
                return 1
            else:
                return 0
        else:
            return sim
    
    if op1 == op2 and op1 == "WindowFocusChange":
        if param1["window"]["title"] == param2["window"]["title"]:
            return 1
        if param1["window"]["process_name"] == param2["window"]["process_name"] and param1["window"]["process_name"] == "chrome":
            return 1
        else:
            return 0

    if op1 == op2:
        return 1

    return 0




# 计算相似度矩阵
leng = len(op_params)
similarity_matrix = np.zeros((leng, leng))

for i in range(leng):
    for j in range(i + 1, leng):
        similarity_matrix[i][j] = calc_similarity(op_params[i][0], op_params[i][1], op_params[j][0], op_params[j][1])
        # print(similarity_matrix[i][j])


df = pd.DataFrame(similarity_matrix)
# print(df)

#df.to_excel('log_sim.xlsx', index=False)


# =======================================================================


# DFS
# 1.从最后一个操作i开始，与前面所有操作j进行比较，过滤相似度小于阈值的操作，剩下的作为候选的迭代1配对操作
# 2.选择其中一个配对j，加入循环集
# 3.向前找操作，重复1
# 4.直到找到循环集合中涉及的迭代1的最大操作后的操作停止。

def dfs(last_index, loop, similarity_matrix, loops):
    # print(last_index, loop)
    if last_index < 0 or (len(loop) > 0 and last_index <= max([item[1] for item in loop])):
        # print(loop)
        loops.append(loop.copy())
        return

    flag = False
    j_max = min([item[1] for item in loop])-1 if len(loop) > 0 else last_index
    for j in range(j_max, -1, -1):
        if similarity_matrix[j][last_index] > THRESHOLD:
            flag = True
            loop.append([last_index, j])
            dfs(last_index - 1, loop, similarity_matrix, loops)
            loop.remove([last_index, j])
    # if flag == False:
    #     dfs(last_index - 1, loop, similarity_matrix)


def start_dfs():
    loops = []
    for last_index in range(leng-1, -1, -1):
        loop = []
        dfs(last_index, loop, similarity_matrix, loops)
    
    for loop in loops:
        
        score = 0
        for pair in loop:
            score += similarity_matrix[pair[1]][pair[0]]
        print(loop, score)


def start_dp():
    dp_sim = {}
    dp_result = {}
    for i in range(-1, leng):
        for j in range(i, leng):
            dp_sim[(i,j)] = 0
            dp_result[(i,j)] = []


    #dp = np.zeros((leng, leng))
    for i in range(leng):
        for j in range(i+1, leng):
            if similarity_matrix[i][j] > THRESHOLD and \
                (len(dp_result[(i-1,j-1)]) == 0 or i < min([item[1] for item in dp_result[(i-1,j-1)]])) and \
                (len(dp_result[(i-1,j-1)]) == 0 or i > max([item[0] for item in dp_result[(i-1,j-1)]])) and \
                (len(dp_result[(i-1,j-1)]) == 0 or j > max([item[1] for item in dp_result[(i-1,j-1)]])):
                dp_sim[(i,j)] = similarity_matrix[i][j] + dp_sim[(i-1,j-1)]
                dp_result[(i,j)] = dp_result[(i-1,j-1)].copy()
                dp_result[(i,j)].append([i,j])
            else:
                dp_sim[(i,j)] = max(dp_sim[(i-1,j)], dp_sim[(i,j-1)])
                dp_result[(i,j)] = dp_result[(i-1,j)].copy() if dp_sim[(i-1,j)] > dp_sim[(i,j-1)] else dp_result[(i,j-1)].copy()
    print(dp_sim)
    print(dp_result)

def start_dp_all():
    dp_sim = {}
    dp_result = {}
    dp_results = {}
    for i in range(-1, leng):
        for j in range(i, leng):
            dp_sim[(i,j)] = 0
            dp_result[(i,j)] = []
            dp_results[(i,j)] = []


    #dp = np.zeros((leng, leng))
    for i in range(leng):
        for j in range(i+1, leng):

            if similarity_matrix[i][j] > THRESHOLD:
                for last_res in dp_results[(i-1,j-1)]:
            
                    if  (i < min([item[1] for item in last_res])) and \
                        (i > max([item[0] for item in last_res])) and \
                        (j > max([item[1] for item in last_res])):
                        new_res = last_res.copy()
                        new_res.append([i,j])
                        dp_results[(i,j)].append(new_res)

                # add self
                dp_results[(i,j)].append([[i,j]])
            else:
                # merge i-1,j and i,j-1
                dp_results[(i,j)] = dp_results[(i-1,j)].copy()
                for item in dp_results[(i,j-1)]:
                    if item not in dp_results[(i,j)]:
                        dp_results[(i,j)].append(item)

    print(dp_results[(49, 50)])


def dp_bounded(last_pair):
    # boundary
    i_max = last_pair[0] - 1
    j_max = last_pair[1] - 1
    i_min = 0
    j_min = last_pair[0] + 1


    dp_sim = {}
    dp_result = {}
    for i in range(-1, leng):
        for j in range(i, leng):
            dp_sim[(i,j)] = 0
            dp_result[(i,j)] = []


    #dp = np.zeros((leng, leng))
    for i in range(i_max, i_min - 1, -1):
        for j in range(j_max, j_min -1, -1):
            
            if similarity_matrix[i][j] > THRESHOLD:
                dp_sim[(i,j)] = similarity_matrix[i][j] + dp_sim[(i+1,j+1)]
                dp_result[(i,j)] = dp_result[(i+1,j+1)].copy()
                dp_result[(i,j)].append([i,j])
            else:
                dp_sim[(i,j)] = max(dp_sim[(i+1,j)], dp_sim[(i,j+1)])
                dp_result[(i,j)] = dp_result[(i+1,j)].copy() if dp_sim[(i+1,j)] > dp_sim[(i,j+1)] else dp_result[(i,j+1)].copy()
    print()
    print()
    print()
    print()
    print(last_pair)
    # print(dp_sim)
    dp_sim_rank_list = sorted(dp_sim.items(), key=lambda x: x[1], reverse=True)
    print(dp_sim_rank_list[:15])
    print(dp_result[dp_sim_rank_list[12][0]])
    

    return


last_index = 49

for i in range(0, last_index):
    if similarity_matrix[i][last_index] > THRESHOLD:
        # mark i, last_index as the last pair and dp
        dp_bounded((i, last_index))

        