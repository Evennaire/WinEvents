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



/// newTab
chrome.tabs.onCreated.addListener(function(tab) {
    timestamp_ms = new Date().getTime()
    //console.log('new tab ' + timestamp_ms + " " +  tab.id + " " + tab.url + " " + tab.title + " " + tab.pendingUrl)
    if ((tab.pendingUrl) == 'chrome://newtab/') {
        var message = {}
        message["type_from_chrome"] = "newTab"
        message["timestamp_ms"] = timestamp_ms
        message["tab_id"] = tab.id
        message["tab_url"] = tab.pendingUrl
        message["tab_title"] = tab.title
        send(message)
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
        var message = {}
        message["type_from_chrome"] = "updateTab"
        message["timestamp_ms"] = timestamp_ms
        message["tab_id"] = details.tabId
        message["tab_url"] = details.url
        send(message)

        //console.log("++++++++++++++++++++++ navigation " + timestamp_ms + " " + details.transitionType + details.url)
    }
    
})

/// updateTab
// chrome.tabs.onUpdated.addListener(function(tabId, changeInfo, tab) {
//     timestamp_ms = new Date().getTime()

//     if (changeInfo.url) {
//         var message = {}
//         message["type_from_chrome"] = "updateTab"
//         message["timestamp_ms"] = timestamp_ms
//         message["tab_id"] = tab.id
//         message["tab_url"] = changeInfo.url
//         message["tab_title"] = changeInfo.title
//         send(message)

//         //console.log('update tab' + tab.id + " " + tab.url + " " + tab.title + " " + changeInfo.url)
//     }
// });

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
    
    //console.log('close tab ' + tabId)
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
        if (request.op === "Click" || 
            request.op === "TextInput" ||
            request.op === "Copy" ||
            request.op === "Paste" ||
            request.op === "Cut") {
            sendMessageToContentScript(request, function (response) {
                console.log('来自content的回复：'+JSON.stringify(response));
                send(response)
            })
        } else if (request.op === "NewTab") {
            chrome.tabs.create({url: "chrome://newtab"})

        } else if (request.op === "UpdateTab") {
            chrome.tabs.update({url: request.param.url})
        } else if (request.op === "CloseTab") {
            chrome.tabs.query({ active: true, currentWindow: true }, function(tabs) {  
                chrome.tabs.remove(tabs[0].id);   
            }); 
        } else {

        }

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



