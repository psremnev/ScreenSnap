using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ScreenSnap
{
    public partial class RecordOverlayWindow : Window
    {
        private const int WH_MOUSE_LL = 14;
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_KEYDOWN = 0x0100;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;

        private delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT { public System.Drawing.Point pt; }

        private readonly System.Drawing.Rectangle _regionPx;
        private readonly AppSettings _settings;
        private readonly LowLevelHookProc _mouseProc;
        private readonly LowLevelHookProc _keyProc;
        private IntPtr _mouseHookId = IntPtr.Zero;
        private IntPtr _keyHookId = IntPtr.Zero;
        private readonly DispatcherTimer _keyHideTimer;

        private bool _drawMode;
        private Polyline? _currentLine;

        public RecordOverlayWindow(System.Drawing.Rectangle regionPx, AppSettings settings)
        {
            InitializeComponent();
            _regionPx = regionPx;
            _settings = settings;

            _mouseProc = MouseHookCallback;
            _keyProc = KeyHookCallback;

            _keyHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) };
            _keyHideTimer.Tick += (_, _) => { _keyHideTimer.Stop(); KeyBadge.Visibility = Visibility.Collapsed; };

            Loaded += (_, _) =>
            {
                var source = PresentationSource.FromVisual(this);
                double dpiX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
                double dpiY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

                Left = _regionPx.Left * dpiX;
                Top = _regionPx.Top * dpiY;
                Width = _regionPx.Width * dpiX;
                Height = _regionPx.Height * dpiY;

                SetClickThrough(true);

                using var curProcess = Process.GetCurrentProcess();
                using var curModule = curProcess.MainModule!;
                IntPtr hMod = GetModuleHandle(curModule.ModuleName);

                if (_settings.ShowClickCircle)
                    _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);
                if (_settings.ShowKeystrokes)
                    _keyHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc, hMod, 0);
            };

            Closed += (_, _) =>
            {
                if (_mouseHookId != IntPtr.Zero) UnhookWindowsHookEx(_mouseHookId);
                if (_keyHookId != IntPtr.Zero) UnhookWindowsHookEx(_keyHookId);
            };
        }

        public void SetDrawMode(bool enabled)
        {
            _drawMode = enabled;
            SetClickThrough(!enabled);
            DrawCanvas.Background = enabled
                ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0))
                : System.Windows.Media.Brushes.Transparent;
            Cursor = enabled ? System.Windows.Input.Cursors.Pen : System.Windows.Input.Cursors.Arrow;
        }

        public void ClearDrawings() => DrawCanvas.Children.Clear();

        private void SetClickThrough(bool transparent)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if (transparent)
                SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT);
            else
                SetWindowLong(hwnd, GWL_EXSTYLE, exStyle & ~WS_EX_TRANSPARENT);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_LBUTTONDOWN && !_drawMode)
            {
                var hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                if (_regionPx.Contains(hookStruct.pt))
                {
                    Dispatcher.BeginInvoke(() => ShowClickRipple(hookStruct.pt.X - _regionPx.Left, hookStruct.pt.Y - _regionPx.Top));
                }
            }
            return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private void ShowClickRipple(int pxX, int pxY)
        {
            var source = PresentationSource.FromVisual(this);
            double dpiX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
            double dpiY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

            var circle = new Ellipse
            {
                Width = 34,
                Height = 34,
                Stroke = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68)),
                Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, 239, 68, 68)),
                StrokeThickness = 2.5,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(circle, pxX * dpiX - 17);
            Canvas.SetTop(circle, pxY * dpiY - 17);
            DrawCanvas.Children.Add(circle);

            var anim = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(450));
            anim.Completed += (_, _) => DrawCanvas.Children.Remove(circle);
            circle.BeginAnimation(OpacityProperty, anim);
        }

        private IntPtr KeyHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
            {
                int vk = Marshal.ReadInt32(lParam);
                var key = KeyInterop.KeyFromVirtualKey(vk);
                Dispatcher.BeginInvoke(() =>
                {
                    TxtKeys.Text = $"⌨ {key}";
                    KeyBadge.Visibility = Visibility.Visible;
                    _keyHideTimer.Stop();
                    _keyHideTimer.Start();
                });
            }
            return CallNextHookEx(_keyHookId, nCode, wParam, lParam);
        }

        private void DrawCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_drawMode) return;
            _currentLine = new Polyline
            {
                Stroke = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68)),
                StrokeThickness = 4,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            _currentLine.Points.Add(e.GetPosition(DrawCanvas));
            DrawCanvas.Children.Add(_currentLine);
            DrawCanvas.CaptureMouse();
        }

        private void DrawCanvas_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_drawMode && _currentLine != null)
            {
                _currentLine.Points.Add(e.GetPosition(DrawCanvas));
            }
        }

        private void DrawCanvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_currentLine != null)
            {
                _currentLine = null;
                DrawCanvas.ReleaseMouseCapture();
            }
        }
    }
}
