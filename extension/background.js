//chrome.tabs.executeScript(tabId, {file:"contentScript.js"});

chrome.runtime.onInstalled.addListener(() => {
	chrome.contextMenus.create({
		id: "some-command",
		title: "some title",
		contexts: ["all"]
	});
});

chrome.contextMenus.onClicked.addListener(function(info, tab) {
	if (info.menuItemId == "some-command") {
		console.log("yay!");
	}
});



var connection = new WebSocket('ws://127.0.0.1:50000');
connection.onopen = function(){
    console.log("connected!")
    //send("test from extension backgound")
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




// // native messaging

// var port = null;   
// chrome.runtime.onMessage.addListener(  
//   function(request, sender, sendResponse) {  
//      if (request.type == "launch"){  
//         connectToNativeHost(request.message);  
//     }  
//     return true;  
// });  
  
  
// //onNativeDisconnect  
// function onDisconnected()  
// {  
//     console.log(chrome.runtime.lastError);  
//     console.log('disconnected from native app.');  
//     port = null;  
// }  
  
// function onNativeMessage(message) {  
//     console.log('recieved message from native app: ' + JSON.stringify(message));  
// }  
  
// //connect to native host and get the communicatetion port  
// function connectToNativeHost(msg)  
// {  
//     var nativeHostName = "com.dhcc.lisprint";   
//     port = chrome.runtime.connectNative(nativeHostName); 
//     console.log(port)
//     port.onMessage.addListener(onNativeMessage);  
//     port.onDisconnect.addListener(onDisconnected);  
//     port.postMessage({message: msg});     
//  } 

