using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WinEvents {
    class Global {
        static public string root_dir = Application.StartupPath;
        static public string log_dir = Path.Combine(Application.StartupPath, ".\\log\\");
        static public string screenshot_prefix = "cap_";
        static public string screenshot_suffix = ".jpg";
        static public string screenshot_diff_prefix = "diff_";

        static public bool cv_speedup = true;

        static public int max_iter_num = 100;
        static public int single_mode = 2;

        static public ManualResetEvent allDone = new ManualResetEvent(false);



        static public void write_json(string file_path, JToken json) {
            StreamWriter streamWriter = File.CreateText(file_path);
            JsonWriter jsonWriter = new JsonTextWriter(streamWriter);
            jsonWriter.Formatting = Formatting.Indented;
            json.WriteTo(jsonWriter);
            jsonWriter.Flush();
            streamWriter.Close();
        }


        static public JToken read_json(string file_path) {
            using (StreamReader file = File.OpenText(file_path)) {
                using (JsonTextReader reader = new JsonTextReader(file)) {
                    return JToken.ReadFrom(reader);
                }
            }

        }

    }
}
