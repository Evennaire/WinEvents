using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using System;

namespace WinEvents {
    class Global {
        static public string process_name = "WinEvents";
        static public string window_name = "PCHelper";
        static public string root_dir = Application.StartupPath;
        static public string log_dir = Path.Combine(Application.StartupPath, ".\\log\\");
        static public string res_dir = Path.Combine(Application.StartupPath, ".\\resource\\");
        static public string screenshot_prefix = "log_";
        static public string screenshot_suffix = "_cap.jpg";
        static public string screenshot_diff_prefix = "diff_";

        static public bool cv_speedup = false;

        static public int max_iter_num = 100;

        // dp for loop extraction online
        static public int WINDOW_SIZE = 50;

        static public ManualResetEvent manualResetEvent = new ManualResetEvent(false);



        static public void write_json(string file_path, JToken json) {
            StreamWriter streamWriter = File.CreateText(file_path);
            JsonWriter jsonWriter = new JsonTextWriter(streamWriter);
            jsonWriter.Formatting = Formatting.Indented;
            json.WriteTo(jsonWriter);
            jsonWriter.Flush();
            streamWriter.Close();
        }


        static public JToken read_json(string file_path) {
            JsonSerializerSettings settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All, MaxDepth = 128 };
            JsonSerializer _jsonSerializer = JsonSerializer.Create(settings);


            using (StreamReader file = File.OpenText(file_path)) {
                string file_content = file.ReadToEnd();
                if (file_content == "") { return new JArray(); }
                return (JToken)JsonConvert.DeserializeObject<JToken>(file_content, settings).ToObject(typeof(object), _jsonSerializer);
            }

        }

        static public JArray List2JArray(List<JObject> list) {
            JArray res = new JArray();
            try {
                foreach (JObject obj in list) { // todo：集合已修改，可能无法执行枚举操作
                    res.Add(obj);
                }
            } catch (Exception e) { }
            
            return res;
        }

    }
}
