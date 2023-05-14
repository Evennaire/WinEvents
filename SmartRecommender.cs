using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents
{
    public class SmartRecommender
    {
        //a list of recent events
        private Queue<JObject> recentEvents = new Queue<JObject>();
        private int maxRecentEvents = 10;
        public List<String> openingWindows = new List<String>();
        public String topWindow = null;


        //a event transition object to record the transition probabilities
        private WindowTransition windowTransition = null;



        // the initialize function
        public SmartRecommender()
        {
            recentEvents = new Queue<JObject>();
            openingWindows = new List<String>();
            topWindow = null;
            windowTransition = new WindowTransition();
        }

        public void updateOpeningWindows(List<String> windows)  
        {
            this.openingWindows = windows;
        }

        public void addNewRecentEvents(JObject newEvent)
        {
            if (recentEvents.Count >= maxRecentEvents)
            {
                recentEvents.Dequeue();
            }
            recentEvents.Enqueue(newEvent);
        }

        public void updateTopWindow(String topWindow)
        {   
            this.topWindow = topWindow;
            this.windowTransition.switchingWindow(topWindow);
        }


        
        

    }
}
