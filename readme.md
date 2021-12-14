# WinEvents

## Event & Operation

### 定义

+ Event：鼠标、键盘输入事件，hook实现

+ Operation：一串Event序列组成的带语义的用户操作

  ```json
  {
  	"type": "[Operation]",
  	"element":,
  	"data":,
  	"path":,
  	"window":,
  	"context":
  }
  ```

| type               | 描述                                            | 用户实现方式                                 | element | data | path |
| ------------------ | ----------------------------------------------- | -------------------------------------------- | ------- | ---- | ---- |
| Event              | Default，无法分类的Event单独包装成一个Operation |                                              |         |      |      |
| Click              | 单击某个界面元素                                | 1左键点击<br />2回车键（焦点在可点击元素上） |         |      |      |
| Copy               | 复制一段文字                                    |                                              |         |      |      |
| Paste              | 粘贴                                            |                                              |         |      |      |
| Save               | 保存                                            |                                              |         |      |      |
| WindowFocusChanged | 切换窗口                                        |                                              |         |      |      |
| WindowOpened       | 打开窗口                                        |                                              |         |      |      |
| Rename             | 对文件重命名（C/D/E盘）                         |                                              |         |      |      |
| Confirm            | 确认                                            |                                              |         |      |      |
| Cancel             | 取消                                            |                                              |         |      |      |
