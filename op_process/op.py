import os
import clr
import System.Reflection

dll_path = "../bin/Release/WinEvents.dll"
asm = System.Reflection.Assembly.LoadFrom(dll_path)

# clr.FindAssembly("./WinEvents.dll")
clr.AddReference("WinEvents")

from WinEvents import *

# 把该文件夹下的所有log都从event转换成op
log_dir = "../bin/Debug/log/"

lists = [f for f in os.listdir(log_dir) if os.path.isdir(os.path.join(log_dir, f))]
lists.sort(key=lambda fn: os.path.getctime(log_dir + "/" + fn))
# 找最新的任务
file = lists[-1]
filelist = [file]
# 或自定义要分析的任务名（文件夹名）
# filelist = ["chrome"] #, "search-1"]
filelist = lists


for file in filelist:

    event_filename = None
    dir = os.path.join(log_dir, file)
    for f in os.listdir(dir):
        if f.endswith("_event.json"):
            event_filename = f

    if event_filename != None:
        op_filename = event_filename.replace("_event.json", "_op.json")
        ui_filename = event_filename.replace("_event.json", "_uitree.json")
        data_filename = event_filename.replace("_event.json", "_data.json")


        event_path = os.path.join(dir, event_filename)
        op_path = os.path.join(dir, op_filename)
        ui_path = os.path.join(dir, ui_filename)
        data_path = os.path.join(dir, data_filename)
        
        if os.path.exists(data_path):
            print(f"============== Skip file {event_path}...")
            continue

        print(f"============== Process file {event_path}...")

        op = OperationList(event_path, op_path) # 调用C#类从event文件生成op文件

        data = UIExtractor(op_path, ui_path, data_path)
