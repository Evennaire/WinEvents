import json
# First networkx library is imported 
# along with matplotlib
import networkx as nx
import matplotlib.pyplot as plt
import numpy as np

import matplotlib as mpl
mpl.rcParams['font.sans-serif'] = ["SimHei"]
mpl.rcParams["axes.unicode_minus"] = False

# Defining a Class
class GraphVisualization:
   
    def __init__(self):
          
        # visual is a list which stores all 
        # the set of edges that constitutes a
        # graph
        self.visual = []
          
    # addEdge function inputs the vertices of an
    # edge and appends it to the visual list
    def addEdge(self, a, b):
        temp = [a, b]
        self.visual.append(temp)
          
    # In visualize function G is an object of
    # class Graph given by networkx G.add_edges_from(visual)
    # creates a graph with a given list
    # nx.draw_networkx(G) - plots the graph
    # plt.show() - displays the graph
    def visualize(self):
        G = nx.DiGraph()
        G.add_edges_from(self.visual)
        nx.draw_networkx(G)
        plt.show()

# Driver code
G = GraphVisualization()


operation_cnt = {}
ops = []
op_datas = []
tokens = []

log = json.load(open('log_汇总.json', encoding="utf-8"))
for i, operation in enumerate(log):
    op = operation["type"]
    if "operation" in operation.keys():
        op = operation["operation"]
    
    if op in operation_cnt.keys():
        operation_cnt[op] += 1
    else:
        operation_cnt[op] = 1


    '''
    if last_op_token >= 0:
        G.addEdge(last_op_token, op_token)
    last_op_token = op_token
    '''

    
    print(i, op)
    
    data = None
    if "data" in operation.keys() and operation["data"] != "":
        data = operation["data"]
    elif "element" in operation.keys() and "text" in operation["element"].keys():
        data = operation["element"]["text"]
    if data != None:
        print("\tdata:\t", data)

    ops.append(op)
    
    op_datas.append((op, data))


print(operation_cnt)
op_sort = sorted(operation_cnt.items(), key=lambda i:i[1], reverse=True)
op_dict = {v[0]:i for i, v in enumerate(op_sort)}
print(op_dict)


for op in ops:
    tokens.append(op_dict[op])

# G.visualize()


# 找峰值
max_op = len(op_dict)
idxs = []
while(len(idxs) < 2):
    idxs = []
    max_op -= 1
    for i, token in enumerate(tokens):
        if token == max_op:
            idxs.append(i)

print(idxs)
loop1_top = idxs[0]
loop2_top = idxs[1]

print("".join([str(i) for i in tokens]))



interval = loop2_top - loop1_top
max_same_cnt = 0
max_left_len = None
for left_len in range(0, interval):
    # start -- loop1_top -- loop_end -- loop2_top -- end
    # left_len: 不包括top
    # right_len: 包括top
    # end是开区间
    start = loop1_top - left_len
    loop_end = loop2_top - left_len
    right_len = loop_end - loop1_top
    end = loop2_top + right_len

    if start < 0 or end > len(tokens):
        continue

    left1 = op_datas[start:loop1_top]
    left2 = op_datas[loop_end:loop2_top]
    right1 = op_datas[loop1_top+1:loop_end]
    right2 = op_datas[loop2_top+1:end]


    def same_cnt(list1, list2):
        cnt = 0
        for item in list1:
            if item in list2:
                cnt += 1
        return cnt

    print("left_len =", left_len)
    same_cnt_all = same_cnt(left1, left2) + same_cnt(right1, right2)
    print(same_cnt_all)
    if same_cnt_all >= max_same_cnt:
        max_left_len = left_len
        max_same_cnt = same_cnt_all


start = loop1_top - max_left_len
loop_end = loop2_top - max_left_len
right_len = loop_end - loop1_top
end = loop2_top + right_len

for i in range(len(op_datas[start:loop_end])):
    print(op_datas[start:loop_end][i], "\t", op_datas[loop_end:end][i])
    #print()

plt.plot(range(len(tokens)), tokens)
# for i in range(len(op_datas)):
#     plt.text(i-0.5, tokens[i]-0.1, op_datas[i][1])
plt.scatter(loop1_top, tokens[loop1_top])
plt.scatter(loop2_top, tokens[loop2_top])
plt.scatter([start, loop_end, end], [len(op_dict)]*3)
plt.show()