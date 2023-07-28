# 将所有avi文件转换为mp4格式文件，并删除原有avi

import os
import moviepy.editor as moviepy

log_dir = "../bin/Debug/log/"

filelist = [f for f in os.listdir(log_dir) if os.path.isdir(os.path.join(log_dir, f))]


for file in filelist:

    avi_file = None
    dir = os.path.join(log_dir, file)
    for f in os.listdir(dir):
        if f.endswith(".avi"):
            avi_file = f

    if avi_file != None:
        avi_path = os.path.join(dir, avi_file)
        mp4_path = os.path.join(dir, avi_file.replace(".avi", ".mp4"))
        if not os.path.exists(mp4_path):
            try:
                
                clip = moviepy.VideoFileClip(avi_path)
                clip.write_videofile(mp4_path)
                os.remove(avi_path)
                print(f"Converted {avi_path} to {mp4_path}")
            except Exception as e:
                print(e)
                pass