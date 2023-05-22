using System;
using System.Diagnostics;

namespace WinEvents
{
    public class PythonRunner
    {
        public void RunPythonScript(string scriptPath)
        {
            // python.exe needs to be in system PATH
            var startInfo = new ProcessStartInfo("python", scriptPath)
            {
                RedirectStandardOutput = false,
                UseShellExecute = true,
                CreateNoWindow = false,
            };

            var process = new Process
            {
                StartInfo = startInfo
            };

            process.Start();

            Console.WriteLine("python process started");
            // Read the output (optional)
        }
    }
}
