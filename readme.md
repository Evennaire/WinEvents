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

## 代码模块

### 操作记录模块

`GlobalHook.cs`定义全局钩子，`Form1_Main.cs`里开启钩子记录到events.json和ui.json

`ScreenRecorder.cs`负责录屏

### UI模块

`UIController.cs`是最底层和IUIAutomation库交互的核心，封装了读取UI树、读取当前focused element等只读方法，和定位到当前元素、切换窗口等对当前元素的操控方法。

`UITree.cs`封装了json格式表示的UI树的相关方法，例如从UI树中根据autoid找到元素、获取元素父子节点等

### 操作处理模块

电脑操作的处理流程：events->operations->data->graph，每个流程都会存储一个json文件

`Operation.cs`会把一串events基于规则进行合并，生成一串更高级的operation，输入：events.json，输出：operation.json

`UIExtractor.cs`会把一串operation sequence根据UI提取成带有语义的Operation sequence，输入：operation.json，uitree.json，输出：data.json

`DependencyExtractor.cs`会调用大模型生成任务图，输入：data.json，输出：graph.json

### 执行模块

`Runner.cs`负责执行任务图

