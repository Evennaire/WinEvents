chrome.runtime.onMessage.addListener(
	function(request, sender, sendResponse)
	{
		if (request.action === 'hello') {
			sendResponse({ results: 'Hello World! 我是来自「' + document.title + '」content script世界的消息~' });
			return true;
		}
	}
);
