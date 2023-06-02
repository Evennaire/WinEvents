using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace WinEvents
{
    public class SmartRecommender
    {

        //make it a singleton class
        private static SmartRecommender instance;

        //lock for recentEvents
        private static object listLock = new object();
        private bool isConverting = false;

        public static SmartRecommender getInstance() { 
            if (instance == null) {
                instance = new SmartRecommender();
            }
            return instance;
        }
        //a list of recent events
        private List<JObject> recentEvents = null;
        private Queue<JObject> recentOperations = null;
        private string recentSummary = null;
        private List<JObject> currentRecommendation = null;
        private int maxEventGap = 1200;
        private const int maxRecentOperations = 10;
        private int accumulateOperations = 0;
        private long lastTimeStamp = -1;
        public List<String> openingWindows = new List<String>();
        public JObject topWindow = null;


        //a event transition object to record the transition probabilities
        private WindowTransition windowTransition = null;

        private List<string> process_filter = new List<string>() { "LogiOverlay", "HxOutlook", "ApplicationFrameHost", "SystemSettings",
            "NVIDIA Share","TextInputHost","devenv","python"};



        // the initialize function
        private SmartRecommender()
        {
            recentEvents = new List<JObject>();
            this.recentOperations = new Queue<JObject>();
            openingWindows = new List<String>();
            topWindow = null;
            windowTransition = new WindowTransition();
            this.currentRecommendation = new List<JObject>();
        }

        public void updateOpeningWindows(List<String> windows)  
        {
            this.openingWindows = windows;
            //print the count of current opening windows
            //Console.WriteLine( "[Window List] Updating opening windows, windows cnt: "+windows.Count);
        }

        public void addNewRecentEvents(JObject newEvent)
        {
            //get the int timestamp element from JObject
            //Console.WriteLine("event" + newEvent.ToString());
            long timeStamp = newEvent["timestamp_ms"].Value<long>();
            //print the new event when incoming:
            if(newEvent != null)
            {
                Console.WriteLine("[Event] Adding new events, event type: " + newEvent["type"].Value<string>()+$" timegap: {timeStamp-lastTimeStamp} is converting {isConverting} recent event count: {recentEvents.Count}");
                lock (listLock)
                {
                    recentEvents.Add(newEvent);
                }
            }
            else { Console.WriteLine("Null new events"); }
           
            if ((timeStamp < 0 || timeStamp - lastTimeStamp > maxEventGap) && !isConverting && recentEvents.Count >1)
            {
                isConverting = true;
                flushEventAndConvertToOperation();
            }
            lastTimeStamp = timeStamp;
        }

        public void updateTopWindow(JObject topWindow)
        {   
            if (!process_filter.Contains(topWindow["process_name"].ToString()))
            {
                this.topWindow = topWindow;
                Console.WriteLine("[Top Window] Changing top window: " + topWindow["process_name"].ToString());
                this.windowTransition.switchingWindow(topWindow);
            }
        }

        private void flushEventAndConvertToOperation() {
            Thread thread = new Thread(runConvertion);
            thread.Start();
        }

        private void runConvertion() {
            Console.WriteLine("[Convertion] event cnt: "+this.recentEvents.Count);
            OperationList operationList = new OperationList(this.recentEvents);
            List<JObject> result = operationList.execute();
            // add result operation list into recent operations 
            if (result.Count > 0)
            {
                foreach (JObject operation in result)
                {
                    Console.WriteLine("[Operation] converted operation: " + operation["type"].ToString() );
                    if (this.recentOperations.Count >= maxRecentOperations)
                    {
                        this.recentOperations.Dequeue();
                    }
                    this.recentOperations.Enqueue(operation);
                    accumulateOperations += 1;
                    if (accumulateOperations == maxRecentOperations)
                    {
                        accumulateOperations = 0;
                        Thread thread = new Thread(runOperationSummarization);
                        thread.Start();
                    }
                }
            }
            lock (listLock) { 
                this.recentEvents.Clear();
            }
            isConverting = false;
        }

        private async void runOperationSummarization ()
        {
            Console.WriteLine("**OpenAI summary**");
            this.recentSummary = await OpenAIUtils.getOperationSummarizations(this.recentOperations);
            Console.WriteLine($"**OpenAI summary**: {this.recentSummary}");
            JObject recommendationResult = await OpenAIUtils.getRecommendations(this.recentSummary, this.openingWindows);
            if ((bool)recommendationResult["legal"])
            {
                JArray recommendList = (JArray)recommendationResult["list"];
                this.currentRecommendation.Clear();
                foreach (JObject recommend in recommendList)
                {
                    string next_window = recommend["prediction"].ToString();
                    string reason = recommend["reason"].ToString();
                    double next_window_prob = (double)recommend["prob"];
                    double transition_prob = -10f;
                    if (topWindow["process_name"].ToString()==next_window){
                        transition_prob = -1f;
                    }
                    else
                    {
                        transition_prob = windowTransition.getTransitionProbability(topWindow["process_name"].ToString(), next_window);
                    }
                    Console.WriteLine($"openai recommend {next_window}, reason {reason}, prob: {next_window_prob}, transition prob: {transition_prob}");
                    double synthesis_prob = next_window_prob + transition_prob;
                    JObject synthesis_recommend = new JObject();
                    synthesis_recommend.Add("process", next_window);
                    synthesis_recommend.Add("prob",(double)synthesis_prob);
                    synthesis_recommend.Add("reason", reason);
                    this.currentRecommendation.Add(synthesis_recommend);
                }
                this.currentRecommendation = this.currentRecommendation.OrderByDescending(o => (double)o["prob"]).ToList();
            }
        }

        public List<JObject> getCurrentRecommendations()
        {
            return this.currentRecommendation;
        }


        public void saveTransitions()
        {
            this.windowTransition.saveToFile();
        }
        

    }
}
