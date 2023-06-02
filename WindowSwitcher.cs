using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

public static class WindowSwitcher
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("User32.dll")]
    private static extern bool ShowWindow(IntPtr handle, int nCmdShow);
    [System.Runtime.InteropServices.DllImport("User32.dll")]
    private static extern bool IsIconic(IntPtr handle);

    [DllImport("User32.dll", SetLastError = true)]
    static extern void SwitchToThisWindow(IntPtr hWnd, bool fAltTab);


    const int SW_RESTORE = 9;

    public static void SwitchToWindow(string processName)
    {
        // Get the first instance of the specified process.
        Process[] processList = Process.GetProcessesByName(processName);

        if (processList != null && processList.Length>0)
        {
            IntPtr handle;
            bool hasIconic = false;
            foreach (Process p in processList)
            {
                IntPtr h = p.MainWindowHandle;
                if (IsIconic(h))
                {
                    handle = h;
                    hasIconic = true;
                    Console.WriteLine($"Switching to process '{processName}'");
                    ShowWindow(handle, SW_RESTORE);
                    var result = SetForegroundWindow(handle);
                    SwitchToThisWindow(handle, true);
                    
                    Console.WriteLine($"switch result: {result}");
                    break;
                }
            }
            if(!hasIconic)
            {
                handle = processList[0].MainWindowHandle;
                ShowWindow(handle, SW_RESTORE);
                var result = SetForegroundWindow(handle);
                SwitchToThisWindow(handle, true);
                Console.WriteLine($"switch result: {result}");
                Console.WriteLine($"no iconic process of {processName}");
            }
            //Console.WriteLine("switched");
        }
        else
        {
            Console.WriteLine($"Process '{processName}' not found.");
        }
    }
}