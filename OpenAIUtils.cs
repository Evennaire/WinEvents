using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sunny.UI;
using System;
using System.Collections.Generic;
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
        private static async Task<string> callAPI(string _prompt, bool prob = true, double _temperature = 0.5, int _max_token = 1000)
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

        public static async Task<JObject> getRecommendations(string recentSummary, List<string> currentOpeningWindows) {
            string windowListString = String.Join(",", currentOpeningWindows);
            Console.WriteLine($"**OpenAI recommendation**: recent summary:{recentSummary}, current opening: {windowListString}");
            string prompt = $"You are a process shifting recommender. We are providing you with the current user activity on the computer in a summary sentence and the current running processes. You help me to infer the possible processes that the user may want to shift to according to his/her current tasks (Be noticed that the desired process may not be on the opening process list). The process name will be and should be given in the form of default naming of Windows process name. Here is one example of how you should output a json form prediction according to given information:\r\n[User's current activity]: The user is making a ppt about robots and searching for related images on the internet.\r\n[Current processes]: [POWERPNT,chrome,conhost,WINWORD,WeChat,msedge]\r\n[Next process predictions]:[{{\"prediction\":\"chrome\",\"reason\":\"go to search for more images\"}},{{\"prediction\":\"WeChat\",\"reason\":\"go to communicate with partners on making ppt\"}},{{\"prediction\":\"PhotoShop\",\"reason\":\"process the image to fit ppt\"}}]\r\nNow here comes the  current activity summary and current running processes of another situation, make your prediction of the next process the user is most likely to use and give the corresponding reason.\r\n[User's current activity]:{recentSummary}\r\n[Current processes]:{windowListString}\r\n[Next process predictions]:";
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
            string prompt = $"You are a computer activity expert. We are providing you with recent user activities on his/her computers. Your job is to identify and summarize what the user is doing on the Windows computer. The activities may tell you about what software the user is using through the process name (default Windows naming) and some detailed event types like Click or Copy and maybe some texts as hints. The activities are present in the same order as how they happened and connected with '->'. Here is one example:\r\n[User's Latest activities] : *window focus changed to explorer*->*click element in explorer the element text is \"\"\"思维导图.pptx \"\"\" *->*window focus changed to POWERRPNT*->*click element in POWERPNT the element text is \"\"\" 请输入文字\"\"\"  *->*input text in POWERPNT the content is \"\"\" human-AI interaction\"\"\" *->*window focus changed to chrome*->*input text in chrome the content is \"\"\" robot image\"\"\" *->*click element in explorer the element is \"\"\" robot \"\"\" *\r\n[User activity summarization] : The user is making a ppt about robots and searching for related images on internet.\r\nNow comes another user trace:\r\n[User's Latest activities]:{sb.ToString()}\r\n[User Activity summarization]: ";
            string result = await callAPI(prompt,false);
            //convert the result json string to json
            string content = JObject.Parse(result)["choices"][0]["text"].ToString();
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
