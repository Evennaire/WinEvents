using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sunny.UI;
using System;
using System.Collections.Generic;
using System.Deployment.Application;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Net.Http;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents
{
    public class OpenAIUtils
    {
        private static readonly string API_KEY = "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";
        private static readonly string URL = "https://api.openai.com/v1/completions";
        private static readonly string CHAT_URL = "https://api.openai.com/v1/chat/completions";
        private static async Task<string> callAPI(string _prompt,bool prob = true, double _temperature = 0, int _max_token = 1000)
        {
            HttpClient client = new HttpClient();
            //call openai completion api
            string json = null;
            if (prob)
            {
                var requestBody = new
                {
                    model = "text-davinci-003",
                    prompt = _prompt,
                    max_tokens = _max_token,
                    temperature = _temperature,
                    logprobs = 1
                };
                json = JsonConvert.SerializeObject(requestBody);
                //client.DefaultRequestHeaders.Add("Content-Type", "application/json");
            }
            else
            {
                var requestBody = new
                {
                    model = "text-davinci-003",
                    prompt = _prompt,
                    max_tokens = _max_token,
                    temperature = _temperature,
                };
                json = JsonConvert.SerializeObject(requestBody);
                //client.DefaultRequestHeaders.Add("Content-Type", "application/json");
            }
         
            
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {API_KEY}");
            try
            {
                var response = await client.PostAsync(
                    URL,
                   new StringContent(json, Encoding.UTF8, "application/json")
               );
                var responseJson = await response.Content.ReadAsStringAsync();
                return responseJson;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        private static async Task<string> callChatAPI(JArray _messages)
        {
            HttpClient client = new HttpClient();
            //call openai completion api
            string json = null;
            var requestBody = new
            {
                model = "gpt-3.5-turbo",
                messages = _messages
            };
            json= JsonConvert.SerializeObject(requestBody);
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {API_KEY}");
            try
            {
                var response = await client.PostAsync(
                   CHAT_URL,
                   new StringContent(json, Encoding.UTF8, "application/json")
               );
                var responseJson = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"{responseJson}");
                return responseJson;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return null;
            }
        }



        public static async Task<JObject> getRecommendations(string recentSummary, List<string> currentOpeningWindows) {
            string windowListString = String.Join(",", currentOpeningWindows);
            Console.WriteLine($"**OpenAI recommendation**: recent summary:{recentSummary}, current opening: {windowListString}");
            string prompt = $"You are a computer window shifting suggestor. We are providing you with the current user activity on the computer in a summary sentence and the current running processes. You help me to infer the possible processes that the user may want to shift to according to his/her current tasks and give a reason why the user may want to make the switch (Be noticed that the desired process may not be on the opening process list, as user may want to open software that is currently not running yet). The process names will be and should be given in the form of default naming of Windows process names. \r\n  Here are examples of how you should output a json form prediction according to given information:\r\n  1.\r\n  [User's current activity]:The user is making a ppt about robots and searching for related images on the internet.\r\n  [Current processes]:[POWERPNT,chrome,conhost,WINWORD,WeChat,msedge]\r\n  [Next process predictions]:[{{\"prediction\":\"chrome\",\"reason\":\"go to search for more images for ppt\"}},{{\"prediction\":\"WeChat\",\"reason\":\"go to communicate with teammates on making ppt\"}},{{\"prediction\":\"PhotoShop\",\"reason\":\"edit and customize the images for the presentation.\"}}]\r\n  2.\r\n  [User's current activity]:The user is doing competitive analysis in google docs when a wechat message comes in. The user turned to check the message which tells him/her to check a website.\r\n  [Current processes]:[chrome,WeChat,explorer,WeChat,msedge]\r\n  [Next process predictions]:[{{\"prediction\":\"chrome\",\"reason\":\"go to check the website that the user is reminded in WeChat\"}},{{\"prediction\":\"OUTLOOK\",\"reason\":\"check the task arrangements\"}},{{\"prediction\":\"chrome\",\"reason\":\"go to continue the work in google docs\"}}]\r\nNow here comes the current activity summary and current running processes of another situation. Make your prediction of the next process the user is most likely to use and give the corresponding reason.\r\n[User's current activity]:{recentSummary}\r\n[Current processes]:{windowListString}\r\n[Next process predictions]:";
            string result = await callAPI(prompt);
            //Console.WriteLine($"**OpenAI recommendation**: result: {result}");
            JObject response = JObject.Parse(result);
            string answerJsonStr = response["choices"][0]["text"].ToString();
            //Console.WriteLine($"**OpenAI recommendation**: answer: {answerJsonStr}");
            JObject recommend = new JObject();
            if (!isValidJson(answerJsonStr))
            {
                recommend.Add("legal", false);
                return recommend;
            }
            else
            {
                recommend.Add("legal", true);
                JArray recommendList = new JArray();
                JArray answerJson = JArray.Parse(answerJsonStr);
                int targetCnt = answerJson.Count;
                int currentTargetIndex = 0;
                string currentTarget = answerJson[currentTargetIndex]["prediction"].ToString();
                List<string> tokens = response["choices"][0]["logprobs"]["tokens"].Values<string>().ToList();
                List<double> tokenProbabilities = response["choices"][0]["logprobs"]["token_logprobs"].Values<double>().ToList();
                int tokenNum = tokens.Count;
                string currentMeets = "";
                double totalProbabilities = 0;
                bool onMatching = false;
                for (int i = 0; i < tokenNum; i++)
                {
                    if (tokens[i] == currentTarget)
                    {
                        totalProbabilities += tokenProbabilities[i];
                        JObject temp = (JObject)answerJson[currentTargetIndex];
                        temp.Add("prob", totalProbabilities);
                        recommendList.Add(temp);
                        currentTargetIndex++;
                        if (currentTargetIndex == targetCnt)
                        {
                            break;
                        }
                        currentMeets = "";
                        currentTarget = answerJson[currentTargetIndex]["prediction"].ToString();
                        totalProbabilities = 0;
                        continue;
                    }else if (currentTarget.Contains(tokens[i]))
                    {
                        currentMeets += tokens[i];
                        totalProbabilities += tokenProbabilities[i];
                        if (currentMeets == currentTarget)
                        {
                            JObject temp = (JObject)answerJson[currentTargetIndex];
                            temp.Add("prob", totalProbabilities);
                            recommendList.Add(temp);
                            currentTargetIndex++;
                            if (currentTargetIndex == targetCnt)
                            {
                                break;
                            }
                            currentMeets = "";
                            currentTarget = answerJson[currentTargetIndex]["prediction"].ToString();
                            totalProbabilities = 0;
                            continue;
                        }
                        onMatching = true;
                    }
                    else
                    {
                        if (onMatching)
                        {
                            currentMeets = "";
                            totalProbabilities = 0;
                            onMatching = false;
                        }
                    }
                }
                recommend.Add("list", recommendList);
            }
            
            return recommend;
        }

        private static double getLogProb(JArray top_logprobs, string prediction)
        {
            foreach (JObject logprob in top_logprobs)
            {
                if (logprob["token"].ToString() == prediction)
                {
                    return (double)logprob["logprobs"]["token_logprobs"][0];
                }
            }
            return 0;
        }

        public static async Task<string> getOperationSummarizations(Queue<JObject> operationList)
        {
            StringBuilder sb = new StringBuilder();
            foreach (JObject operation in operationList)
            {
                string operationDesc = convertOperationToString(operation);
                if(operationDesc != null)
                {
                    sb.Append('*');
                    sb.Append(operationDesc);
                    sb.Append('*');
                    sb.Append("->");
                }
            }
            sb.Remove(sb.Length - 2, 2);
            string systemPrompt = "You are a computer activity expert. ";
            string initPrompt = "We are providing you with recent user activities on his/her computers. Your job is to identify and summarize what the user is doing on the Windows computer. The activities may tell you about what software the user is using through the process name (default Windows naming) and some detailed event types like Click or Copy and maybe some texts as hints. The activities are present in the same order as how they happened and connected with '->'. You just need to summarize into \"The user is ...\" without further analysis";
            string exampleInput1 = "[User's Latest activities]:*window focus changed to explorer*->*click element in explorer the element text is \"\"\"思维导图.pptx\"\"\" *->*window focus changed to POWERRPNT*->*click element in POWERPNT the element text is \"\"\"请输入文字\"\"\"  *->*input text in POWERPNT the content is \"\"\" human-AI interaction\"\"\" *->*window focus changed to chrome*->*input text in chrome the content is \"\"\" robot image\"\"\" *->*click element in explorer the element is \"\"\" robot \"\"\" *";
            string exampleOutput1 = "The user is making a ppt about robots and searching for related images on internet.";
            string exampleInput2 = "[User's Latest activities]:*click element in explorer the element text is \"\"\"Illustration\"\"\"*->*window focus changed to Illustration*->*click element in Illustration the element text is \"\"\"New Document\"\"\"*->*input text in Illustration the content is \"\"\"2023作品集\"\"\"*->*click element in Illustration the element text is \"\"\"New Canvas\"\"\"*->*window focus changed to WPS*->*click element in WPS the element text is \"\"\"结课汇报\"\"\"*->*input text in WPS the content is \"Course Conclusion\"*";
            string exampleOutput2 = "The user creates a new portfolio file and is trying to refer to his/her previous documents.";
            string exampleInput3 = "[User's Latest activities]:*select text \"\"\"MDP\"\"\" in AcroRd32*->*copy elements in AcroRd32 the element text is \"\"\"MDP\"\"\"*->*window focus changed to chrome*->*click element in chrome the element text is missing*->*input text in chrome, the content is \"\"\"baidu.com\"\"\"*->*update chrome tab to www.baidu.com*->*input text in chrome, the content is \"\"\"MDP\"\"\"*";
            string exampleOutput3 = "The user is reading a paper when he/she runs into an unknown word MDP, so he or she goes to search for it on the internet.";
            string prompt = $"[User's Latest activities]:{sb.ToString()}";
            JArray jArray = new JArray();
            JObject jObject1 = new JObject();
            jObject1.Add("role", "system");
            jObject1.Add("content", systemPrompt);
            jArray.Add(jObject1);
            JObject jObject2 = new JObject();
            jObject2.Add("role", "user");
            jObject2.Add("content", initPrompt+"\n"+exampleInput1);
            jArray.Add(jObject2);
            JObject jObject3 = new JObject();
            jObject3.Add("role", "assistant");
            jObject3.Add("content", exampleOutput1);
            jArray.Add(jObject3);
            JObject jObject4 = new JObject();
            jObject4.Add("role", "user");
            jObject4.Add("content", exampleInput2);
            jArray.Add(jObject4);
            JObject jObject5 = new JObject();
            jObject5.Add("role","assistant");
            jObject5.Add("content", exampleOutput2);
            jArray.Add(jObject5);
            JObject jObject6 = new JObject();
            jObject6.Add("role", "user");
            jObject6.Add("content", exampleInput3);
            jArray.Add(jObject6);
            JObject jObject7 = new JObject();
            jObject7.Add("role", "assistant");
            jObject7.Add("content", exampleOutput3);
            jArray.Add(jObject7);
            JObject jObject8 = new JObject();
            jObject8.Add("role", "user");
            jObject8.Add("content",prompt);
            jArray.Add(jObject8);
            string result = await callChatAPI(jArray);
            //convert the result json string to json
            string content = JObject.Parse(result)["choices"][0]["message"]["content"].ToString();
            return content;
        }

        private static bool isValidJson(string strInput)
        {
            strInput = strInput.Trim();
            if ((strInput.StartsWith("{") && strInput.EndsWith("}")) || //For object
                (strInput.StartsWith("[") && strInput.EndsWith("]"))) //For array
            {
                try
                {
                    var obj = JToken.Parse(strInput);
                    return true;
                }
                catch (JsonReaderException jex)
                {
                    //Exception in parsing json
                    Console.WriteLine(jex.Message);
                    return false;
                }
                catch (Exception ex) //some other exception
                {
                    Console.WriteLine(ex.ToString());
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        private static string convertOperationToString(JObject operation)
        {
            string type = operation["type"].ToString();
            string src;
            if (operation["src"] != null)
            {
                src = operation["src"].ToString();
            }else
            {
                if (operation["top_window"]!=null && operation["top_window"] is JObject &&operation["top_window"]["process_name"] != null)
                {
                    src = operation["top_window"]["process_name"].ToString();
                }
                else
                {
                    src = "";
                }
            }
            string content;
            if (operation["element"]!=null)
            { // the operation with a element may have text descriptions
                if (operation["param"]["text"] == null)
                {
                    if(operation["param"]["element_chrome"]!=null && operation["param"]["element_chrome"]["text"]!=null)
                    {
                        content = truncateString(operation["param"]["element_chrome"]["text"].ToString());
                    }
                    else
                    {
                        content = "";
                    }
                }
                else
                {
                    content = truncateString(operation["param"]["text"].ToString());
                }
            }
            else
            {
                content = "";
            }

            if (type == "SelectText")
            {
                if (operation["param"] != null)
                {
                    string selectingText = truncateString(operation["param"]["text"].ToString());
                    return $"select text: \"\"\" {selectingText} \"\"\" in chrome";
                }
            }
            else if (type == "TextInput")
            {

                return $"input text in {src}, the content is \"\"\" {content} \"\"\" ";
            }
            else if (type == "Click")
            {
                string tempContent = content == "" ? "[missing]" : content;
                return $"click element in {src} the element text is \"\"\" {tempContent}\"\"\"";
            }
            else if (type == "Copy")
            {
                return $"copy elements in {src}, copied {content}";
            }
            else if (type == "Paste")
            {
                return $"paste content in clipboard into {src}";
            }
            else if (type == "DoubleClick")
            {
                return $"double click in {src}";
            }else if (type == "RightClick")
            {
                return $"right click in {src}";
            }else if(type == "WindowFocusChange")
            {
                return $"window focus changed to {src}";
            }else if (type == "SwitchTab")
            {
                string truncatedUrl = truncateString(operation["param"]["url"].ToString());
                return  $"switch chrome tab to {truncatedUrl}";
            }else if (type == "NewTab")
            {
                return $"add new tab in chrome";
            }else if (type == "UpdateTab")
            {
                string truncatedUrl = truncateString(operation["param"]["url"].ToString());
                return $"update chrome tab to {truncatedUrl}";
            }else if(type == "CloseTab")
            {
                return $"close chrome tab";
            }
            return null;
        }

        private static string truncateString(string originText, int threshold=25)
        {
            if (originText.Length > threshold)
            {
                string subText = originText.Substring(0, threshold);
                subText = subText + "...";
                return subText;
            }
            return originText;
        }
    }
}
