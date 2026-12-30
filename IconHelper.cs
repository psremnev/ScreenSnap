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

            float inset = size * 0.04f;
            float w = size - inset * 2;
            float r = size * 0.26f;

            // Тёмный фон в цвет окна (#16161A) + тонкая бирюзовая рамка (#14B8A6)
            using var path = CreateRoundedRect(inset, inset, w, w, r);
            using var bgBrush = new SolidBrush(Color.FromArgb(22, 22, 26));
            using var borderPen = new Pen(Color.FromArgb(20, 184, 166), Math.Max(1.2f, size * 0.05f));
            g.FillPath(bgBrush, path);
            g.DrawPath(borderPen, path);

            // Выступ видоискателя сверху камеры
            float topW = size * 0.26f;
            float topH = size * 0.11f;
            float topX = (size - topW) / 2f;
            float topY = size * 0.25f;
            using var camBrush = new SolidBrush(Color.FromArgb(244, 244, 245)); // Светло-серый #F4F4F5
            using var topPath = CreateRoundedRect(topX, topY, topW, topH + 2, size * 0.04f);
            g.FillPath(camBrush, topPath);

            // Основной корпус фотоаппарата
            float bodyW = size * 0.62f;
            float bodyH = size * 0.40f;
            float bodyX = (size - bodyW) / 2f;
            float bodyY = topY + topH * 0.8f;
            using var bodyPath = CreateRoundedRect(bodyX, bodyY, bodyW, bodyH, size * 0.08f);
            g.FillPath(camBrush, bodyPath);

            // Тёмное кольцо вокруг объектива
            float lensOuter = size * 0.24f;
            float lensX = (size - lensOuter) / 2f;
            float lensY = bodyY + (bodyH - lensOuter) / 2f;
            using var ringBrush = new SolidBrush(Color.FromArgb(22, 22, 26));
            g.FillEllipse(ringBrush, lensX, lensY, lensOuter, lensOuter);

            // Бирюзовая линза объектива (#14B8A6)
            float lensInner = size * 0.14f;
            float innerX = (size - lensInner) / 2f;
            float innerY = bodyY + (bodyH - lensInner) / 2f;
            using var lensBrush = new SolidBrush(Color.FromArgb(20, 184, 166));
            g.FillEllipse(lensBrush, innerX, innerY, lensInner, lensInner);

            // Маленькая точка вспышки справа сверху на корпусе
            float flashSize = Math.Max(1.5f, size * 0.055f);
            using var flashBrush = new SolidBrush(Color.FromArgb(20, 184, 166));
            g.FillEllipse(flashBrush, bodyX + bodyW - flashSize * 2.1f, bodyY + flashSize * 1.1f, flashSize, flashSize);

            return bmp;
        }

        private static GraphicsPath CreateRoundedRect(float x, float y, float width, float height, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + width - d, y, d, d, 270, 90);
            path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
            path.AddArc(x, y + height - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
