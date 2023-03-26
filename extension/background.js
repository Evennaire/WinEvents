var tabStore = {};         // <-- Collection of tabs
chrome.tabs.onUpdated.addListener(function(tabId, changeInfo, tab) {
    tabStore[tabId] = tab;
});
chrome.tabs.onRemoved.addListener(function(tabId) {
    delete tabStore[tabId];
});

/// newTab
chrome.tabs.onCreated.addListener(function(tab) {
    timestamp_ms = new Date().getTime()
    //console.log('new tab ' + timestamp_ms + " " +  tab.id + " " + tab.url + " " + tab.title + " " + tab.pendingUrl)
    if ((tab.pendingUrl) == 'chrome://newtab/') {
        var data = {}
        data["type_from_chrome"] = "newTab"
        data["timestamp_ms"] = timestamp_ms
        data["tab_id"] = tab.id
        data["tab_url"] = tab.pendingUrl
        data["tab_title"] = tab.title
        send({cmd:"AddEvent", data:data})
    }

    //console.log('new tab ' + tab.id + " " + tab.url + " " + tab.title)
});

/// updateTab
chrome.webNavigation.onCommitted.addListener(function(details) {
    timestamp_ms = new Date().getTime()
    //console.log("navigation " + details.transitionType)
    if (details.transitionType == "auto_bookmark" ||
        details.transitionType == "generated" ||
        (details.transitionType == "typed" && details.url != "chrome://new-tab-page/"))
    {
        var data = {}
        data["type_from_chrome"] = "updateTab"
        data["timestamp_ms"] = timestamp_ms
        data["tab_id"] = details.tabId
        data["tab_url"] = details.url
        send({cmd:"AddEvent", data:data})

        //console.log("++++++++++++++++++++++ navigation " + timestamp_ms + " " + details.transitionType + details.url)
    }
})

/// closeTab
chrome.tabs.onRemoved.addListener(function(tabId, removeInfo) {
    timestamp_ms = new Date().getTime()

    var url = ""
    var title = ""
    if (tabId in tabStore) {
        url = tabStore[tabId].url
        title = tabStore[tabId].title
    }

    var data = {}
    data["type_from_chrome"] = "closeTab"
    data["timestamp_ms"] = timestamp_ms
    data["tab_id"] = tabId
    data["tab_url"] = url
    data["tab_title"] = title
    send({cmd:"AddEvent", data:data})
    
    //console.log('close tab ' + tabId)
});

/// switchTab
chrome.tabs.onActivated.addListener(function(activeInfo) {
    timestamp_ms = new Date().getTime()

    var tabId = activeInfo.tabId
    var url = ""
    var title = ""
    if (tabId in tabStore) {
        url = tabStore[tabId].url
        title = tabStore[tabId].title
    }
        

    var data = {}
    data["type_from_chrome"] = "switchTab"
    data["timestamp_ms"] = timestamp_ms
    data["tab_id"] = tabId
    data["tab_url"] = url
    data["tab_title"] = title
    send({cmd:"AddEvent", data:data})

    
    
});



/// 维护tab content加载状态
var readyState = "complete"
chrome.tabs.onUpdated.addListener(function (tabId , info) {
    if (info.status) {
        readyState = info.status
        console.log("status changed to " + readyState)
    }
    

    
    if (info.status === 'complete') {
      // your code ...
    }
});





/// websocket to local backend


// var connection = new WebSocket('ws://127.0.0.1:50000');
// connection.onopen = function(){
//     console.log("connected!")
//     console.log("ready state: "+ connection.readyState)
//     console.log(connection.url);
//     console.log(connection.protocol);
// }
// connection.onmessage = function(result){
//     console.log("!!!!!!!!!!!!!!!!!!!!!!!!!!receive: " + result.data);
//     receive(result.data)
// }
// connection.onerror = function(error){
//     console.log(error)
// };
// connection.onclose = function() {
// }



var url = 'ws://127.0.0.1:50000'

var timeConnect = 0;
var connection = webSocketInit(url);

function webSocketInit(service) {
    var ws = new WebSocket(service);
    ws.onopen = function () {
        console.log("Connected!");
    };
    ws.onmessage = function (result) {
        console.log("!!!!!!!!!!!!!!!!!!!!!!!!!!receive: " + result.data);
        receive(result.data)
    };
    ws.onerror = function(error){
        console.log("ws ERROR! " +error)
    };
    ws.onclose = function () {
        console.log('ws Closed!');
        reconnect(service);
    };
    return ws;
}

function reconnect(service) {
    // lockReconnect加锁，防止onclose、onerror两次重连
    timeConnect++;
    console.log("第" + timeConnect + "次重连");
    // 进行重连
    setTimeout(function () {
        connection = webSocketInit(service);
    }, 1000);

}

function send(data) {
    //console.log("ready state: "+ connection.readyState)
    if (connection.readyState > 1) {
    } else {
        console.log("sent " + data)
        connection.send(JSON.stringify(data));
    }
}




// cnt = 0
// function send(data) {
//     console.log("ready state: "+ connection.readyState)
//     if (connection.readyState > 1) {
//         console.log("reconnect "+ connection.readyState)
//         connection.
//         connection = new WebSocket('ws://127.0.0.1:50000');
//         cnt = 0
//     }

//     waitForSocketConnection(connection, function(){
//         console.log("send " + data)
//         connection.send(JSON.stringify(data));
//     });
// }

// function waitForSocketConnection(socket, callback) {
//     cnt++
//     if (cnt > 100) return
//     setTimeout(
//         function () {
//             if (socket.readyState === 1) {
//                 console.log("Connection is made")
//                 cnt = 0
//                 if (callback != null){
//                     callback();
//                 }
//             } else {
//                 console.log("wait for connection...")
//                 waitForSocketConnection(socket, callback);
//             }

//         }, 5);
// }


function wait(ms) {
    return new Promise((resolve, reject) => {
        setTimeout(() => 
            {
                console.log("Done waiting");
                resolve(ms)
            },
            ms
        )
    })
}  





async function receive(data){
    var request = JSON.parse(data);
    console.log("bg received: " + request)
    if (request.type === 'get') {
        sendMessageToContentScript(
            request,
            
            function (response) {
                console.log('来自content的回复：'+JSON.stringify(response));
                send(response)
            }
        );
    } else if (request.type === 'automate') {
        if (request.op === "Click" || 
            request.op === "TextInput" ||
            request.op === "Copy" ||
            request.op === "Paste" ||
            request.op === "Cut" ||
            request.op === "DoubleClick") {
            console.log("sending to content... " + readyState)
            // chrome.tabs.onUpdated.addListener(function listener (tabId, info) {
            //     console.log("onupdated " + tabId + " " + info.status)
            //     if (info.status === 'complete' && tabId === tab.id) {
            //         chrome.tabs.onUpdated.removeListener(listener);
            //         chrome.tabs.sendMessage(tab.id, request, function (response) { // response: {cmd: "AutomateDone", data: "data todo"}
            //             console.log('来自content的回复：'+JSON.stringify(response));
            //             send(response)
            //             return true
            //         });
                    
            //     }
            // });
            while (readyState != 'complete') {
                console.log("wating for content script ready... " + readyState)
                await wait(500);
            }
            console.log("send to content.")
            sendMessageToContentScript(request, function (response) { // response: {cmd: "AutomateDone", data: "data todo"}
                console.log('来自content的回复：'+JSON.stringify(response));
                send(response)
                return true
            })

            
            
        } else {
            if (request.op === "NewTab") {
                chrome.tabs.create({url: "chrome://newtab"})

            } else if (request.op === "UpdateTab") {
                chrome.tabs.update({url: request.param.url, highlighted: false})
            } else if (request.op === "CloseTab") {
                chrome.tabs.query({ active: true, currentWindow: true }, function(tabs) {  
                    chrome.tabs.remove(tabs[0].id);   
                }); 
            } else {

            }
            var data = {op: request.op, success: true}
            var response = {cmd: "AutomateDone", data: data}
            send(response)
        }

    }
    
}







/// communicat with content script

// send
function sendMessageToContentScript(message, callback) {
	chrome.tabs.query({active: true, currentWindow: true}, function(tabs) {
		chrome.tabs.sendMessage(tabs[0].id, message, function(response) {
			if(callback) callback(response);
		});
	});
}




// receive
chrome.runtime.onMessage.addListener(function(request, sender, sendResponse) {
	//console.log(request, sender, sendResponse);
	sendResponse('我是后台，我已收到你的消息：' + JSON.stringify(request));
    if (request.cmd == "send") {
        
        capture = null
        chrome.tabs.captureVisibleTab(null, {}, function (image) {
            capture = image
            //console.log("captured" + image)
            //saveScreenshot(image)
            request.message.data["capture"] = capture
            send(request.message)
            
        });
        
    }
});



function saveScreenshot(data) {
    var image = new Image();
    image.onload = function() {
        var canvas = screenshot.content;
        canvas.width = image.width;
        canvas.height = image.height;
        var context = canvas.getContext("2d");
        context.drawImage(image, 0, 0);
        console.log("download image")
        // save the image
        var link = document.createElement('a');
        link.download = "download.png";
        link.href = screenshot.content.toDataURL();
        link.click();
    };
    image.src = data
  }
  