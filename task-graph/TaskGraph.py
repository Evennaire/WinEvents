import os
import json
import re
import time
import openai
import pandas as pd
from langchain.llms import OpenAI
from langchain import PromptTemplate, FewShotPromptTemplate
from langchain.prompts.example_selector import LengthBasedExampleSelector
os.environ["OPENAI_API_KEY"] = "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"
# lab: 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

Decisions = [
    "same",
    "relate",
    "summarize",
    "compare",
    "translate",
    "format",
    "expand",
    "answer",
    "sum"
]


def gpt(prompt):
    llm = OpenAI()
    prompt_len = llm.get_num_tokens(prompt)
    if prompt_len > 4096:
        print("prompt too long: " + str(prompt_len))
        return None

    openai.api_key = os.getenv("OPENAI_API_KEY")
    response = openai.ChatCompletion.create(
        model="gpt-3.5-turbo", 
        messages=[{"role": "user", "content": prompt}]
    ).choices[0].message.content


    return response





# ===== input processing =====


def text_process(text):
    if text == None:
        return ""
    text = text.replace("\r", "\n")
    if len(text) > 500:
        text = text.replace("\n", "").replace("\t", "")[:500]
    return text


# param: element1, element2, window, text, url, keydata
# element: type, info, text, xpath, bbox
def get_param_dict(param): 
    param_dict = {}
    if "element" in param.keys() and param["element"] is not None:
        if "autoids" in param["element"].keys() and len(param["element"]["autoids"]) > 0:
            param_dict["element1"] = process_element(param["element"])

        else:
            param_dict["element1"] = {}

    if "from_element" in param.keys():
        if len(param["to_element"]["autoids"]) > 0:
            param_dict["element1"] = process_element(param["from_element"])
            
            if len(param["to_element"]["autoids"]) > 0:
                param_dict["element2"] = process_element(param["to_element"])
            else:
                param_dict["element2"] = param_dict["element1"]
        else:
            param_dict["element1"] = {}
            param_dict["element2"] = {}

    if "element_chrome" in param.keys():
        param_dict["element1"] = process_element(param["element_chrome"])

    if "window" in param.keys() and type(param["window"]) is dict and "autoids" in param["window"].keys() and len(param["window"]["autoids"]) > 0:
        
        title = param["window"]["title"] if param["window"]["title"] != "" else param["window"]["autoids"][0]["name"]
        process = param["window"]["process_name"]
        param_dict["window"] = {"process": process, "title": title}#f"process {process} named \"{title}\""

    
    # 优先看text_append
    if "text_append" in param.keys() and param["text_append"] != "":
        param_dict["text"] = text_process(param["text_append"])
    elif "text" in param.keys():
        param_dict["text"] = text_process(param["text"])
    

    if "url" in param.keys():
        param_dict["url"] = param["url"]
    
    if "keydata" in param.keys():
        param_dict["keydata"] = param["keydata"]

    return param_dict


def get_input_dict(op):
    op_type = op["type"]
    timeArray = time.localtime(float(op["timestamp_ms"]/1000)) 
    timestamp = time.strftime("%Y-%m-%d %H:%M:%S", timeArray)
    param = op["param"] if "param" in op.keys() else {}
    param_dict = get_param_dict(param)

    # 提取窗口信息
    if "top_window" in op.keys() and type(op["top_window"]) is dict and "autoids" in op["top_window"].keys() and len(op["top_window"]["autoids"]) > 0:
        
        title = op["top_window"]["title"] if op["top_window"]["title"] != "" else op["top_window"]["autoids"][0]["name"]
        process = op["top_window"]["process_name"]
    else:
        title = ""
        process = ""

    return {"type": op_type, "timestamp": timestamp, "param": param_dict, "op_json": op, "process": process, "title": title}


# from input_dict to natural language
def input2text(input_dict):
    type = input_dict["type"]
    param_dict = input_dict["param"]
    # print(param_dict)


    # type_map = {
    #     "Click": "Click. Parameter: {element1}.",
    #     "RightClick": "Right click. Parameter: {element1}.",
    #     "DoubleClick": "Double click. Parameter: {element1}.",
    #     "TextInput": "Input text. Parameter: \"{text}\" in {element1}.",
    #     "WindowFocusChange": "Switch window. Parameter: {window}.",
    #     "Copy": "Copy.",
    #     "Paste": "Paste.",
    #     "Save": "Save.",
    #     "NewTab": "Open a new tab.",
    #     "UpdateTab": "Update the web url. Parameter: {url}.",
    #     "WindowOpen": "Open file. Parameter: {element1}.",
    #     "MultiSelect": "Select multiple elements. Parameter: from {element1} to {element2}.",
    #     "Drag": "Drag. Parameter: from {element1} to {element2}.",
    #     "FunctionKey": "Press. Parameter: {keydata} key.",
    #     "Enter": "Press. Parameter: Enter key.",
    #     "WindowClose": "Close window.",
    # }
        # try:
        #     text = type_map[type].format(**param_text)
        # except:
        #     text = type_map[type]
        
        # return text

    type_map = {
        "Click": "Click.",
        "RightClick": "Right click.",
        "DoubleClick": "Double click.",
        "TextInput": "Input text.",
        "WindowFocusChange": "Switch window.",
        "Copy": "Copy.",
        "Paste": "Paste.",
        "Cut": "Cut.",
        "Save": "Save.",
        "NewTab": "Open a new tab.",
        "UpdateTab": "Update the web url.",
        "CloseTab": "Close the tab. ",
        "WindowOpen": "Open file.",
        "MultiSelect": "Select multiple elements.",
        "Drag": "Drag.",
        "FunctionKey": "Press.",
        "Enter": "Press.",
        "WindowClose": "Close window.",
        "SwitchTab": "Switch tab.",
        "SelectText": "Select text.",
    }

    if type in type_map.keys():
        ret = type_map[type]

        if type == "Copy" or type == "Paste" or type == "Cut":
            return ret

        if "text" in param_dict and param_dict["text"] != "":
            text = param_dict["text"]
            ret += f" Text: \"{text}\"."
        elif "element1" in param_dict and "text" in param_dict["element1"] and param_dict["element1"]["text"] != "":
            text = param_dict["element1"]["text"]
            ret += f" Text: \"{text}\"."

        if "element1" in param_dict:
            element = element2text(param_dict['element1'])
            ret += f" Element: {element}."
        
        if "url" in param_dict:
            ret += f" Url: {param_dict['url']}."
        if "keydata" in param_dict:
            ret += f" Key: {param_dict['keydata']}."
        if "window" in param_dict:
            ret += f" Window: {param_dict['window']}."

        return ret
    else:
        raise Exception(f"input type {type} not found")

def input2textonly(input_dict):
    type = input_dict["type"]
    param_dict = input_dict["param"]

    ret = ""

    if type == "Copy" or type == "Paste" or type == "Cut":
        return ret

    if "text" in param_dict and param_dict["text"] != "":
        text = param_dict["text"]
        ret = f"\"{text}\"."
    elif "element1" in param_dict and "text" in param_dict["element1"] and param_dict["element1"]["text"] != "":
        text = param_dict["element1"]["text"]
        ret = f"\"{text}\"."

    return ret


def process_element(_element): # type, info, text, xpath, bbox
    if _element == {}: return {}
    if _element == None: return {}
    element = _element.copy()
    processed_element = {}
    if "autoids" in element.keys() and len(element["autoids"]) > 0:
        autoid = element["autoids"][0]
        element.update(autoid)
    

    if "control_type" in element.keys():
        processed_element["type"] = element["control_type"].replace("ControlType.", "")
        processed_element["info"] = element["name"]# + " " + element["classname"] + " " + element["autoid"]
        processed_element["xpath"] = element["autoids"] if "autoids" in element.keys() else []
        processed_element["bbox"] = (element["left"], element["right"], element["top"], element["bottom"])
        processed_element["text"] = element["text"] if "text" in element.keys() else ""



    elif "XPath" in element.keys():
        node_name = element["nodeName"]
        text = element["text"] if "text" in element.keys() else ""
        value = element["value"] if "value" in element.keys() else ""
        xpath = element['XPath']
     

        processed_element["type"] = "html node " + node_name
        processed_element["info"] = ""
        processed_element["xpath"] = xpath
        processed_element["bbox"] = (element["left"], element["right"], element["top"], element["bottom"])
        if text != "":
            processed_element["text"] = text
        elif value != "":
            processed_element["text"] = value
        else:
            processed_element["text"] = ""

    if "text" in processed_element.keys():
        processed_element["text"] = text_process(processed_element["text"])
    return processed_element

def element2text(element):
    if "type" in element.keys():
        text = element["type"]
        if "info" in element.keys():
            text += " " + element["info"]
        return text
    else:
        return ""






# ===== output processing =====

def parse_tree(node, leaves):
    if "children" not in node.keys() or len(node["children"]) == 0:
        if 1: #node["text"] != "":
            element = process_element(node)
            leaves.append(element)
    else:
        for child in node["children"]:
            parse_tree(child, leaves)

def merge_output(output1, output2):
    return set(output1).union(set(output2))


def compare_change(leaves1, leaves2):
    # print("compare "+ str(leaves1) + str(leaves2))
    leaves_new = []
    leaves_changed = []
    for leaf2 in leaves2:
        if leaf2[0] not in [leaf1[0] for leaf1 in leaves1]:
            leaves_new.append(leaf2)
        else:
            if leaf2[1] != [leaf1[1] for leaf1 in leaves1 if leaf1[0] == leaf2[0]][0]:
                leaves_changed.append(leaf2)
    return leaves_new, leaves_changed
    
def output_process(uitree):
    # print(f"token_num: {llm.get_num_tokens(str(uitree))}") # 10w ~ 18w
    if "type" not in uitree.keys():
        return None
    if uitree["type"] == "accessibility": # windows 系统 无障碍信息
        print(uitree["name"])
        leaves = []
        parse_tree(uitree, leaves)
        # print(leaves)
        return uitree
    elif uitree["type"] == "dom": # web html 网页信息
        print(uitree["root_info"]["nodeName"])



class TaskGraph:
    def __init__(self, inputs, task_token, relations_gt):
        # 所有变量声明
        self.inputs = inputs
        self.task_token = task_token
        self.relations_gt = relations_gt

        self.relations = []

    def indexed_inputs(self):
        text = ""
        for i, input in enumerate(self.inputs):
            input_nl = input2textonly(input)
            if input_nl != "":
                text += f"{i}. {input_nl}\n"
        return text

    def ask_gpt(self):
        prompt_file = os.path.join(os.path.dirname(__file__), 'prompt.txt')
        prompt = open(prompt_file, 'r', encoding='utf-8').read().strip()
        prompt += "\n"

        # prompt = "Here is a sequence of user actions:\n"
        prompt += self.indexed_inputs()
        prompt += "\nOutput:\n"

        # print(prompt)
        response = gpt(prompt)

        return response
    



    def parse_gptres(self, res):
        print(res)

        # 标准生成
        if "results are:" in res:
            res = res.split("results are")[1]
            # print(res)

            for relation in re.findall(r'(\d+)=(\w+)\((\d+)(,\d+)*\)', res.replace(" ", "")):
                print(relation)
                pivot = int(relation[0])
                decision = str(relation[1]).lower()
                params = [int(i.strip(',')) for i in relation[2:] if i != '' and int(i.strip(',')) < pivot]

                # print(str(decision).lower())
                # 过滤不在集合范围内的decision，以及参数不符合规范的decision，以及y不是textinput的操作
                if decision in Decisions and len(params) > 0 and self.inputs[pivot]["type"] == "TextInput":
                    self.relations.append((pivot, decision, params))
        else:
            # 没生成完，继续生成
            pass
        
        return res
    
    def valid(self):
        # print(self.relations)

        # 生成的relation涉及的op编号需要到inputs里找到对应index进行修正
        fixed_relations = []
        for predicted_relation in self.relations:
            pivot = predicted_relation[0]
            decision = predicted_relation[1]
            params = predicted_relation[2]


            pivot = self.inputs[pivot]["index"]
            params = [self.inputs[param]["index"] for param in params]
            fixed_relations.append((pivot, decision, params))
    
        print("predict: " + str(fixed_relations))
        print("groundt: " + str(self.relations_gt))

        # 计算precision, recall, f1
        tp, tn, fp, fn = 0, 0, 0, 0
        for relation in fixed_relations:
            if relation in self.relations_gt:
                tp += 1
            else:
                fp += 1
        for relation in self.relations_gt:
            if relation not in fixed_relations:
                fn += 1
        tn = len(self.relations_gt) - tp # todo:总样本数量是多少？

        return tp, tn, fp, fn




class LogProcesser:
    def __init__(self, path, task_token):

        # 所有变量声明
        self.task_token = None
        self.task_dir = None
        self.op_filename = None
        self.ui_filename = None
        self.gt_filename = None
        self.excel_filename = None

        self.inputs = []
        self.tasks = []
        self.outputs = []


        # 初始化
        dir = os.path.join(path, task_token)

        for f in os.listdir(dir):
            if f.endswith("_op.json"):
                self.op_filename = f
                self.excel_filename = f.replace("_op.json", ".xlsx")
            elif f.endswith("_uitree.json"):
                self.ui_filename = f
            elif f == "gt.txt":
                self.gt_filename = f


        self.task_dir = dir
        self.task_token = task_token
        # print(self.task_token)
    
    def is_valid(self):
        if self.op_filename == None or self.ui_filename == None:
            print("log file not found")
            return False
        else:
            return True
    
    def has_gt(self):
        if self.op_filename == None or self.ui_filename == None or self.gt_filename == None:
            print("gt file not found")
            return False
        else:
            return True

    def indexed_inputs(self):
        text = ""
        for i, input in enumerate(self.inputs):
            input_nl = input2text(input)
            text += f"{i}. {input_nl}\n"
        return text


    def process_log_file(self):
        log_file_op = os.path.join(self.task_dir, self.op_filename)
        log_op = open(log_file_op, 'r', encoding='utf-8')
        log_op = json.load(log_op)

        log_file_ui = os.path.join(self.task_dir, self.ui_filename)
        log_ui = open(log_file_ui, 'r', encoding='utf-8')
        log_ui= json.load(log_ui)

        # outputs = []
        # ui_leaves_last = []

        for i, op in enumerate(log_op): # 每个op生成一个dict
            # 生成input
            input = get_input_dict(op)
            input["index"] = i # 记录每个op的index，便于把gpt生成结果的index和原本的index对应起来进行比对
            self.inputs.append(input)

            print(str(i), end=". ")
            # print(op["event_index"])
            print(input2text(input))


            # # 处理UI
            # # 找到对应ui(简易版本)
            # event_index = int(op["event_index"])

            # output_ui = None
            # for i, ui in enumerate(log_ui):
            #     if ui["event_index"] == event_index:
            #         output_ui = ui
            #         break
            #     elif ui["event_index"] > event_index:
            #         break

            # if output_ui is None and len(log_ui) > 0:
            #     i = i - 1 if i > 0 and ui["event_index"] > event_index else i
            #     output_ui = log_ui[i]

            
            # if output_ui is not None:
            #     print("UI index: " + str(output_ui["event_index"]))
            #     # 生成output
            #     output_ui = output_ui["uitree"]
            #     ui_leaves = output_process(output_ui)
            #     if ui_leaves == None:
            #         ui_leaves = []
            #     self.outputs.append(output_ui)

            #     if "element1" in input["param"].keys():
            #         get_ui_info(input["param"]["element1"], output_ui)

                
            #     # ui_leaves_last = merge_output(ui_leaves_last, ui_leaves)
            #     # ui_new, ui_changed = compare_change(ui_leaves_last, ui_leaves)
            #     # print(ui_new, ui_changed)
            #     # ui_leaves_last = ui_leaves

    def task_segment(self):
        gt_file = os.path.join(self.task_dir, self.gt_filename)
        gt = open(gt_file, 'r', encoding='utf-8').readlines()
        for i, line in enumerate(gt):
            print(line)
            info = line.split(" ")
            start = int(info[0].split("-")[0])
            end = int(info[0].split("-")[1]) # 闭区间
            task_token = info[1]
            relations = info[2:]

            # 解析relation
            relations_gt = []
            # example: 3=check(1,2)
            for relation in re.findall(r'(\d+)=(\w+)\((\d+)(,\d+)*\)', " ".join(relations)):
                # print(relation)
                pivot = int(relation[0])
                decision = relation[1]
                params = [int(i.strip(',')) for i in relation[2:] if i != '' and int(i.strip(',')) < pivot]

                # 过滤不在集合范围内的decision，以及参数不符合规范的decision
                if str(decision).lower() in Decisions and len(params) > 0:
                    relations_gt.append((pivot, decision, params))

            task = TaskGraph(self.inputs[start:end+1], task_token, relations_gt)
            self.tasks.append(task)

    # 操作输出到excel可视化
    def export_excel(self):
        op_items = {"index": [], 
                    "timestamp": [],
                    "APP名称": [],
                    "窗口名称": [],
                    "操作类型": [], 
                    "操作文本": [],
                    "操作元素类型": [], 
                    "操作元素信息": [], 
                    "操作元素文本": [], 
                    # "操作元素xpath": [], 
                    # "操作元素bbox": [],
                    "keydata": [],
                    "url": [],
                    "操作元素2类型": [], 
                    "操作元素2信息": [], 
                    "操作元素2文本": [], 
                    # "操作元素2xpath": [], 
                    # "操作元素2bbox": []
                    }
        for input in self.inputs:
            index = input["index"]
            timestamp = input["timestamp"]
            type = input["type"]
            param = input["param"]

            window = param["window"] if "window" in param.keys() else {}
            if window != {}:
                process = window["process"] if "process" in window.keys() else ""
                title = window["title"] if "title" in window.keys() else ""
            else:
                process = input["process"] if "process" in input.keys() else ""
                title = input["title"] if "title" in input.keys() else ""

            
            
            text = param["text"] if "text" in param.keys() else ""
            element1 = param["element1"] if "element1" in param.keys() else {}
            #element: type, info, text, xpath, bbox
            element1_type = element1["type"] if "type" in element1.keys() else ""
            element1_info = element1["info"] if "info" in element1.keys() else ""
            element1_text = element1["text"] if "text" in element1.keys() else ""
            element1_xpath = element1["xpath"] if "xpath" in element1.keys() else ""
            element1_bbox = element1["bbox"] if "bbox" in element1.keys() else ""
            

            element2 = param["element2"] if "element2" in param.keys() else {}
            element2_type = element2["type"] if "type" in element2.keys() else ""
            element2_info = element2["info"] if "info" in element2.keys() else ""
            element2_text = element2["text"] if "text" in element2.keys() else ""
            element2_xpath = element2["xpath"] if "xpath" in element2.keys() else ""
            element2_bbox = element2["bbox"] if "bbox" in element2.keys() else ""

            
            keydata = param["keydata"] if "keydata" in param.keys() else ""
            url = param["url"] if "url" in param.keys() else ""


            op_items["index"].append(index)
            op_items["timestamp"].append(str(timestamp))
            op_items["操作类型"].append(type)
            op_items["操作文本"].append(text)
            op_items["操作元素类型"].append(element1_type)
            op_items["操作元素信息"].append(element1_info)
            op_items["操作元素文本"].append(element1_text)
            # op_items["操作元素xpath"].append(element1_xpath)
            # op_items["操作元素bbox"].append(element1_bbox)
            op_items["操作元素2类型"].append(element2_type)
            op_items["操作元素2信息"].append(element2_info)
            op_items["操作元素2文本"].append(element2_text)
            # op_items["操作元素2xpath"].append(element2_xpath)
            # op_items["操作元素2bbox"].append(element2_bbox)
            op_items["keydata"].append(keydata)
            op_items["APP名称"].append(process)
            op_items["窗口名称"].append(title)
            op_items["url"].append(url)

        df = pd.DataFrame(op_items)
        excel_path = os.path.join(self.task_dir, self.excel_filename)
        df.to_excel(excel_path, index=False)
