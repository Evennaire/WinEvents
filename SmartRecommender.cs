using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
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
        private int maxRecentEvents = 10;
        private int maxRecentOperations = 100;
        public List<String> openingWindows = new List<String>();
        public JObject topWindow = null;


        //a event transition object to record the transition probabilities
        private WindowTransition windowTransition = null;



        // the initialize function
        private SmartRecommender()
        {
            recentEvents = new List<JObject>();
            this.recentOperations = new Queue<JObject>();
            openingWindows = new List<String>();
            topWindow = null;
            windowTransition = new WindowTransition();
        }

        public void updateOpeningWindows(List<String> windows)  
        {
            this.openingWindows = windows;
            //print the count of current opening windows
            Console.WriteLine( "[Window List] Updating opening windows, windows cnt: "+windows.Count);
        }

        public void addNewRecentEvents(JObject newEvent)
        {
            if (recentEvents.Count >= maxRecentEvents && !isConverting)
            {
                isConverting = true;
                flushEventAndConvertToOperation();
            }
            //print the new event when incoming:
            if(newEvent != null)
            {
                Console.WriteLine("[Event] Adding new events, event type: " + newEvent["type"].ToString());
            }else { Console.WriteLine("Null new events"); }
            lock (listLock) {
                recentEvents.Add(newEvent);
            }
        }

        public void updateTopWindow(JObject topWindow)
        {   
            this.topWindow = topWindow;
            Console.WriteLine("[Top Window] Changing top window: " + topWindow["process_name"].ToString());
            //this.windowTransition.switchingWindow(topWindow);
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
                    if (this.recentOperations.Count >= this.maxRecentOperations)
                    {
                        this.recentOperations.Dequeue();
                    }
                    this.recentOperations.Enqueue(operation);
                }
            }

            lock (listLock) { 
                this.recentEvents.Clear();
            }
            isConverting = false;
        }


        
        

    }
}
