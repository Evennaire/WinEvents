using NAudio.Wave;
using SharpAvi;
using SharpAvi.Codecs;
using SharpAvi.Output;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using WinEvents;

namespace Captura {



    public class ScreenRecorder {

        public ScreenRecorder(string filename, int FrameRate, FourCC Encoder, int Quality) {
            FileName = filename;
            FramesPerSecond = FrameRate;
            Codec = Encoder; 
            this.Quality = Quality;

            Height = WinEvents.Utils.WorkingArea.Height; // Screen.PrimaryScreen.Bounds.Height;
            Width = WinEvents.Utils.WorkingArea.Width; // Screen.PrimaryScreen.Bounds.Width;
        }

        public string FileName;
        public int FramesPerSecond, Quality;
        FourCC Codec;

        public int Height { get; private set; }
        public int Width { get; private set; }

        public AviWriter CreateAviWriter() {
            return new AviWriter(FileName) {
                FramesPerSecond = FramesPerSecond,
                EmitIndex1 = true,
            };
        }

        public IAviVideoStream CreateVideoStream(AviWriter writer) {
            // Select encoder type based on FOURCC of codec
            if (true)//Codec == KnownFourCCs.Codecs.Uncompressed)
                return writer.AddMJpegWpfVideoStream(Width, Height, Quality); // AddUncompressedVideoStream(Width, Height); //
            /*
            else if (Codec == KnownFourCCs.Codecs.MotionJpeg)
                return writer.AddMotionJpegVideoStream(Width, Height, Quality);
            else {
                return writer.AddMpeg4VcmVideoStream( //AddMpeg4VideoStream(
                    Width, Height, (double)writer.FramesPerSecond,
                    // It seems that all tested MPEG-4 VfW codecs ignore the quality affecting parameters passed through VfW API
                    // They only respect the settings from their own configuration dialogs, and Mpeg4VideoEncoder currently has no support for this
                    quality: Quality,
                    codec: Codec,
                    // Most of VfW codecs expect single-threaded use, so we wrap this encoder to special wrapper
                    // Thus all calls to the encoder (including its instantiation) will be invoked on a single thread although encoding (and writing) is performed asynchronously
                    forceSingleThreadedAccess: true);
            }
            */
        }
    }
    public class Recorder : IDisposable {
        #region Fields
        AviWriter writer;
        ScreenRecorder Params;
        IAviVideoStream videoStream;
        Thread screenThread;
        ManualResetEvent stopThread = new ManualResetEvent(false);


        // 音频录制相关字段
        WaveInEvent waveIn;
        WaveFileWriter audioWriter;
        bool isRecordingAudio = false;
        int audio_cnt = 0;
        #endregion

        [DllImport("user32.dll")]
        static extern bool GetCursorInfo(out CURSORINFO pci);

        [StructLayout(LayoutKind.Sequential)]
        public struct CURSORINFO {
            public int cbSize;
            public int flags;
            public IntPtr hCursor;
            public Point ptScreenPos;
        }

        Bitmap screenBitmap = null;
        Graphics g = null;

        public Recorder(ScreenRecorder Params) {
            this.Params = Params;

            this.screenBitmap = new Bitmap(Params.Width, Params.Height, PixelFormat.Format32bppRgb);
            this.g = Graphics.FromImage(screenBitmap);

            // Create AVI writer and specify FPS
            writer = Params.CreateAviWriter();

            // Create video stream
            videoStream = Params.CreateVideoStream(writer);
            // Set only name. Other properties were when creating stream, 
            // either explicitly by arguments or implicitly by the encoder used
            videoStream.Name = "Captura";

            screenThread = new Thread(RecordScreen) {
                Name = typeof(Recorder).Name + ".RecordScreen",
                IsBackground = true
            };

            screenThread.Start();

            // 初始化音频录制
            waveIn = new WaveInEvent();
            waveIn.WaveFormat = new WaveFormat(44100, 1); // 单声道，44.1kHz
            waveIn.DataAvailable += OnAudioDataAvailable;

            //StartAudioRecording();

        }

        public void StartAudioRecording(long timestamp) {
            if (!isRecordingAudio) {
                //audio_cnt += 1;
                //"-" + audio_cnt.ToString() +
                string audioFileName = Params.FileName.Replace(".avi", "-" + timestamp.ToString() + ".wav");
                audioWriter = new WaveFileWriter(audioFileName, waveIn.WaveFormat);
                waveIn.StartRecording();
                isRecordingAudio = true;
            }
        }

        public void StopAudioRecording() {
            if (isRecordingAudio) {
                waveIn.StopRecording();
                audioWriter?.Dispose();
                audioWriter = null;
                isRecordingAudio = false;
            }
        }

        private void OnAudioDataAvailable(object sender, WaveInEventArgs e) {
            audioWriter?.Write(e.Buffer, 0, e.BytesRecorded);
        }

        public void Dispose() {
            stopThread.Set();
            screenThread.Join();

            // Close writer: the remaining data is written to a file and file is closed
            writer.Close();

            stopThread.Dispose();

            // 清理音频录制资源
            //StopAudioRecording();
            waveIn?.Dispose();
            audioWriter?.Dispose();
        }

        void RecordScreen() {
            var frameInterval = TimeSpan.FromSeconds(1 / (double)writer.FramesPerSecond);
            var buffer = new byte[Params.Width * Params.Height * 4];
            Task videoWriteTask = null;
            var timeTillNextFrame = TimeSpan.Zero;

            while (!stopThread.WaitOne(timeTillNextFrame)) {
                try {
                    var timestamp = DateTime.Now;

                    Screenshot(buffer);

                    // Wait for the previous frame is written
                    videoWriteTask?.Wait();

                    // Start asynchronous (encoding and) writing of the new frame
                    videoWriteTask = videoStream.WriteFrameAsync(true, buffer, 0, buffer.Length);

                    timeTillNextFrame = timestamp + frameInterval - DateTime.Now;
                    if (timeTillNextFrame < TimeSpan.Zero)
                        timeTillNextFrame = TimeSpan.Zero;
                } catch (Exception e) {
                    Console.WriteLine("RecordScreen Error: " + e.ToString());
                }
                
            }

            // Wait for the last frame is written
            videoWriteTask?.Wait();
        }
        
        public void Screenshot(byte[] Buffer) {
            CURSORINFO ci = new CURSORINFO();
            ci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));

            try {
                        
                this.g.CopyFromScreen(Point.Empty, Point.Empty, new Size(Params.Width, Params.Height), CopyPixelOperation.SourceCopy);

                if (GetCursorInfo(out ci) && ci.flags == 1) {
                    Cursor cursor = new Cursor(ci.hCursor);
                    //g.DrawIcon(new Icon(Path.Combine(WinEvents.Utils.res_dir, "cursor.ico")), Cursor.Position.X, Cursor.Position.Y);
                    this.g.DrawIcon(Icon.FromHandle(ci.hCursor), ci.ptScreenPos.X, ci.ptScreenPos.Y);
                }

                this.g.Flush();

                var bits = this.screenBitmap.LockBits(new Rectangle(0, 0, Params.Width, Params.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                Marshal.Copy(bits.Scan0, Buffer, 0, Buffer.Length);
                this.screenBitmap.UnlockBits(bits);
                    
            } catch (Exception e) {
                Console.WriteLine("Avi Recorder Screenshot Error: " + e.ToString());


            }
        }
    }
}
