/// Replay ///

chrome.runtime.onMessage.addListener(
	function(request, sender, sendResponse)
	{
    console.log("content received:" + request)
		console.log("content received:" + JSON.stringify(request))
    if (request.type === "get") {
      if (request.cmd === 'getElementFromCursor') {
        //alert("getelementfromcursor " + request.x + " " + request.y);
        var element_info = get_element_from_point(request.x, request.y);
        console.log("left1: " + element_info.left)
        console.log(request.top_x)
        // 恢复全局位置
        element_info.left += request.top_x
        element_info.right += request.top_x
        element_info.top += request.top_y
        element_info.bottom += request.top_y
        console.log("left2: " + element_info.left)
        sendResponse(element_info)
      } else 
      if (request.cmd === 'getFocusedElement') {

      }



    } else if (request.type === "automate") {/// replay
      // wait until loaded


      // console.log(document.readyState)
      // while (document.readyState != "complete") {
      //   // sleep
      //   setTimeout(function(){console.log(document.readyState)}, 100)
      // }


      var data = {op: request.op}
      var success = false
      
      if (request.op === "Click") {
        var element = getElement(request.param.element_chrome)
        if (element != null) {
          //var savedTabIndex = element.getAttribute('tabindex')
          element.setAttribute('tabindex', '1')
          element.focus()
          //element.setAttribute('tabindex', savedTabIndex)

          element.click()
          // console.log(element["style"])

          // var parent = element
          // while (parent != null) {
          //   console.log(parent)
          //   console.log(parent["style"])
          //   parent = parent.parentElement
          // }

          // var clickEvent  = document.createEvent ('MouseEvents');
          // clickEvent.initEvent ('click', true, true);
          // element.dispatchEvent (clickEvent);


          success = true
        }
        

      } else if (request.op === "DoubleClick") {
        var element = getElement(request.param.element_chrome)
        if (element != null) {
          //var savedTabIndex = element.getAttribute('tabindex')
          // element.setAttribute('tabindex', '1')
          // element.focus()
          //element.setAttribute('tabindex', savedTabIndex)
          var clickEvent  = document.createEvent ('MouseEvents');
          clickEvent.initEvent ('dblclick', true, true);
          element.dispatchEvent (clickEvent);

          success = true
        }
        

      } else if (request.op === "TextInput") {
        var element = getElement(request.param.element_chrome)
        if (element != null) {
          element.value = String(request.param.text)
          element.dispatchEvent(new Event("input", {bubbles: true, cancelable: false, composed: true}))
          success = true
        }
      } else if (request.op === "Paste") {
        var element = getElement(request.param.element_chrome)
        element.value = ""
        element.dispatchEvent(new Event("input", {bubbles: true, cancelable: false, composed: true}))
        element.click()
        document.execCommand('paste')
        success = true
      }
      
      data["success"] = success
      var res = {cmd: "AutomateDone", data: data}
      sendResponse(res)
    }

	}
);




/// Record ///


/// 事件监听
document.addEventListener("click", record_action, true)
// document.addEventListener("select", record_action, true)
// document.addEventListener("focusin", record_action, true)
document.addEventListener("input", record_action, true)
// todo: clipboard
document.addEventListener("copy", record_action, true)
document.addEventListener("paste", record_action, true)
document.addEventListener("cut", record_action, true)
//document.addEventListener("change", record_action, true)
//document.addEventListener("drag", record_action, true)
document.addEventListener("drop", record_action, true)
//document.addEventListener("dblclick", record_action, true)




// 为iframe添加事件监听
setTimeout(function() {
  add_listener_for_iframe()
}, 1000);

function add_listener_for_iframe() {
  var iframes = document.getElementsByTagName('iframe');
  console.log(iframes.length)
  for (var i = 0; i < iframes.length; i++) {
    console.log(iframes[i].contentWindow.document)
    iframes[i].contentWindow.document.addEventListener("click", record_action, true)
    // iframes[i].contentWindow.document.addEventListener("select", record_action, true)
    // iframes[i].contentWindow.document.addEventListener("focusin", record_action, true)
    iframes[i].contentWindow.document.addEventListener("input", record_action, true)
    iframes[i].contentWindow.document.addEventListener("copy", record_action, true)
    iframes[i].contentWindow.document.addEventListener("paste", record_action, true)
    iframes[i].contentWindow.document.addEventListener("cut", record_action, true)
    //iframes[i].contentWindow.document.addEventListener("change", record_action, true)
    //iframes[i].contentWindow.document.addEventListener("drag", record_action, true)
    iframes[i].contentWindow.document.addEventListener("drop", record_action, true)
    //iframes[i].contentWindow.document.addEventListener("dblclick", record_action, true)
  }
}




//获取选择文本事件
function highlightHandler(e) {
  // get the highlighted text
  var text = document.getSelection();
  // check if anything is actually highlighted
  if(text !== '') {
      // we've got a highlight, now do your stuff here
      doStuff(text);
  }
}


document.onmouseup = highlightHandler;

function doStuff(text) {
  // do something cool
}



/// 记录一个action
function record_action(e) {
  console.log("new action " + e.type + " value: " + e.target.value);
	timestamp_ms = new Date().getTime()
	element_info = get_element_info(addressable_parent(e.target))
  focused_element_info = get_element_focused()

	var data = {}
	data["type_from_chrome"] = e.type
  data["data"] = e.target.value
	data["timestamp_ms"] = timestamp_ms
	data["element"] = element_info
  data["focused_element"] = focused_element_info

  if (e.target.value == null) {
    data["data"] = focused_element_info["text"]
  }

  if (e.type == "click") {
    data["x"] = e.screenX
    data["y"] = e.screenY

    var text = document.getSelection()
    if (text != "") { // 改成选择事件
      data["text"] = text.toString()
      data["type_from_chrome"] = "selectText"
    }
  }



  if (e.type != "input") {
    dom_tree = get_dom()
    getDepth = function (obj) {
      var depth = 0;
      if (obj.children) {
          obj.children.forEach(function (d) {
              var tmpDepth = getDepth(d)
              if (tmpDepth > depth) {
                  depth = tmpDepth
              }
          })
      }
      return 1 + depth
    }
    console.log("depth of dom tree: " + getDepth(dom_tree))
    data["uitree"] = dom_tree
  }

  var message = {cmd:"AddEvent", data:data}
  
	chrome.runtime.sendMessage(
		{cmd: "send", message: message}, 
		
		function(response) {
			//console.log('收到来自后台的回复：' + response);
		}
	)
}


/// 获取元素信息
function get_element_info(element){
	var element_info = {}
	var nodeName = element.nodeName
	element_info["nodeName"] = nodeName
	var attributeNames = element.getAttributeNames()
	attributeNames.forEach(attributeName => {
		var attributeValue = element.getAttribute(attributeName)
		element_info[attributeName] = attributeValue
	})

  element_info["XPath"] = readXPath(element)

	//text = element.firstChild.nodeValue.trim() //element.textContent || element.innerText
  text = ""
  for (var i = 0; i < element.childNodes.length; ++i)
    if (element.childNodes[i].nodeType === Node.TEXT_NODE)
      text += element.childNodes[i].textContent;

  /// 过滤冗余text
  if (nodeName == "BODY" || 
      nodeName == "HTML" ||
      nodeName == "STYLE" ||
      nodeName == "HEAD" ||
      nodeName == "SCRIPT") {
    text = ""
  }
	element_info["text"] = text

	var bbox = element.getBoundingClientRect() // 相对于浏览器的位置
	element_info["left"] = bbox.left
	element_info["right"] = bbox.right
	element_info["top"] = bbox.top
	element_info["bottom"] = bbox.bottom

	return element_info
}



/// 获取可以被定位的最深父元素
function addressable_parent(element) {
  return element
  // var tmp = element
  // do {
  //   if (tmp.id || tmp.href || tmp.) { // 只有有id或href属性的element可以被寻址
  //     return tmp
  //   }
  //   tmp = tmp.parentElement
  // } while (tmp)
  // if (!tmp) tmp = element
  // return tmp
}


function get_element_from_point(x, y) {
	var element = document.elementFromPoint(x, y);
	return get_element_info(element)
}

function get_element_focused() {
	var element = document.activeElement; 
	return get_element_info(element)
}

/// 获取整个界面DOM树
function get_dom() {
  t1 = new Date().getTime()
  var root = document.documentElement
  var dom_tree = {}
  get_dom_recursive(root, dom_tree)

  t_interval = new Date().getTime() - t1
  //console.log("===========get dom cost ms: " + t_interval)
  return dom_tree
}
  
function get_dom_recursive(root, dom_tree) {
  dom_tree["root_info"] = get_element_info(root)
  dom_tree["children"] = []
  var children = []
  for (var i = 0; i < root.children.length; i++) {
    children.push(root.children[i])
  }

  // 针对iframe特别处理
  if (dom_tree["root_info"]["nodeName"] === "IFRAME") {
    try {
      children.push(root.contentWindow.document.documentElement)
    } catch {}
  }

  for (var i = 0; i < children.length; i++) {
    var child = children[i]

    var child_info = {}
    get_dom_recursive(child, child_info)
    dom_tree["children"].push(child_info)
  }
}




/// 获取元素XPath
function readXPath(element) {   
  count = 1
  result = ""
  
  while (true){
      count += 1
      if(count > 99) {
          break
      }
      if (element == document.body){
          result = '/html/body' + result
          break
      } else {
          tag_index = 0
          tmp = element.parentElement
          if (!tmp) break

          for(var i = 0; i < tmp.childElementCount; i++) {
              if (tmp.children[i].tagName == element.tagName){
                  tag_index += 1
              }
              if (element == tmp.children[i]){                    
                  result = "/" + element.tagName.toLowerCase() + "[" + String(tag_index) + "]" + result
                  break
              }
          }

          element = tmp
      }
  }

  return result
}



/// Replay ///

/// 根据XPath定位元素
function getElementByXpath(xpath){
  console.log("get element by expath: " + xpath)
	var element = document.evaluate(xpath,document).iterateNext()
	return element
}

/// 定位元素
function getElement(element_info) {
  console.log(element_info)
  var element = null
  cnt = 0

  while (element == null && cnt < 10) {
    console.log("try find " + cnt)

    if (element_info.id) {
      element = document.getElementById(element_info.id)
    } else if (element_info.XPath) {
      element = getElementByXpath(element_info.XPath)

    } else if (element_info.href) {
      var query = "a[href='"+ element_info.href + "']"
      var els = document.querySelectorAll(query);
      if (els.length > 0) element = els[0]
    }
    
    setTimeout(function(){}, 500)
    cnt += 1
  }

  console.log("found element: " + element)
  return element
}


