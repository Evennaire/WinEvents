## 概述


| 名称      | 含义|   可填内容  |
| -------------- | -------- | ---- |
| `type`         | 操作类型 | `Click, Copy, Paste, WindowFocusChange, WindowOpen, WindowClose, Edit,Rename, Save ` |
| `timestamp_ms` | 时间戳 | long类型 |
| `data`         | 重要信息 | copy/edit内容，rename路径，save窗口名称 |
| `element：autoids{}` | 找到该元素的方式（自下而上记录） | `"autoid": "","name": "","classname": ""` |



## Click
```
{
	"type":"Click",
	"timestamp_ms": %时间,
	"data":可能是路径,
	"element": 
		{"autoids": [ %从被点击元素起，自下而上的元素信息 ]}，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```



## RightClick

```
非桌面元素
{
	"type":"RightClick",
	"timestamp_ms": %时间,
	"data":{}
	"element": 
		{"autoids": [ %从被点击元素起，自下而上的元素信息 ]}，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}

桌面元素
{
	"type":"RightClick",
	"timestamp_ms": %时间,
	"data": %相对桌面的路径，即文件名（如果找不到，写为“”）
	"element": 
		{"autoids"：{}}，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```



## Copy

```
{
	"type":"Copy",
	"timestamp_ms": %时间,
	"data":%复制的内容，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```

## Paste
```
{
	"type":"Paste",
	"timestamp_ms": %时间,
	"data":{},
	"element": 
		{"autoids": [ %从粘贴位置起，自下而上的元素信息 ]}，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```
<!--data还没获取？-->

## WindowFocusChange
```
{
	"type":"WindowFocusChange",
	"timestamp_ms": %时间,
	"data":{},
	"element": 
		{"autoids": [ %一个窗口的元素信息 ]}，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```

## WindowOpen
```
{
	"type":"WindowOpen",
	"timestamp_ms": %时间,
	"data":{},
	"element": 
		{"autoids": [ %一个窗口的元素信息 ]}，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```


## WindowClose
```
{
	"type":"WindowClose",
	"timestamp_ms": %时间,
	"data":{}，
	"element": 
		{"autoids": [ %一个窗口的元素信息 ]}，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }

}
```


## TextInput

```
{
	"type":"TextInput",
	"timestamp_ms": %时间,
	"data":”：%修改后的全部文字内容,
	"element": 
		{
			“data”：%修改前的全部文字内容
			“text”：%修改后的全部文字内容
			"autoids": [ %从被编辑的元素起，自下而上的元素信息 ]}
	“window”：%被编辑的元素所在的窗口，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```

## Rename
```
{
	"type":"Rename",
	"timestamp_ms": %时间,
	"data": %fullpath，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```


## Save
```
{
	"type":"Save",
	"timestamp_ms": %时间,
	"data": %当前窗口名称，
	"top_window": 
        {
          "autoids": [ %从top window起，自下而上的元素信息],
          "changed": "false/true" //与上次操作的top window是否发生变化
        }，
	"context": 
        {
        "windows_list": [ %目前所有的窗口名称],
        "windows_cnt": %窗口总数量
        }
}
```

## Event

```
{
	"type": Event,
	"timestamp_ms": [long],
	"data": {
		原event
	}
}
```

