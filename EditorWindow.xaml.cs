using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ScreenSnap
{
    public partial class EditorWindow : Window
    {
        private readonly string _filePath;
        private BitmapSource? _baseBitmap;
        private SolidColorBrush _activeBrush = new(System.Windows.Media.Color.FromRgb(239, 68, 68));
        private System.Windows.Point _startPoint;
        private UIElement? _currentElement;
        private Polyline? _currentPolyline;
        private System.Windows.Shapes.Rectangle? _blurOutline;
        private bool _isDrawing;

        public EditorWindow(string filePath)
        {
            InitializeComponent();
            Icon = IconHelper.CreateWindowIcon();
            _filePath = filePath;
            LoadImage();
        }

        private void LoadImage()
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(_filePath);
            bmp.EndInit();

            _baseBitmap = bmp;
            TargetImage.Source = _baseBitmap;
            EditorCanvas.Width = bmp.PixelWidth;
            EditorCanvas.Height = bmp.PixelHeight;
        }

        private void Color_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag is string hex)
            {
                var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
                _activeBrush = new SolidColorBrush(color);
            }
        }

        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            _startPoint = e.GetPosition(EditorCanvas);
            _isDrawing = true;

            if (ToolText.IsChecked == true)
            {
                _isDrawing = false;
                AddTextBox(_startPoint);
                return;
            }

            if (ToolRect.IsChecked == true)
            {
                var rect = new System.Windows.Shapes.Rectangle
                {
                    Stroke = _activeBrush,
                    StrokeThickness = 3,
                    RadiusX = 4,
                    RadiusY = 4,
                    Width = 1,
                    Height = 1
                };
                Canvas.SetLeft(rect, _startPoint.X);
                Canvas.SetTop(rect, _startPoint.Y);
                EditorCanvas.Children.Add(rect);
                _currentElement = rect;
            }
                        else if (ToolArrow.IsChecked == true)
            {
                var arrow = new System.Windows.Shapes.Path
                {
                    Data = CreateArrowGeometry(_startPoint, _startPoint),
                    Stroke = _activeBrush,
                    StrokeThickness = 3.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                EditorCanvas.Children.Add(arrow);
                _currentElement = arrow;
            }

            else if (ToolPen.IsChecked == true)
            {
                _currentPolyline = new Polyline
                {
                    Stroke = _activeBrush,
                    StrokeThickness = 4,
                    StrokeLineJoin = PenLineJoin.Round,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                _currentPolyline.Points.Add(_startPoint);
                EditorCanvas.Children.Add(_currentPolyline);
                _currentElement = _currentPolyline;
            }
            else if (ToolBlur.IsChecked == true && _baseBitmap != null)
            {
                var blurImg = new System.Windows.Controls.Image
                {
                    Effect = new BlurEffect { Radius = 18 },
                    Stretch = Stretch.Fill
                };
                Canvas.SetLeft(blurImg, _startPoint.X);
                Canvas.SetTop(blurImg, _startPoint.Y);
                EditorCanvas.Children.Add(blurImg);
                _currentElement = blurImg;

                // Пунктирная рамка-ориентир при выделении области размытия
                _blurOutline = new System.Windows.Shapes.Rectangle
                {
                    Stroke = new SolidColorBrush(System.Windows.Media.Color.FromRgb(20, 184, 166)),
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection { 4, 3 },
                    Width = 1,
                    Height = 1
                };
                Canvas.SetLeft(_blurOutline, _startPoint.X);
                Canvas.SetTop(_blurOutline, _startPoint.Y);
                EditorCanvas.Children.Add(_blurOutline);
            }

            EditorCanvas.CaptureMouse();
        }
                private void Canvas_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_isDrawing) return;
            var pos = e.GetPosition(EditorCanvas);

            if (_currentElement is System.Windows.Shapes.Rectangle rect)
            {
                double x = Math.Min(_startPoint.X, pos.X);
                double y = Math.Min(_startPoint.Y, pos.Y);
                Canvas.SetLeft(rect, x);
                Canvas.SetTop(rect, y);
                rect.Width = Math.Abs(pos.X - _startPoint.X);
                rect.Height = Math.Abs(pos.Y - _startPoint.Y);
            }
            else if (_currentElement is System.Windows.Shapes.Path arrow && ToolArrow.IsChecked == true)
            {
                int idx = EditorCanvas.Children.IndexOf(arrow);
                if (idx >= 0)
                {
                    var updated = CreateArrowPath(_startPoint, pos);
                    EditorCanvas.Children[idx] = updated;
                    _currentElement = updated;
                }
            }
            else if (_currentPolyline != null && ToolPen.IsChecked == true)
            {
                _currentPolyline.Points.Add(pos);
            }
            else if (_currentElement is System.Windows.Controls.Image blurImg && ToolBlur.IsChecked == true && _baseBitmap != null)
            {
                int x = Math.Max(0, (int)Math.Min(_startPoint.X, pos.X));
                int y = Math.Max(0, (int)Math.Min(_startPoint.Y, pos.Y));
                int w = Math.Min(_baseBitmap.PixelWidth - x, Math.Max(1, (int)Math.Abs(pos.X - _startPoint.X)));
                int h = Math.Min(_baseBitmap.PixelHeight - y, Math.Max(1, (int)Math.Abs(pos.Y - _startPoint.Y)));

                if (w > 2 && h > 2)
                {
                    blurImg.Source = new CroppedBitmap(_baseBitmap, new Int32Rect(x, y, w, h));
                    Canvas.SetLeft(blurImg, x);
                    Canvas.SetTop(blurImg, y);
                    blurImg.Width = w;
                    blurImg.Height = h;
                }

                if (_blurOutline != null)
                {
                    Canvas.SetLeft(_blurOutline, x);
                    Canvas.SetTop(_blurOutline, y);
                    _blurOutline.Width = w;
                    _blurOutline.Height = h;
                }
            }
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDrawing) return;
            _isDrawing = false;

            if (_blurOutline != null)
            {
                EditorCanvas.Children.Remove(_blurOutline);
                _blurOutline = null;
            }

            _currentElement = null;
            _currentPolyline = null;
            EditorCanvas.ReleaseMouseCapture();
        }

        private System.Windows.Shapes.Path CreateArrowPath(System.Windows.Point p1, System.Windows.Point p2)
        {
            double dx = p2.X - p1.X;
            double dy = p2.Y - p1.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);

            var geometry = new PathGeometry();
            if (len < 1)
            {
                return new System.Windows.Shapes.Path { Data = geometry, Stroke = _activeBrush, StrokeThickness = 3.5 };
            }

            double angle = Math.Atan2(dy, dx);
            double headLen = Math.Min(18, len * 0.45);
            double headAngle = Math.PI / 6;

            var p3 = new System.Windows.Point(
                p2.X - headLen * Math.Cos(angle - headAngle),
                p2.Y - headLen * Math.Sin(angle - headAngle));
            var p4 = new System.Windows.Point(
                p2.X - headLen * Math.Cos(angle + headAngle),
                p2.Y - headLen * Math.Sin(angle + headAngle));

            var shaft = new PathFigure { StartPoint = p1, IsClosed = false };
            shaft.Segments.Add(new LineSegment(p2, true));

            var head = new PathFigure { StartPoint = p3, IsClosed = false };
            head.Segments.Add(new LineSegment(p2, true));
            head.Segments.Add(new LineSegment(p4, true));

            geometry.Figures.Add(shaft);
            geometry.Figures.Add(head);

            return new System.Windows.Shapes.Path
            {
                Data = geometry,
                Stroke = _activeBrush,
                StrokeThickness = 3.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
        }

        private void AddTextBox(System.Windows.Point pos)
        {
            var tb = new System.Windows.Controls.TextBox
            {
                Text = "Текст...",
                Foreground = _activeBrush,
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, 15, 15, 20)),
                BorderBrush = _activeBrush,
                BorderThickness = new Thickness(1),
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(6, 2, 6, 2)
            };

            tb.LostFocus += (_, _) =>
            {
                tb.BorderThickness = new Thickness(0);
                tb.Background = System.Windows.Media.Brushes.Transparent;
            };

            Canvas.SetLeft(tb, pos.X);
            Canvas.SetTop(tb, pos.Y);
            EditorCanvas.Children.Add(tb);
            tb.Focus();
            tb.SelectAll();
        }

        private void BtnUndo_Click(object sender, RoutedEventArgs e)
        {
            if (EditorCanvas.Children.Count > 1)
            {
                EditorCanvas.Children.RemoveAt(EditorCanvas.Children.Count - 1);
            }
        }

        private RenderTargetBitmap RenderCanvas()
        {
            Keyboard.ClearFocus();
            int width = (int)EditorCanvas.Width;
            int height = (int)EditorCanvas.Height;

            var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            EditorCanvas.Measure(new System.Windows.Size(width, height));
            EditorCanvas.Arrange(new Rect(new System.Windows.Size(width, height)));
            rtb.Render(EditorCanvas);
            return rtb;
        }

        private void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            var rtb = RenderCanvas();
            System.Windows.Clipboard.SetImage(rtb);
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            var rtb = RenderCanvas();
            System.Windows.Clipboard.SetImage(rtb);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));

            using (var fs = new FileStream(_filePath, FileMode.Create))
            {
                encoder.Save(fs);
            }

            Close();
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Z && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                BtnUndo_Click(sender, e);
            }
            else if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                BtnCopy_Click(sender, e);
            }
        }
    }
}
