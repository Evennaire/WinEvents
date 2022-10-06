//chrome.tabs.executeScript(tabId, {file:"contentScript.js"});

// chrome.runtime.onInstalled.addListener(() => {
// 	chrome.contextMenus.create({
// 		id: "some-command",
// 		title: "some title",
// 		contexts: ["all"]
// 	});
// });

// chrome.contextMenus.onClicked.addListener(
//     function(info, tab) {
// 	    if (info.menuItemId == "some-command") {
// 		console.log("yay!");
// 	    }
//     }
// );


// var port = chrome.runtime.connectNative('com.even.pchelper');
// port.onMessage.addListener(function(msg) {
//   console.log("Received " + msg);
// });
// port.onDisconnect.addListener(function() {
//   console.log("Disconnected");
// });
// port.postMessage({ text: "Hello, pchelper" });



chrome.runtime.sendNativeMessage('com.even.pchelper',
  { text: "Hello" },
  function(response) {
    console.log("Received " + response);
  });


/// newTab
chrome.tabs.onCreated.addListener(function(tab) {
    timestamp_ms = new Date().getTime()
    var message = {}
	message["type_from_chrome"] = "newTab"
    message["timestamp_ms"] = timestamp_ms
    message["tab_id"] = tab.id
    message["tab_url"] = tab.url
    message["tab_title"] = tab.title
	send(message)

    console.log('new tab ' + tab.id + " " + tab.url + " " + tab.title)
});

/// updateTab
chrome.tabs.onUpdated.addListener(function(tabId, changeInfo, tab) {
    timestamp_ms = new Date().getTime()

    if (changeInfo.url) {
        var message = {}
        message["type_from_chrome"] = "updateTab"
        message["timestamp_ms"] = timestamp_ms
        message["tab_id"] = tab.id
        message["tab_url"] = changeInfo.url
        message["tab_title"] = changeInfo.title
        send(message)

        console.log('update tab' + tab.id + " " + tab.url + " " + tab.title + " " + changeInfo.url)
    }
});

/// closeTab
chrome.tabs.onRemoved.addListener(function(tabId, removeInfo) {
    timestamp_ms = new Date().getTime()
    var message = {}
    message["type_from_chrome"] = "closeTab"
    message["timestamp_ms"] = timestamp_ms
    message["tab_id"] = tabId
    message["tab_url"] = null
    message["tab_title"] = null
    send(message)
    
    console.log('close tab ' + tabId)
});






var connection = new WebSocket('ws://127.0.0.1:50000');
connection.onopen = function(){
    console.log("connected!")
}
connection.onmessage = function(result){
    console.log("!!!!!!!!!!!!!!!!!!!!!!!!!!receive: " + result.data);
    receive(result.data)
}
connection.onerror = function(error){
    console.log(error)
};

cnt = 0
function send(data) {
    console.log("send to winform from bg")
    if (connection.readyState > 1) {
        console.log("reconnect "+ connection.readyState)
        connection = new WebSocket('ws://127.0.0.1:50000');
        cnt = 0
    }

    waitForSocketConnection(connection, function(){
        console.log("send " + data)
        connection.send(JSON.stringify(data));
    });
}

function waitForSocketConnection(socket, callback) {
    cnt++
    if (cnt > 100) return
    setTimeout(
        function () {
            if (socket.readyState === 1) {
                console.log("Connection is made")
                cnt = 0
                if (callback != null){
                    callback();
                }
            } else {
                console.log("wait for connection...")
                waitForSocketConnection(socket, callback);
            }

        }, 5);
}


function receive(data){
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

    }
    
}

function sendMessageToContentScript(message, callback)
{
	chrome.tabs.query({active: true, currentWindow: true}, function(tabs)
	{
		chrome.tabs.sendMessage(tabs[0].id, message, function(response)
		{
			if(callback) callback(response);
		});
	});
}





chrome.runtime.onMessage.addListener(function(request, sender, sendResponse)
{
	console.log(request, sender, sendResponse);
	sendResponse('我是后台，我已收到你的消息：' + JSON.stringify(request));
    if (request.type == "send") {
        send(request.message)
    }
});



