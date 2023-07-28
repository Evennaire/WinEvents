import os
import pandas as pd
import json
import time
import openpyxl
from openpyxl.drawing.image import Image

os.environ["OPENAI_API_KEY"] = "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"
# lab: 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

log_dir = "../bin/Debug/log/"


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


def text_process(text):
    if text == None:
        return ""
    text = text.replace("\r", "\n")
    if len(text) > 500:
        text = text.replace("\n", "").replace("\t", "")[:500]
    return text

def element2text(element): # id, type, name, text, description
    if "type" in element.keys():
        text = "<" + element["type"]
        if "text" in element.keys():
            text += " text=\"" + text_process(element["text"])
        if "name" in element.keys():
            text += "\" name=\"" + text_process(element["name"])
        if "description" in element.keys():
            text += "\" desc=" + json.dumps(element["description"], ensure_ascii=False)
        text += ">"
        return text
    else:
        return ""

def input2text(input):

    type = input["type"]
    param_dict = input["param"]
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
        "Move": "Move file.",
    }

    if type in type_map.keys():
        ret = type_map[type]

        if type == "Copy" or type == "Paste" or type == "Cut":
            return ret

        if "text" in param_dict and param_dict["text"] != "":
            text = param_dict["text"]
            ret += f" Text: \"{text_process(text)}\"."

        if "element" in param_dict:
            ret += " Element:"
            for element in param_dict["element"]:
                ret += f" {element2text(element)}"
            ret += "."

        if "url" in param_dict:
            ret += f" Url: {param_dict['url']}."
        if "keydata" in param_dict:
            ret += f" Key: {param_dict['keydata']}."

        return ret
    else:
        raise Exception(f"input type {type} not found")


class LogProcesser:
    def __init__(self, path, task_token):

        # 所有变量声明
        self.task_token = None
        self.task_dir = None
        self.data_filename = None
        self.gt_filename = None
        self.excel_filename = None

        self.inputs = []
        self.tasks = []
        self.outputs = []


        # 初始化
        dir = os.path.join(path, task_token)

        for f in os.listdir(dir):
            if f.endswith("_data.json"):
                self.data_filename = f
                self.excel_filename = f.replace("_data.json", ".xlsx")
            elif f == "gt.txt":
                self.gt_filename = f


        self.task_dir = dir
        self.task_token = task_token
        # print(self.task_token)
    
    def is_valid(self):
        if self.data_filename == None:
            print("log file not found")
            return False
        else:
            return True
    
    def has_gt(self):
        if self.data_filename == None or self.gt_filename == None:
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
        log_file_op = os.path.join(self.task_dir, self.data_filename)
        log_op = open(log_file_op, 'r', encoding='utf-8')
        log_op = json.load(log_op)

        self.inputs = log_op



    # def task_segment(self):
    #     gt_file = os.path.join(self.task_dir, self.gt_filename)
    #     gt = open(gt_file, 'r', encoding='utf-8').readlines()
    #     for i, line in enumerate(gt):
    #         print(line)
    #         info = line.split(" ")
    #         start = int(info[0].split("-")[0])
    #         end = int(info[0].split("-")[1]) # 闭区间
    #         task_token = info[1]
    #         relations = info[2:]

    #         # 解析relation
    #         relations_gt = []
    #         # example: 3=check(1,2)
    #         for relation in re.findall(r'(\d+)=(\w+)\((\d+)(,\d+)*\)', " ".join(relations)):
    #             # print(relation)
    #             pivot = int(relation[0])
    #             decision = relation[1]
    #             params = [int(i.strip(',')) for i in relation[2:] if i != '' and int(i.strip(',')) < pivot]

    #             # 过滤不在集合范围内的decision，以及参数不符合规范的decision
    #             if str(decision).lower() in Decisions and len(params) > 0:
    #                 relations_gt.append((pivot, decision, params))

    #         task = TaskGraph(self.inputs[start:end+1], task_token, relations_gt)
    #         self.tasks.append(task)


    def data2df(self, data):
        op_items = {
                    "index": [], 
                    #"timestamp": [],
                    "APP名称": [],
                    
                    "操作类型": [], 
                    "操作文本": [],
                    "操作元素类型": [], 
                    "操作元素文本": [], 
                    "操作元素信息": [], 
                    # "操作元素图像": [],
                    "keydata": [],
                    "url": [],
                    "操作元素2类型": [], 
                    "操作元素2文本": [], 
                    "操作元素2信息": [], 
                    # "操作元素2图像": [],
                    "窗口名称": [],
                    }
        for i, input in enumerate(data):
            index = i
            timestamp = 0
            type = input["type"]
            param = input["param"]
            process = ""
            title = ""

            window = input["top_window"] if "top_window" in input.keys() else {}
            if window != {}:
                process = window["process_name"] if "process_name" in window.keys() else ""
                title = window["title"] if "title" in window.keys() else ""

            
            text = param["text"] if "text" in param.keys() else ""
            element1 = param["element"][0] if "element" in param.keys() and len(param["element"]) > 0 else {}
            #element: type, info, text, xpath, bbox
            element1_type = element1["type"] if "type" in element1.keys() else ""
            element1_info = element1["name"] if "name" in element1.keys() else ""
            element1_text = element1["text"] if "text" in element1.keys() else ""
            element1_img = element1["img_path"] if "img_path" in element1.keys() else ""
            

            element2 = param["element"][0] if "element" in param.keys() and len(param["element"]) > 1 else {}
            element2_type = element2["type"] if "type" in element2.keys() else ""
            element2_info = element2["name"] if "name" in element2.keys() else ""
            element2_text = element2["text"] if "text" in element2.keys() else ""
            element2_img = element2["img_path"] if "img_path" in element2.keys() else ""

            
            keydata = param["keydata"] if "keydata" in param.keys() else ""
            url = param["url"] if "url" in param.keys() else ""


            op_items["index"].append(index)
            #op_items["timestamp"].append(str(timestamp))
            op_items["操作类型"].append(type)
            op_items["操作文本"].append(text)
            op_items["操作元素类型"].append(element1_type)
            op_items["操作元素信息"].append(element1_info)
            op_items["操作元素文本"].append(element1_text)
            # op_items["操作元素图像"].append(element1_img)
            op_items["操作元素2类型"].append(element2_type)
            op_items["操作元素2信息"].append(element2_info)
            op_items["操作元素2文本"].append(element2_text)
            # op_items["操作元素2图像"].append(element2_img)
            op_items["keydata"].append(keydata)
            op_items["APP名称"].append(process)
            op_items["窗口名称"].append(title)
            op_items["url"].append(url)
        return op_items


    # 操作输出到excel可视化
    def export_excel(self):
        op_items = self.data2df(self.inputs)

        df = pd.DataFrame(op_items)
        excel_path = os.path.join(self.task_dir, self.excel_filename)
        df.to_excel(excel_path, index=False)


        # # 元素图像
        # wb = openpyxl.load_workbook(excel_path)  # 打开excel工作簿
        # ws = wb.active  # 获取活跃工作表
        # image_column = "H"

        # for i, e in enumerate(ws[image_column], start=1):  # 取出第A列内容，从第二个算起
        #     print(e.value)
        #     if e.value != None:
        #         image_file_path = os.path.join(self.task_dir, str(e.value))  # 图片路径
        #         try:  # 因获取A列的第一行是标题，这里防止报错结束程序
        #             img = Image(image_file_path) # 获取图片
        #             if img.width > 120 or img.height > 60:
        #                 img.width, img.height = (120, 60)  # 设置图片大小
        #                 # 调整表格列宽和行高
        #                 ws.column_dimensions[image_column].width = 15  
        #                 ws.row_dimensions[i].height = 45
        #             else:
        #                 ws.column_dimensions[image_column].width = 15  
        #                 ws.row_dimensions[i].height = img.height / 4 *3
        #             ws.add_image(img, anchor=image_column + str(i))  # 插入对应单元格
        #             e.value = None
        #         except Exception as e:  
        #             print(e)
            
        # wb.save(excel_path)  # 保存


if __name__ == "__main__":

    # 找到最新的任务
    lists = [f for f in os.listdir(log_dir) if os.path.isdir(os.path.join(log_dir, f))]
    lists.sort(key=lambda fn: os.path.getctime(log_dir + "/" + fn))
    file = lists[-1]
    filelist = [file]
    # 或自定义要分析的任务名（文件夹名）
    # filelist = ["填表"] #, "search-1"]
    filelist = lists


    # extract task
    task_list = []
    for file in filelist:
        print(f"\n============== Process file {file}...")

        log = LogProcesser(log_dir, file)
        if log.is_valid():
            log.process_log_file()
            print(log.indexed_inputs())
            log.export_excel()

        # if log.has_gt():
        #     log.task_segment()
        #     task_list.extend(log.tasks)



    # print(f"Find {len(task_list)} tasks.")
    # if len(task_list) > 0:
    #     # validate
    #     tp, tn, fp, fn = 0, 0, 0, 0
    #     for task in task_list:
    #         print("\n~~~~~~~~~~~~~~~~~ Asking GPT for task " + task.task_token)
    #         print(task.indexed_inputs())

    #         gpt_res = task.ask_gpt()
    #         if gpt_res == None:
    #             continue
    #         task.parse_gptres(gpt_res)
    #         _tp, _tn, _fp, _fn = task.valid()
    #         tp += _tp
    #         tn += _tn
    #         fp += _fp
    #         fn += _fn

    #         # sleep for 2 second
    #         time.sleep(2)

    #     # calculate precision, recall, f1
    #     precision = tp / (tp + fp)
    #     recall = tp / (tp + fn)
    #     f1 = 2 * precision * recall / (precision + recall)
    #     print(f"precision: {precision}")
    #     print(f"recall: {recall}")
    #     print(f"f1: {f1}")


