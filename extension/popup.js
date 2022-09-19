document.addEventListener('DOMContentLoaded', 
	function(event){
		var btn = document.getElementById("btn")
		btn.onclick = function() {
			sendMessageToContentScript(
				{ action: 'hello' },
				function(response){
					alert(response.results);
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