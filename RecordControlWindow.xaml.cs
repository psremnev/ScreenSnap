using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace ScreenSnap
{
    public partial class RecordControlWindow : Window
    {
        private readonly AviRecorder _recorder;
        private readonly RecordOverlayWindow _overlay;
        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _sw = new();
        public string SavedVideoPath { get; }

        public RecordControlWindow(Rectangle region, string saveFolder, AppSettings settings)
        {
            InitializeComponent();
            BtnDrawToggle.Content = Lang.Get("RecMarker");
            BtnStop.Content = Lang.Get("RecStop", settings.StopVideoHotkeyText);
            SavedVideoPath = Path.Combine(saveFolder, $"ScreenSnap_Video_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.avi");

            if (!settings.EnableLiveDraw)
            {
                BtnDrawToggle.Visibility = Visibility.Collapsed;
                BtnClearDraw.Visibility = Visibility.Collapsed;
            }

            _overlay = new RecordOverlayWindow(region, settings);
            _recorder = new AviRecorder(region, SavedVideoPath, fps: 15);
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _timer.Tick += (_, _) => TxtTimer.Text = _sw.Elapsed.ToString(@"mm\:ss");

            Loaded += (_, _) =>
            {
                _overlay.Show();

                var workArea = SystemParameters.WorkArea;
                Left = (workArea.Width - ActualWidth) / 2 + workArea.Left;
                Top = workArea.Top + 12;

                _sw.Start();
                _timer.Start();
                _recorder.Start();
            };
        }

        private void BtnDrawToggle_Changed(object sender, RoutedEventArgs e)
        {
            _overlay.SetDrawMode(BtnDrawToggle.IsChecked == true);
        }

        private void BtnClearDraw_Click(object sender, RoutedEventArgs e)
        {
            _overlay.ClearDrawings();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        public void StopRecordingExternally()
        {
            if (IsEnabled) BtnStop_Click(this, new RoutedEventArgs());
        }
        
        private async void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            IsEnabled = false;
            TxtTimer.Text = Lang.Get("RecSaving");
            _timer.Stop();
            _sw.Stop();

            await _recorder.StopAsync();
            _recorder.Dispose();
            _overlay.Close();
            Close();
        }
    }
}
