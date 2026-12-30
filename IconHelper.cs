using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Media.Imaging;

namespace ScreenSnap
{
    public static class IconHelper
    {
        public static Icon CreateTrayIcon()
        {
            using var bmp = DrawAppBitmap(32);
            IntPtr hIcon = bmp.GetHicon();
            return Icon.FromHandle(hIcon);
        }

        public static BitmapImage CreateWindowIcon()
        {
            using var bmp = DrawAppBitmap(64);
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;

            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.StreamSource = ms;
            img.EndInit();
            return img;
        }

        private static Bitmap DrawAppBitmap(int size)
        {
            var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Скругленный бирюзовый фон
            using var bgBrush = new SolidBrush(Color.FromArgb(13, 148, 136)); // #0D9488
            using var path = new GraphicsPath();
            float r = size * 0.25f;
            path.AddArc(0, 0, r, r, 180, 90);
            path.AddArc(size - r, 0, r, r, 270, 90);
            path.AddArc(size - r, size - r, r, r, 0, 90);
            path.AddArc(0, size - r, r, r, 90, 90);
            path.CloseFigure();
            g.FillPath(bgBrush, path);

            // Белая рамка видоискателя и центральный объектив
            using var pen = new Pen(Color.White, size * 0.08f);
            float pad = size * 0.24f;
            g.DrawRectangle(pen, pad, pad, size - pad * 2, size - pad * 2);

            using var dotBrush = new SolidBrush(Color.FromArgb(245, 158, 11)); // Янтарный акцент
            float dot = size * 0.22f;
            g.FillEllipse(dotBrush, (size - dot) / 2f, (size - dot) / 2f, dot, dot);

            return bmp;
        }
    }
}
