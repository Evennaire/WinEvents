# WinEvents

## Event & Operation

### 定义

+ Event：鼠标、键盘输入事件，hook实现

  ```json
  // event
  {
  	"type": "mouse"/"keyboard"/"mouse_up"/"chrome",
  	"timestamp_ms": [long],
      "uncomplete"
  	"button": "Left"/"Middle"/"Right",	// mouse only
  	"clicks": [int],	// mouse only
  	"x": [int],				// mouse only
  	"y": [int],				// mouse only
  	"keydata": [string],			// keyboard only
  	"keys": [list of string],			// keyboard only, 当前被按下的键集合
  	"type_from_chrome": [string],		// chrome only, 已经带有语义的操作
  	"element": [element],
      "focused_element": [element],		// 当前焦点元素
  	"window": [window],
  	"context": {
  		"windows_list": [ list of window ],
  		"windows_cnt": [int]
  	}
}
  ```
  
+ Element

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
  	},
      "param": {
          "element":,
          "data":,
          "window":
      }
  }
  ```

| idx  | Operation         | Semantics                                       | Rules (OR)                                                   | 参数param       | 备注                     |
| ---- | ----------------- | ----------------------------------------------- | ------------------------------------------------------------ | --------------- | ------------------------ |
| 0    | Event             | Default，无法分类的Event单独包装成一个Operation | 键盘/鼠标输入事件                                            |                 |                          |
| 1    | Select            | 单击                                            | 1. 所有无法被分类的单击事件<br />2. [todo]焦点元素的enter    | element         |                          |
| 2    | TextInput         | 输入文字                                        | 1. 除了功能键以外的键盘事件，相邻的合并                      | element、text   |                          |
| 3    | Copy              | 复制                                            | 1. 右键单击+左键单击“复制”<br />2. ctrl+c                    | element、text   |                          |
| 4    | Paste             | 粘贴                                            | 1. 右键单击+左键单击“复制”<br />2. ctrl+v                    | element、text   |                          |
| 5    | Save              | 保存                                            | 1. ctrl+s<br />2. [todo?]文件-保存                           | window          |                          |
| 6    | WindowFocusChange | 切换窗口                                        | 1. top_window发生变化<br />2. alt+tab*n                      | window                | top_window记录最顶级窗口 |
| 7    | WindowOpen        | 打开窗口                                        | 1. window数量增加，且为双击操作<br />                        |element         |                          |
| 8    | WindowClose       | 关闭窗口                                        | 1. 点击含有关闭或close的按钮<br />2. [todo]window数量减少    | x               |                          |
| 9    | MiddleClick       | 页面滚动                                        | 1. 鼠标中键事件                                              | x               |                          |
| 10   | DoubleClick       | 双击                                            | 1. 鼠标双击事件                                              | element         |                          |
| 11   | RightClick        | 右键单击，呼出菜单                              | 1. 鼠标右键单击事件                                          | element         |                          |
| 12   | Enter             | 回车键                                          |                                                              |                 |                          |
| 13   | FunctionKey       | 功能键                                          |                                                              | element、keydata |                   |
| 14   | MultiSelect       |                                                 |                                                              |                 |                          |
| 15   | Drag              |                                                 |                                                              |                 |                          |
|      |                   |                                                 |                                                              |                 |                          |
|      |                   |                                                 |                                                              |                 |                          |
|      |                   |                                                 |                                                              |                 |                          |
|      |                   |                                                 |                                                              |                 |                          |
|      | Drag              | 拖拽（移动）                                    |                                                              |                 |                          |
|      | MultiSelect       | 多选                                            |                                                              |                 |                          |
|      | TextSelect        | 选中文字                                        |                                                              |                 |                          |
|      | Find              | 查找                                            |                                                              |                 |                          |
|      | PathSelect        | 选择路径                                        |                                                              |                 |                          |
|      | Rename            | 重命名（应该要拆分）                            | 1右键单击（焦点在文件上），输入，点击空白处<br />2右键单击文件+左键单击重命名，输入，回车<br />（如果重命名后缀则会弹出新窗口+鼠标点击确认） |                 |                          |

## Chrome Event (Operation)

| type_from_chrome | Corresponding Operation |      |
| ---------------- | ----------------------- | ---- |
| click            | Select                  |      |
| input            | TextInput               |      |
| copy             | Copy                    |      |
| paste            | Paste                   |      |
| cut              | Cut                     |      |
| drop?            |                         |      |
| newTab           | NewTab                  |      |
| updateTab        | UpdateTab               |      |
| closeTab         | CloseTab                |      |

