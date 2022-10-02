
var bg = chrome.extension.getBackgroundPage();

var listener = "http://localhost:60024/";

function getCommand(){
    var postData = { 
        "action": "getCommand" 
    };
    console.log("postData!");
    $.post( listener, postData, function(response){
        //Parse response and do whatever c# wants
    });
}

function send(data){
    var postData = {
        "action" : "send",
        "data": data
    };
    console.log("postData " + data);
    $.post(listener, postData);
}


document.addEventListener('DOMContentLoaded', 
	function(event){
		var btn = document.getElementById("btn")
		btn.onclick = function() {
			
            //send("test");
			sendMessageToContentScript(
				{ action: 'hello' },
				function(response){
					//alert(response.results);
				}
			);
		}
	}
);
function getCurrentTabId(callback)
{
	chrome.tabs.query({active: true, currentWindow: true}, function(tabs)
	{
		if(callback) callback(tabs.length ? tabs[0].id: null);
	});
}
function sendMessageToContentScript(message, callback)
{
	getCurrentTabId((tabId) =>
		{
			chrome.tabs.sendMessage(tabId, message, function(response)
			{
				if(callback) callback(response);
			});
		}
	);
}