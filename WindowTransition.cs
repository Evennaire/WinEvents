using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WinEvents
{
    public class WindowTransition
    {
        private string lastWindow = null;

        private Dictionary<Tuple<string,string>,int> transitionCnt = null;

        private Dictionary<string, int> windowOccurence = null;

        private int totalCnt = 0;

        public void switchingWindow(JObject currentTopWindowInfo) {
            //when the top window is changed, we need to update the transitionCnt
            String currentTopWindow  = getCurrentTopWindowFromInfo(currentTopWindowInfo);
            if (lastWindow == currentTopWindow)
            {
                return;
            }
            if (lastWindow != null)
            {
                if (transitionCnt.ContainsKey(new Tuple<string, string>(lastWindow, currentTopWindow)))
                {
                    transitionCnt[new Tuple<string, string>(lastWindow, currentTopWindow)]++;
                }
                else
                {
                    transitionCnt.Add(new Tuple<string, string>(lastWindow, currentTopWindow), 1);
                }
            }
            //also update window occurence times:
            if (windowOccurence.ContainsKey(currentTopWindow))
            {
                windowOccurence[currentTopWindow]++;
            }
            else
            {
                windowOccurence.Add(currentTopWindow, 1);
            }
            lastWindow = currentTopWindow;

            totalCnt++;
        }

        private string getCurrentTopWindowFromInfo(JObject windowInfo) {
            return windowInfo["process_name"].ToString();
        }

        public double getTransitionProbability(string currentWindow, string nextWindow) {
            // return the transition probability from currentWindow to nextWindow
            if (transitionCnt.ContainsKey(new Tuple<string, string>(currentWindow, nextWindow)))
            {
                return transitionCnt[new Tuple<string, string>(currentWindow, nextWindow)] / (double)windowOccurence[currentWindow];
            }
            else
            {
                return 0.0f;
            }
        }

        //the initialize function
        public WindowTransition()
        {
            if (File.Exists("Transition\\totalCnt.txt"))
            {
                loadTransitionCnt();
                loadWindowOccurence();
                loadTotalCnt();
            }
            else {
                this.transitionCnt = new Dictionary<Tuple<string, string>, int>();
                this.windowOccurence = new Dictionary<string, int>();
                this.totalCnt = 0;
            }
            
        }

        public void saveToFile()
        {
            saveTransitionCnt();
            saveWindowOccurence();
            saveTotalCnt();
        }

        //when the object is deconstructed, save files:
        ~WindowTransition()
        {
            saveToFile();
        }


        private void loadTransitionCnt()
        {
            //load the transitionCnt from the file
            string fileName = "Transition\\transitionCnt.json";
            string json = File.ReadAllText(fileName); 
            this.transitionCnt = JsonConvert.DeserializeObject<Dictionary<Tuple<string, string>, int>>(json, new JsonSerializerSettings {
                Converters = {new TupleConverter() }
            });
        }

        private void saveTransitionCnt()
        {
            //save the transitionCnt to the file
            string fileName = "Transition\\transitionCnt.json";
            string json = JsonConvert.SerializeObject(this.transitionCnt, Formatting.Indented, new JsonSerializerSettings
            {
                Converters = {new TupleConverter() }
            });
            File.WriteAllText(fileName, json);
        }

        private void loadWindowOccurence()
        {
            //load the windowOccurence from the file
            string fileName = "Transition\\windowOccurence.json";
            string json = File.ReadAllText(fileName);
            this.windowOccurence = JsonConvert.DeserializeObject<Dictionary<string, int>>(json);
        }

        private void saveWindowOccurence()
        {
            //save the windowOccurence to the file
            string fileName = "Transition\\windowOccurence.json";
            string json = JsonConvert.SerializeObject(this.windowOccurence, Formatting.Indented);
            File.WriteAllText(fileName, json);
        }

        private void loadTotalCnt()
        {
            //load the totalCnt from the file
            string fileName = "Transition\\totalCnt.txt";
            string cntStr = File.ReadAllText(fileName);
            this.totalCnt = int.Parse(cntStr);
        }

        private void saveTotalCnt()
        {
            //save the totalCnt to the file
            string fileName = "Transition\\totalCnt.txt";
            File.WriteAllText(fileName, this.totalCnt.ToString());
        }
    }
}
