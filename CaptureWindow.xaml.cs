using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ScreenSnap
{
    public partial class CaptureWindow : Window
    {
        private readonly string _saveFolder;
        private Bitmap? _fullScreenBitmap;
        private BitmapSource? _fullScreenSource;
        private System.Windows.Point _startPoint;
        private bool _isDragging;

        public string SavedFilePath { get; private set; } = string.Empty;

        public CaptureWindow(string saveFolder)
        {
            InitializeComponent();
            _saveFolder = saveFolder;
            CaptureFullScreen();
        }

        private void CaptureFullScreen()
        {
            var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
            _fullScreenBitmap = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

            using (var g = Graphics.FromImage(_fullScreenBitmap))
            {
                g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size);
            }

            _fullScreenSource = ConvertBitmapToBitmapSource(_fullScreenBitmap);
            BgImage.Source = _fullScreenSource;

            // Позиционируем окно на весь виртуальный экран с учетом DPI
            Loaded += (_, _) =>
            {
                var source = PresentationSource.FromVisual(this);
                double dpiX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
                double dpiY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

                Left = bounds.Left * dpiX;
                Top = bounds.Top * dpiY;
                Width = bounds.Width * dpiX;
                Height = bounds.Height * dpiY;
            };
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                _fullScreenBitmap?.Dispose();
                DialogResult = false;
                Close();
            }
        }

        private void Grid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            _startPoint = e.GetPosition(OverlayCanvas);
            _isDragging = true;
            SelectionBox.Visibility = Visibility.Visible;
            SelectionPreview.Visibility = Visibility.Visible;
            SizeBadge.Visibility = Visibility.Visible;
            RootGrid.CaptureMouse();
        }

        private void Grid_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_isDragging || _fullScreenSource == null) return;

            var current = e.GetPosition(OverlayCanvas);
            double x = Math.Min(_startPoint.X, current.X);
            double y = Math.Min(_startPoint.Y, current.Y);
            double w = Math.Abs(current.X - _startPoint.X);
            double h = Math.Abs(current.Y - _startPoint.Y);

            Canvas.SetLeft(SelectionBox, x);
            Canvas.SetTop(SelectionBox, y);
            SelectionBox.Width = w;
            SelectionBox.Height = h;

            // Показываем не затемненный участок внутри рамки
            var source = PresentationSource.FromVisual(this);
            double scaleX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            double scaleY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

            int px = Math.Max(0, (int)(x * scaleX));
            int py = Math.Max(0, (int)(y * scaleY));
            int pw = Math.Min(_fullScreenSource.PixelWidth - px, Math.Max(1, (int)(w * scaleX)));
            int ph = Math.Min(_fullScreenSource.PixelHeight - py, Math.Max(1, (int)(h * scaleY)));

            if (pw > 1 && ph > 1)
            {
                SelectionPreview.Source = new CroppedBitmap(_fullScreenSource, new Int32Rect(px, py, pw, ph));
                Canvas.SetLeft(SelectionPreview, x);
                Canvas.SetTop(SelectionPreview, y);
            }

            TxtSize.Text = $"{pw} × {ph}";
            Canvas.SetLeft(SizeBadge, x);
            Canvas.SetTop(SizeBadge, y > 26 ? y - 24 : y + h + 4);
        }

        private void Grid_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            RootGrid.ReleaseMouseCapture();

            var endPoint = e.GetPosition(OverlayCanvas);
            var source = PresentationSource.FromVisual(this);
            double scaleX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            double scaleY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

            int x = (int)(Math.Min(_startPoint.X, endPoint.X) * scaleX);
            int y = (int)(Math.Min(_startPoint.Y, endPoint.Y) * scaleY);
            int w = (int)(Math.Abs(endPoint.X - _startPoint.X) * scaleX);
            int h = (int)(Math.Abs(endPoint.Y - _startPoint.Y) * scaleY);

            if (w > 5 && h > 5 && _fullScreenBitmap != null)
            {
                var cropRect = new Rectangle(x, y, w, h);
                using var cropped = _fullScreenBitmap.Clone(cropRect, _fullScreenBitmap.PixelFormat);
                string fileName = $"ScreenSnap_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png";
                SavedFilePath = Path.Combine(_saveFolder, fileName);
                cropped.Save(SavedFilePath, ImageFormat.Png);

                _fullScreenBitmap.Dispose();
                DialogResult = true;
            }
            else
            {
                _fullScreenBitmap?.Dispose();
                DialogResult = false;
            }

            Close();
        }

        private static BitmapSource ConvertBitmapToBitmapSource(Bitmap bitmap)
        {
            var hBitmap = bitmap.GetHbitmap();
            try
            {
                return System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            }
            finally
            {
                DeleteObject(hBitmap);
            }
        }

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);
    }
}
