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
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            var process = new Process
            {
                StartInfo = startInfo
            };

            process.Start();

            // Read the output (optional)
            while (!process.StandardOutput.EndOfStream)
            {
                var line = process.StandardOutput.ReadLine();
                Console.WriteLine(line);
            }
        }
    }
}
