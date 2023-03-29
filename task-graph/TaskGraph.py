import os
import json
import re
import openai
from langchain.llms import OpenAI
from langchain import PromptTemplate, FewShotPromptTemplate
from langchain.prompts.example_selector import LengthBasedExampleSelector
import chatgpt_wrapper
from chatgpt_wrapper import ChatGPT
from chatgpt_wrapper.config import Config
os.environ["OPENAI_API_KEY"] = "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"
# lab: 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
from urllib3 import encode_multipart_formdata
import requests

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

    # llm = OpenAI(
    #     model_name="text-davinci-003", 
    #     n=2, 
    #     best_of=2,
    #     temperature=0.5,
    #     max_tokens=800,
    #     top_p=1.0,
    #     frequency_penalty=0.0,
    #     presence_penalty=0.0,
    # )\
    # print(llm.get_num_tokens(prompt))
    # response = llm(prompt)

    # openai.api_key = os.getenv("OPENAI_API_KEY")
    # response = openai.ChatCompletion.create(
    #     model="gpt-3.5-turbo", 
    #     messages=[{"role": "user", "content": prompt}]
    # )
    # print(response)

    # bot = ChatGPT()
    # config = Config()
    # config.set('chat.model', 'gpt4')
    # response = bot.ask(prompt)

    

    
    # 由于主机无法使用proxy，改用web接口调用GPT

    url = "http://183.173.137.241:5005/chatgpt"

    data = {
        "prompt": prompt,
    }

    header = {"Content-Type": "multipart/form-data"}
    # 转换data数据的类型

    encode_data = encode_multipart_formdata(data)
    data = encode_data[0]
    header['Content-Type'] = encode_data[1]
    res = requests.post(url=url, headers=header, data=data)
    content = res.content.decode('utf-8')
    # print(content)
    res = json.loads(content)


    return res["payload"]['text']['data']





# ===== input processing =====


def text_process(text):
    if text == None:
        return ""
    text = text.replace("\r", "\n")
    if len(text) > 500:
        text = text.replace("\n", "").replace("\t", "")[:500]
    return text


def get_param_dict(param): # element: type, info, text, xpath, bbox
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

    if "window" in param.keys() and param["window"] is dict and "autoids" in param["window"].keys() and len(param["window"]["autoids"]) > 0:
        title = param["window"]["title"] if param["window"]["title"] != "" else param["window"]["autoids"][0]["name"]
        process = param["window"]["process_name"]
        param_dict["window"] = f"the window of process {process} named \"{title}\""

    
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
    type = op["type"]
    param = op["param"] if "param" in op.keys() else {}
    param_dict = get_param_dict(param)
    return {"type": type, "param": param_dict, "op_json": op}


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
    element = _element.copy()
    processed_element = {}
    if "autoids" in element.keys() and len(element["autoids"]) > 0:
        autoid = element["autoids"][0]
        element.update(autoid)
    

    if "control_type" in element.keys(): 
        processed_element["type"] = element["control_type"]#.replace("ControlType.", "")
        processed_element["info"] = element["name"]# + " " + element["classname"] + " " + element["autoid"]
        processed_element["xpath"] = ""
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
    if uitree["type"] == "accessibility":
        print(uitree["name"])
        leaves = []
        parse_tree(uitree, leaves)
        # print(leaves)
        return leaves
    elif uitree["type"] == "dom":
        print(uitree["root_info"]["nodeName"])
        #print(uitree)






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

        self.inputs = []
        self.tasks = []


        # 初始化
        dir = os.path.join(path, task_token)

        for f in os.listdir(dir):
            if f.endswith("_op.json"):
                self.op_filename = f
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
            # print("===== " + str(i))
            # print(op["event_index"])

            # 生成input
            input = get_input_dict(op)
            input["index"] = i # 记录每个op的index，便于把gpt生成结果的index和原本的index对应起来进行比对
            self.inputs.append(input)



            ### 对ui context进行处理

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
            #     print(output_ui["event_index"])
            #     # 生成output
            #     output_ui = output_ui["uitree"]
            #     ui_leaves = output_process(output_ui)
            #     if ui_leaves == None:
            #         ui_leaves = []
            #     outputs.append(ui_leaves)

            #     
            #     # ui_leaves_last = merge_output(ui_leaves_last, ui_leaves)
            #     # ui_new, ui_changed = compare_change(ui_leaves_last, ui_leaves)
            #     # print(ui_new, ui_changed)
            #     ui_leaves_last = ui_leaves

    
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
