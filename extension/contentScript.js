chrome.runtime.onMessage.addListener(
	function(request, sender, sendResponse)
	{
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
    } else if (request.type === "automate") {
      if (request.op === "click") {
        if (request.element.id) {
          var element = document.getElementById(request.element.id)
        } else if (request.element.href) {
          var els = document.querySelectorAll("a[href='"+ request.element.href + "']");
        }
          element.click()
      }
    }
		
	  	
	}
);



function findClosest(query)
{
  return this.closest(query);
}
function getActionDataValue(data, target)
{
  return typeof data === "function" ? data(target) : data;
}

function recordAction(target, actionsData){
	console.log("recorder" + target.data);
    for (const {queries, type, input1, input2} of actionsData) {
        const closestTargets = queries.map(findClosest.bind(target)).filter(e => e);
        if (closestTargets.length) {
          
          const closestTarget = closestTargets[0];
          const inputs = [getActionDataValue(input1, closestTarget),
                          getActionDataValue(input2, closestTarget)];
          const url = window.location.href
          return sendmsg(type, inputs,url);
        }
      }
}
function actionRecorder({target, type}){
    const clickActions = [{
        queries: ["button", "input[type='button']", "a[type='button']"],
        type: "click",
        input1: getPath,
        input2: ""
      },
      {
        queries: ["input[type=submit]", "input[type=image]"],
        type: "click-update",
        input1: getPath,
        input2: ""
      },
      {
        queries: ["a[href]",'i','li'],//a[href^='#']", "a[href='']"
        type: "click",
        input1: getPath,
        input2: (closestTarget) => closestTarget.getAttribute("href")
      },
      {
        queries: ["div[class='onload']",'div[onclick]',"div[id='01']","div[id='02']"],
        type: "click",
        input1: getPath,
        input2: ""
      },
      /*{
        queries: ["a[href]"],
        type: "click",
        input1: getPath,
        input2: (closestTarget) => closestTarget.getAttribute("href"),
      }*/

    ];
    const changeActions = [{
        queries: ["input[type='text']", "input[type='password']","input[id='p_email']", "textarea", "select"],
        type: "change",
        input1: getPath,
        input2: (closestTarget) => closestTarget.value
      },
      {
        queries: ["input[type=radio]", "input[type=checkbox]"],
        type: "check",
        input1: getPath,
        input2: ""
      }];
    
    
    
    if (type === "focusout")
        recordAction(target, changeActions);
    if (type === "click")
        recordAction(target, clickActions);
    
        
        
}

function getPath(element) {
    const path = [];
    let cnt = 0
    if (element.nodeType === Node.TEXT_NODE)
      element = element.parentElement;
    if (element.nodeType !== Node.ELEMENT_NODE)
      return false;
  
    while (element && element !== document.documentElement)
    {
      if (element.id) {
        if (element.id.match(/^\d/)) {
          path.unshift(`#\\3${element.id.substr(0,1)} ${element.id.substr(1)}`);
        }else{
          path.unshift(`#${element.id}`);
        }
        cnt += 1
        if (cnt === 2) break
        //break;
      }
      else {
        let tagName = element.nodeName.toLowerCase();
        let sibling = element;
        let numberOfTypes = 1;
        while (sibling = sibling.previousElementSibling) {
          if (sibling.nodeName.toLowerCase() == tagName)
            numberOfTypes++;
        }
        if (numberOfTypes != 1)
          path.unshift(`${tagName}:nth-of-type(${numberOfTypes})`);
        else
          path.unshift(tagName);
      }
      element = element.parentElement;
    }
    return path.length ? path.join(" > ") : false;
}

function sendmsg(type, inputs, url){
     console.log({msgType: "RecordedEvent", type, inputs})
     //port.postMessage({msgType: "RecordedEvent", type, inputs, url});
     
}


// document.addEventListener("click", actionRecorder, true)
// document.addEventListener("focusout",actionRecorder, true)


function addressable_parent(element) {
  var tmp = element
  do {
    if (tmp.id || tmp.href) { // 只有有id或href属性的element可以被寻址
      return tmp
    }
    tmp = tmp.parentElement
  } while (tmp)
  return tmp
}


//
function record_action(e) {
  console.log("new action " + e.type + " value: " + e.target.value);

	timestamp_ms = new Date().getTime()
	element_info = get_element_info(addressable_parent(e.target))
  focused_element_info = get_element_focused()

	var message = {}
	message["type_from_chrome"] = e.type
  message["data"] = e.target.value
	message["timestamp_ms"] = timestamp_ms
	message["element"] = element_info
  message["focused_element"] = focused_element_info

  if (e.type != "input") {
    dom_tree = get_dom()
    message["uitree"] = dom_tree
  }
  
	chrome.runtime.sendMessage(
		{type: "send", message: message}, 
		
		function(response) {
			//console.log('收到来自后台的回复：' + response);
		}
	)
	//get_html()
}



function get_element_info(element){
	var element_info = {}
	var nodeName = element.nodeName
	element_info["nodeName"] = nodeName
	var attributeNames = element.getAttributeNames()
	attributeNames.forEach(attributeName => {
		var attributeValue = element.getAttribute(attributeName)
		element_info[attributeName] = attributeValue
	})

	text = element.textContent || element.innerText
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


/// 事件监听
document.addEventListener("click", record_action, true)
// document.addEventListener("focusin", record_action, true)
document.addEventListener("input", record_action, true)

// clipboard
document.addEventListener("copy", record_action, true)
document.addEventListener("paste", record_action, true)
document.addEventListener("cut", record_action, true)

//document.addEventListener("change", record_action, true)
//document.addEventListener("drag", record_action, true)
document.addEventListener("drop", record_action, true)




function get_element_from_point(x, y) {
	var element = document.elementFromPoint(x, y);
	return get_element_info(element)
}

function get_element_focused() {
	var element = document.activeElement; 
	return get_element_info(element)
}

function get_html() {
	var html = document.documentElement.outerHTML // document.body.innerHTML
	//console.log(html)
}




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
  for (var i = 0; i < root.children.length; i++) {
    var child = root.children[i]

    var child_info = {}
    get_dom_recursive(child, child_info)
    dom_tree["children"].push(child_info)
  }
}
