using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ScreenSnap
{
    public class AviRecorder : IDisposable
    {
        private readonly Rectangle _region;
        private readonly string _filePath;
        private readonly int _fps;
        private CancellationTokenSource? _cts;
        private Task? _recordTask;

        [StructLayout(LayoutKind.Sequential)]
        private struct CURSORINFO { public int cbSize; public int flags; public IntPtr hCursor; public Point ptScreenPos; }

        [DllImport("user32.dll")]
        private static extern bool GetCursorInfo(ref CURSORINFO pci);

        [DllImport("user32.dll")]
        private static extern bool DrawIcon(IntPtr hDC, int X, int Y, IntPtr hIcon);

        public AviRecorder(Rectangle region, string filePath, int fps = 15)
        {
            // Делаем ширину и высоту четными для совместимости со всеми видеоплеерами
            int w = region.Width % 2 == 0 ? region.Width : region.Width - 1;
            int h = region.Height % 2 == 0 ? region.Height : region.Height - 1;
            _region = new Rectangle(region.X, region.Y, Math.Max(16, w), Math.Max(16, h));
            _filePath = filePath;
            _fps = fps;
        }

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _recordTask = Task.Run(() => RecordLoop(_cts.Token));
        }

        public async Task StopAsync()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                if (_recordTask != null) await _recordTask;
            }
        }

        private void RecordLoop(CancellationToken token)
        {
            var frames = new List<byte[]>();
            var jpegEncoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            var encParams = new EncoderParameters(1);
            encParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);

            using var bmp = new Bitmap(_region.Width, _region.Height, PixelFormat.Format24bppRgb);
            using var g = Graphics.FromImage(bmp);

            int delayMs = 1000 / _fps;
            while (!token.IsCancellationRequested)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                g.CopyFromScreen(_region.Left, _region.Top, 0, 0, _region.Size);

                // Отрисовка курсора мыши в кадре
                var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() };
                if (GetCursorInfo(ref ci) && ci.flags == 1)
                {
                    IntPtr hdc = g.GetHdc();
                    DrawIcon(hdc, ci.ptScreenPos.X - _region.Left, ci.ptScreenPos.Y - _region.Top, ci.hCursor);
                    g.ReleaseHdc(hdc);
                }

                using var ms = new MemoryStream();
                bmp.Save(ms, jpegEncoder, encParams);
                frames.Add(ms.ToArray());

                int sleep = delayMs - (int)sw.ElapsedMilliseconds;
                if (sleep > 0) Thread.Sleep(sleep);
            }

            WriteMjpegAvi(_filePath, _region.Width, _region.Height, _fps, frames);
        }

        private static void WriteMjpegAvi(string path, int width, int height, int fps, List<byte[]> frames)
        {
            if (frames.Count == 0) return;
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);

            int moviDataSize = frames.Sum(f => 8 + f.Length + (f.Length % 2));
            int idxSize = frames.Count * 16;
            int riffSize = 4 + (8 + 192) + (8 + 4 + moviDataSize) + (8 + idxSize);

            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(riffSize);
            bw.Write(Encoding.ASCII.GetBytes("AVI "));

            // LIST hdrl
            bw.Write(Encoding.ASCII.GetBytes("LIST"));
            bw.Write(192);
            bw.Write(Encoding.ASCII.GetBytes("hdrl"));

            // avih
            bw.Write(Encoding.ASCII.GetBytes("avih"));
            bw.Write(56);
            bw.Write(1000000 / fps);
            bw.Write(width * height * 3 * fps);
            bw.Write(0);
            bw.Write(0x10); // AVIF_HASINDEX
            bw.Write(frames.Count);
            bw.Write(0);
            bw.Write(1);
            bw.Write(frames.Max(f => f.Length));
            bw.Write(width);
            bw.Write(height);
            bw.Write(new byte[16]);

            // LIST strl
            bw.Write(Encoding.ASCII.GetBytes("LIST"));
            bw.Write(116);
            bw.Write(Encoding.ASCII.GetBytes("strl"));

            // strh
            bw.Write(Encoding.ASCII.GetBytes("strh"));
            bw.Write(56);
            bw.Write(Encoding.ASCII.GetBytes("vids"));
            bw.Write(Encoding.ASCII.GetBytes("MJPG"));
            bw.Write(0);
            bw.Write((short)0);
            bw.Write((short)0);
            bw.Write(0);
            bw.Write(1);
            bw.Write(fps);
            bw.Write(0);
            bw.Write(frames.Count);
            bw.Write(frames.Max(f => f.Length));
            bw.Write(-1);
            bw.Write(0);
            bw.Write((short)0); bw.Write((short)0); bw.Write((short)width); bw.Write((short)height);

            // strf
            bw.Write(Encoding.ASCII.GetBytes("strf"));
            bw.Write(40);
            bw.Write(40);
            bw.Write(width);
            bw.Write(height);
            bw.Write((short)1);
            bw.Write((short)24);
            bw.Write(Encoding.ASCII.GetBytes("MJPG"));
            bw.Write(width * height * 3);
            bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);

            // LIST movi
            bw.Write(Encoding.ASCII.GetBytes("LIST"));
            bw.Write(4 + moviDataSize);
            bw.Write(Encoding.ASCII.GetBytes("movi"));

            var offsets = new List<(int offset, int len)>();
            int curOffset = 4;
            foreach (var frame in frames)
            {
                bw.Write(Encoding.ASCII.GetBytes("00dc"));
                bw.Write(frame.Length);
                bw.Write(frame);
                if (frame.Length % 2 != 0) bw.Write((byte)0);

                offsets.Add((curOffset, frame.Length));
                curOffset += 8 + frame.Length + (frame.Length % 2);
            }

            // idx1
            bw.Write(Encoding.ASCII.GetBytes("idx1"));
            bw.Write(idxSize);
            foreach (var (offset, len) in offsets)
            {
                bw.Write(Encoding.ASCII.GetBytes("00dc"));
                bw.Write(0x10);
                bw.Write(offset);
                bw.Write(len);
            }
        }

        public void Dispose() => _cts?.Dispose();
    }
}
