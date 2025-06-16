// 使用ffmpeg录制时比较卡顿

using System.Diagnostics;

public class FFmpegScreenRecorder
{
    private Process ffmpegProcess;

    public void StartRecording(string ffmpegPath, string outputPath, int framerate = 15)
    {
        string args = $"-loglevel quiet -f gdigrab -framerate {framerate} -i desktop -pix_fmt yuv420p -c:v libx264 -crf 28 -y \"{outputPath}\"";
        ffmpegProcess = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = args,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,    // 重定向标准输出
                //RedirectStandardError = true,     // 重定向标准错误
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        ffmpegProcess.Start();
    }

    public void StopRecording()
    {
        if (ffmpegProcess != null && !ffmpegProcess.HasExited)
        {
            ffmpegProcess.StandardInput.WriteLine("q");
            ffmpegProcess.WaitForExit();
            ffmpegProcess.Dispose();
            ffmpegProcess = null;
        }
    }
}