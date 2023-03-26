import os
import json
import time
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
from TaskGraph import TaskGraph, LogProcesser

log_dir = "../bin/Debug/log/"

if __name__ == "__main__":

    # 找到最新的任务
    lists = [f for f in os.listdir(log_dir) if os.path.isdir(os.path.join(log_dir, f))]
    lists.sort(key=lambda fn: os.path.getctime(log_dir + "/" + fn))
    file = lists[-1]
    filelist = [file]
    # 或自定义要分析的任务名（文件夹名）
    # filelist = ["yjm-3"] #, "search-1"]
    # filelist = lists


    # extract task
    task_list = []
    for file in filelist:
        print(f"\n============== Process file {file}...")

        log = LogProcesser(log_dir, file)
        if log.is_valid():
            log.process_log_file()
            print(log.indexed_inputs())

        if log.has_gt():
            log.task_segment()
            task_list.extend(log.tasks)



    print(f"Find {len(task_list)} tasks.")
    if len(task_list) > 0:
        # validate
        tp, tn, fp, fn = 0, 0, 0, 0
        for task in task_list:
            print("\n~~~~~~~~~~~~~~~~~ Asking GPT for task " + task.task_token)
            print(task.indexed_inputs())

            gpt_res = task.ask_gpt()
            if gpt_res == None:
                continue
            task.parse_gptres(gpt_res)
            _tp, _tn, _fp, _fn = task.valid()
            tp += _tp
            tn += _tn
            fp += _fp
            fn += _fn

            # sleep for 2 second
            time.sleep(2)

        # calculate precision, recall, f1
        precision = tp / (tp + fp)
        recall = tp / (tp + fn)
        f1 = 2 * precision * recall / (precision + recall)
        print(f"precision: {precision}")
        print(f"recall: {recall}")
        print(f"f1: {f1}")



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




