using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ScreenSnap
{
    public partial class CaptureWindow : Window
    {
        private readonly string _saveFolder;
        private readonly bool _selectRegionOnly;
        private Bitmap? _fullScreenBitmap;
        private Rectangle _virtualBounds;
        private System.Windows.Point _startPoint;
        private bool _isDragging;

        public string SavedFilePath { get; private set; } = string.Empty;
        public Rectangle SelectedRegion { get; private set; }

        public CaptureWindow(string saveFolder, bool selectRegionOnly = false)
        {
            InitializeComponent();
            _saveFolder = saveFolder;
            _selectRegionOnly = selectRegionOnly;
            CaptureFullScreen();
        }

        private void CaptureFullScreen()
        {
            _virtualBounds = System.Windows.Forms.SystemInformation.VirtualScreen;
            _fullScreenBitmap = new Bitmap(_virtualBounds.Width, _virtualBounds.Height, PixelFormat.Format32bppArgb);

            using (var g = Graphics.FromImage(_fullScreenBitmap))
            {
                g.CopyFromScreen(_virtualBounds.Left, _virtualBounds.Top, 0, 0, _virtualBounds.Size);
            }

            BgImage.Source = ConvertBitmapToBitmapSource(_fullScreenBitmap);

            Loaded += (_, _) =>
            {
                var source = PresentationSource.FromVisual(this);
                double dpiX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
                double dpiY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

                Left = _virtualBounds.Left * dpiX;
                Top = _virtualBounds.Top * dpiY;
                Width = _virtualBounds.Width * dpiX;
                Height = _virtualBounds.Height * dpiY;
                FullScreenGeo.Rect = new Rect(0, 0, Width, Height);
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
            SizeBadge.Visibility = Visibility.Visible;
            RootGrid.CaptureMouse();
        }

        private void Grid_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_isDragging) return;

            var current = e.GetPosition(OverlayCanvas);
            double x = Math.Min(_startPoint.X, current.X);
            double y = Math.Min(_startPoint.Y, current.Y);
            double w = Math.Abs(current.X - _startPoint.X);
            double h = Math.Abs(current.Y - _startPoint.Y);

            HoleGeo.Rect = new Rect(x, y, w, h);
            Canvas.SetLeft(SelectionBox, x);
            Canvas.SetTop(SelectionBox, y);
            SelectionBox.Width = w;
            SelectionBox.Height = h;

            var source = PresentationSource.FromVisual(this);
            double scaleX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            double scaleY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

            string prefix = _selectRegionOnly ? "🎥 " : "";
            TxtSize.Text = $"{prefix}{(int)(w * scaleX)} × {(int)(h * scaleY)}";
            Canvas.SetLeft(SizeBadge, x);
            Canvas.SetTop(SizeBadge, y > 30 ? y - 28 : y + h + 6);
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

            int x = Math.Max(0, (int)(Math.Min(_startPoint.X, endPoint.X) * scaleX));
            int y = Math.Max(0, (int)(Math.Min(_startPoint.Y, endPoint.Y) * scaleY));
            int w = (int)(Math.Abs(endPoint.X - _startPoint.X) * scaleX);
            int h = (int)(Math.Abs(endPoint.Y - _startPoint.Y) * scaleY);

            if (_fullScreenBitmap != null && w > 10 && h > 10)
            {
                w = Math.Min(_fullScreenBitmap.Width - x, w);
                h = Math.Min(_fullScreenBitmap.Height - y, h);

                SelectedRegion = new Rectangle(_virtualBounds.Left + x, _virtualBounds.Top + y, w, h);

                if (!_selectRegionOnly)
                {
                    using var cropped = _fullScreenBitmap.Clone(new Rectangle(x, y, w, h), _fullScreenBitmap.PixelFormat);
                    SavedFilePath = Path.Combine(_saveFolder, $"ScreenSnap_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png");
                    cropped.Save(SavedFilePath, ImageFormat.Png);
                }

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
            finally { DeleteObject(hBitmap); }
        }

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);
    }
}
