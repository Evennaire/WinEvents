import os
import json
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

log_dir = "../bin/Debug/log/"

def gpt(prompt):
    # 由于主机无法使用proxy，改用web接口调用GPT

    url = "http://183.173.136.107:5005/chatgpt"

    data = {
        "prompt": prompt,
    }

    header = {"Content-Type": "multipart/form-data"}
    # 转换data数据的类型

    encode_data = encode_multipart_formdata(data)
    data = encode_data[0]
    header['Content-Type'] = encode_data[1]
    res = requests.post(url=url, headers=header, data=data)
    res = json.loads(res.content.decode('utf-8'))


    return res["payload"]['text']['data']



def text_process(text):
    text = text.replace("\r", "\n")
    if len(text) > 500:
        text = text.replace("\n", "").replace("\t", "")[:500]
    return text

def element_relation(element1, element2):
    #print("compare: \n" + str(element1) + "\n" + str(element2))
    pass


def param_template(param):
    param_text = {}
    if "element" in param.keys():
        if len(param["element"]["autoids"]) > 0:
            name = param["element"]["autoids"][0]["name"]
            type = param["element"]["autoids"][0]["control_type"]#.replace("ControlType.", "")
            param_text["element1"] = f"the {type} named \"{name}\""
            param_text["element1"] += f" with text \"{text_process(param['element']['text'])}\"" if "text" in param["element"].keys() and param["element"]["text"] != "" else " without text"
        else:
            param_text["element1"] = ""

    if "from_element" in param.keys():
        if len(param["to_element"]["autoids"]) > 0:
            name = param["from_element"]["autoids"][0]["name"]
            type = param["from_element"]["autoids"][0]["control_type"]#.replace("ControlType.", "")
            param_text["element1"] = f"the {type} named {name}"
            
            if len(param["to_element"]["autoids"]) > 0:
                name = param["to_element"]["autoids"][0]["name"]
                type = param["to_element"]["autoids"][0]["control_type"]#.replace("ControlType.", "")
                param_text["element2"] = f"the {type} named {name}"
            else:
                param_text["element2"] = param_text["element1"]
        else:
            param_text["element1"] = ""
            param_text["element2"] = ""

    if "element_chrome" in param.keys():
        node_name = param["element_chrome"]["nodeName"]
        text = param["element_chrome"]["text"] if "text" in param["element_chrome"].keys() else ""
        value = param["element_chrome"]["value"] if "value" in param["element_chrome"].keys() else ""
        param_text["element1"] = f"the web node {node_name}"
        text = text_process(text)
        value = text_process(value)
        if text != "" and value != "":
            param_text["element1"] += f" with text {text} and value {value}"
        elif text != "":
            param_text["element1"] += f" with text {text}"
        elif value != "":
            param_text["element1"] += f" with value {value}"
        if "XPath" in param["element_chrome"].keys():
            param_text["element1"] += f" with XPath {param['element_chrome']['XPath']}"

    if "window" in param.keys():
        title = param["window"]["title"] if param["window"]["title"] != "" else param["window"]["autoids"][0]["name"]
        process = param["window"]["process_name"]
        param_text["window"] = f"the window of process {process} named \"{title}\""

    if "text" in param.keys():
        param_text["text"] = text_process(param["text"])

    if "url" in param.keys():
        param_text["url"] = param["url"]
    
    if "keydata" in param.keys():
        param_text["keydata"] = param["keydata"]

    return param_text


def input_template(op):
    type = op["type"]
    param = op["param"] if "param" in op.keys() else {}
    param_text = param_template(param)
    # print(param_text)
    type_map = {
        "Click": "Click. Parameter: {element1}.",
        "RightClick": "Right click. Parameter: {element1}.",
        "DoubleClick": "Double click. Parameter: {element1}.",
        "TextInput": "Input text. Parameter: \"{text}\" in {element1}.",
        "WindowFocusChange": "Switch window. Parameter: {window}.",
        "Copy": "Copy.",
        "Paste": "Paste.",
        "Save": "Save.",
        "NewTab": "Open a new tab.",
        "UpdateTab": "Update the web url. Parameter: {url}.",
        "WindowOpen": "Open file. Parameter: {element1}.",
        "MultiSelect": "Select multiple elements. Parameter: from {element1} to {element2}.",
        "Drag": "Drag. Parameter: from {element1} to {element2}.",
        "FunctionKey": "Press. Parameter: {keydata} key.",
        "Enter": "Press. Parameter: Enter key.",
        "WindowClose": "Close window.",
    }

    if type in type_map.keys():
        try:
            text = type_map[type].format(**param_text)
        except:
            text = type_map[type]
        
        return text
    else:
        raise Exception(f"input type {type} not found")

def get_pivot_element(op):
    type = op["type"]
    param = op["param"] if "param" in op.keys() else {}

    pivot_element = param["element"] if "element" in param.keys() else {}
    if "text" in param.keys():
        pivot_element["text"] = param["text"]
    
    if "element_chrome" in param.keys():
        pivot_element = param["element_chrome"]

    return pivot_element

def process_element(_element): # type, uitext, bbox, text
    if _element == {}: return {}
    element = _element.copy()
    processed_element = {}
    if "autoids" in element.keys() and len(element["autoids"]) > 0:
        autoid = element["autoids"][0]
        element.update(autoid)
    
    if "control_type" in element.keys(): 
        processed_element["type"] = element["control_type"]#.replace("ControlType.", "")
        processed_element["uitext"] = element["name"]# + " " + element["classname"] + " " + element["autoid"]
        processed_element["bbox"] = (element["left"], element["right"], element["top"], element["bottom"])

        if "text" in element.keys():
            processed_element["text"] = element["text"]
    elif "XPath" in element.keys():
        node_name = element["nodeName"]
        text = element["text"] if "text" in element.keys() else ""
        value = element["value"] if "value" in element.keys() else ""
        xpath = element['XPath']
        processed_element["type"] = "html node " + node_name
        processed_element["uitext"] = xpath
        processed_element["bbox"] = (element["left"], element["right"], element["top"], element["bottom"])
        if text != "":
            processed_element["text"] = text
        elif value != "":
            processed_element["text"] = value
        else:
            processed_element["text"] = ""
    return processed_element

def element2text(element):
    return str(element["type"]) + " " + element["uitext"] + " with text \"" + element["text"] + "\"" if element["text"] != "" else str(element["type"]) + " " + element["uitext"] + " without text"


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


def process_log_file(dir):
    op_filename = None
    ui_filename = None
    for f in os.listdir(dir):
        if f.endswith("_op.json"):
            op_filename = f
        elif f.endswith("_uitree.json"):
            ui_filename = f

    if op_filename == None or ui_filename == None:
        print("log file not found")
        return None

    oi_pairs = []
    inputs = []
    params = []
    outputs = []
    log_file_op = os.path.join(dir, op_filename)
    log_op = open(log_file_op, 'r', encoding='utf-8')
    log_op = json.load(log_op)

    log_file_ui = os.path.join(dir, ui_filename)
    log_ui = open(log_file_ui, 'r', encoding='utf-8')
    log_ui= json.load(log_ui)

    ui_leaves_last = []

    for i, op in enumerate(log_op):
        print("===== " + str(i))

        # 生成input
        print(op["event_index"])
        input_nl = input_template(op)
        print(input_nl)
        inputs.append(input_nl)
        pivot_element = process_element(get_pivot_element(op))
        print(pivot_element)
        for previous_param in params:
            ui_relation = element_relation(previous_param, pivot_element)
            #print(ui_relation)

        params.append(pivot_element)

        # 找到对应ui(简易版本)
        event_index = int(op["event_index"])

        output_ui = None
        for i, ui in enumerate(log_ui):
            if ui["event_index"] == event_index:
                output_ui = ui
                break
            elif ui["event_index"] > event_index:
                break

        if output_ui is None and len(log_ui) > 0:
            i = i - 1 if i > 0 and ui["event_index"] > event_index else i
            output_ui = log_ui[i]
        
        if output_ui is not None:

            print(output_ui["event_index"])

            # 生成output
            output_ui = output_ui["uitree"]
            ui_leaves = output_process(output_ui)
            if ui_leaves == None:
                ui_leaves = []
            outputs.append(ui_leaves)

            #ui_leaves_last = merge_output(ui_leaves_last, ui_leaves)

            #print([element2text(leaf) for leaf in ui_leaves])
            
            # ui_new, ui_changed = compare_change(ui_leaves_last, ui_leaves)
            # print(ui_new, ui_changed)

            ui_leaves_last = ui_leaves
            

            # for ui in log_ui:
            #     print(ui["event_index"])
            #     print(ui["uitree"]["type"])

    return inputs




# === langchain ===
"""

llm = OpenAI(
    model_name="text-davinci-003", 
    n=2, 
    best_of=2,
    temperature=0.5,
    max_tokens=300,
    top_p=1.0,
    frequency_penalty=0.0,
    presence_penalty=0.0,
)

examples = [
    {"output": "A form", "input": "textinput in B3", "relation": "related"},
    {"output": "A form", "input": "close the window", "relation": "no relation"},
    {"output": "Search results", "input": "Click the first result", "relation": "related"},
    {"output": "Search results", "input": "Click the search bar", "relation": "no relation"},
]

example_formatter_template = "\
Output: {output}
Input: {input}
Relation: {relation}\n
"

example_prompt = PromptTemplate(
    input_variables=["output", "input", "relation"],
    template=example_formatter_template,
)

example_selector = LengthBasedExampleSelector(
    examples=examples, 
    example_prompt=example_prompt,
    # maximum length that the formatted examples should be
    max_length=800,
)

dynamic_prompt = FewShotPromptTemplate(
    example_selector=example_selector,
    example_prompt=example_prompt,
    prefix="Classify the relation between the screen output and the user's next input as no relation, or related:\n\n",
    suffix="Output: {output}\nInput:{input}\nRelation:",
    input_variables=["output", "input"],
    example_separator="\n\n",
)
prompt = dynamic_prompt.format(output="Search Results", input="Click another window")
print(prompt)

token_num = llm.get_num_tokens(prompt)
print(token_num)
res = llm(
    prompt,
    stop=["input:", "output:", "relation:","\n"],
)
print(res)




# === openai api ===

openai.api_key = os.getenv("OPENAI_API_KEY")
# print(openai.Model.list())

prompt_file = os.path.join(os.path.dirname(__file__), 'prompt.txt')
prompt = open(prompt_file, 'r', encoding='utf-8').read().strip()
print(prompt)


response = openai.Completion.create(
    model='text-davinci-003',
    prompt=prompt,
    temperature=0.5,
    max_tokens=300,
    top_p=1.0,
    frequency_penalty=0.0,
    presence_penalty=0.0,
    stop=["input:", "output:", "\n"],
)

print(response.choices[0].text)


"""






class TaskGraph:
    relations = []
    def ask_gpt(self, prompt):


        # llm = OpenAI(
        #     model_name="text-davinci-003", 
        #     n=2, 
        #     best_of=2,
        #     temperature=0.5,
        #     max_tokens=800,
        #     top_p=1.0,
        #     frequency_penalty=0.0,
        #     presence_penalty=0.0,
        # )

        # print(llm.get_num_tokens(prompt))
        # response = llm(prompt)


        response = gpt(prompt)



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

        return response
    


    def parse_gptres(self, res):
        print(res)
        return res


if __name__ == "__main__":

    # 找到最新的任务
    lists = [f for f in os.listdir(log_dir) if os.path.isdir(os.path.join(log_dir, f))]
    lists.sort(key=lambda fn: os.path.getctime(log_dir + "/" + fn))
    file = lists[-1]
    filelist = [file]
    # 或自定义要分析的任务名（文件夹名）
    filelist = ["search-0", "search-1"]


    for file in filelist:
        print("Process task {file}...")

        res = process_log_file(os.path.join(log_dir, file))

        if res == None:
            exit()

        prompt_file = os.path.join(os.path.dirname(__file__), 'prompt.txt')
        prompt = open(prompt_file, 'r', encoding='utf-8').read().strip()
        prompt += "\n"
        # prompt = ""
        # print(prompt)

        # prompt = "Here is a sequence of user actions:\n"
        for i, input in enumerate(res):
            prompt += f"{i}. {input}\n"

        prompt += "\nOutput:\n"

        print(prompt)

        task_graph = TaskGraph()
        gpt_res = task_graph.ask_gpt(prompt)
        task_graph.parse_gptres(gpt_res)
        print(task_graph.relations)
        


    
