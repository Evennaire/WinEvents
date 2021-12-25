# WinEvents

## Event & Operation

### 定义

+ Event：鼠标、键盘输入事件，hook实现

  ```json
  // event
  {
  	"type": "mouse"/"keyboard",
  	"timestamp_ms": [long],
  	"button": "Left"/"Middle"/"Right",	// mouse only
  	"clicks": [int],	// mouse only
  	"x": [int],				// mouse only
  	"y": [int],				// mouse only
  	"keydata": [string],			// keyboard only
  	"keys": [list of string],			// keyboard only, 当前被按下的键集合
  	"element": [element],
      "focused_element": [element],		// 当前焦点元素
  	"window": [window],
  	"context": {
  		"windows_list": [ list of window ],
  		"windows_cnt": [int]
  	}
  }
  ```

  ```json
  // element
  {
      "text": [string],
      "path": [string],
      "type": [string],
      "autoids": [{"autoid":[string], "name":[string]},	// 元素本身
                 	{"autoid":[string], "name":[string]},	// 父级元素
                 	...]	// 祖先元素，一直找到window或两个值都为空为止
  }
  ```

  ```json
  // window
  {
      "type": "txt"/"edge"/"excel"/"file_explorer",
      "name": [string],
      "content": [string],	// txt only
      "selected": {
          "pos": [string],
          "value": [string],
      },
      "path": [string], 	// file_explorer only
      "files": [{file1}, {file2}, {file3}...],	// todo
      "elements": [{"name":[string], "position": [x, y, w, h]},	// 页面上所有元素
                   ...]
  }
  ```

  

+ Operation：一串Event序列组成的带语义的用户操作

  ```json
  // operation
  {
  	"type": [string],
  	"element": [element],
  	"data": [string],
  	"path": [string],
  	"window": [window],
  	"context": {
  		"windows_list": [ list of window ],
  		"windows_cnt": [int]
  	}
  }
  ```

| Operation type    | 描述                                            | 用户实现方式                                                 | 来源       | element | path |
| ----------------- | ----------------------------------------------- | ------------------------------------------------------------ | ---------- | ------- | ---- |
| Event             | Default，无法分类的Event单独包装成一个Operation | 键盘/鼠标输入事件                                            | hook event |         |      |
| Click             | 单击                                            | 1左键单击<br />2回车（焦点在可点击元素上）                   | hook event |         |      |
| Copy              | 复制                                            | 1右键单击+左键单击“复制”<br />2ctrl+c                        | hook event |         |      |
| Paste             | 粘贴                                            | 1右键单击+左键单击“复制”<br />2ctrl+v                        | hook event |         |      |
| Save              | 保存                                            | 1ctrl+s<br />2文件-保存?                                     | hook event |         |      |
| Confirm           | 确认                                            |                                                              | hook event |         |      |
| Cancel            | 取消                                            |                                                              | hook event |         |      |
| Rename            | 重命名                                          | 1右键单击（焦点在文件上），输入，点击空白处<br />2右键单击文件+左键单击重命名，输入，回车<br />（如果重命名后缀则会弹出新窗口+鼠标点击确认） | callback   |         |      |
| WindowFocusChange | 切换窗口                                        | 1右键单击任务栏图标<br />2右键单击窗口顶端                   | callback   |         |      |
| WindowOpen        | 打开窗口                                        | 1双击文件<br />2单击+回车                                    | callback   |         |      |
| WindowClose       | 关闭窗口                                        | 右键单击关闭                                                 | hook event |         |      |
| TextInput         | 输入文字                                        |                                                              |            |         |      |
| TextSelect        | 选中文字                                        |                                                              |            |         |      |
| PathSelect        | 选择路径                                        |                                                              |            |         |      |
| Drag              | 拖拽（移动）                                    |                                                              |            |         |      |
| MultiSelect       | 多选                                            |                                                              |            |         |      |
| Find              | 查找                                            |                                                              |            |         |      |
