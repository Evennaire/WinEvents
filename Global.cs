using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinEvents {
    class Global {
        static public string log_dir = ".\\log\\";
        static public string screenshot_prefix = "cap_";
        static public string screenshot_suffix = ".jpg";
        static public string screenshot_diff_prefix = "diff_";

        static public bool cv_speedup = false;
    }
}
