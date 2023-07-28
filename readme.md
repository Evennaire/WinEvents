# WinEvents

## 安装和使用说明（Windows系统）

1. 安装浏览器插件
  + Chrome浏览器进入链接：chrome://extensions/
  + 打开右上角“开发者模式”
  + 选择左上角“加载已解压的扩展程序”，选择该文件夹下的"extension"文件夹，即可安装我们的浏览器插件
2. 切换到bin/Debug/，双击WinEvnts.exe运行测试程序。点击第一个按钮开始录制，点击第二个按钮结束录制。点击第三个按钮分析并生成任务图，可编辑，保存或运行。点击第四个按钮选择已保存的任务。
3. 右键任务栏小图标-退出程序，生成的数据在bin/Debug/log文件夹里，每段录制对应一个文件夹。

## 文档

开发文档见[飞书文档](https://swg1i19m8hf.feishu.cn/docx/KNFHdoXwaoJBSMxtf4uc9Mjknod?from=from_copylink)，其中包含对Event，Operation，OperationData，ElementData，Graph，Dependency等数据结构的定义。