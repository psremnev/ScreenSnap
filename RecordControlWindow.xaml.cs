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
        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _sw = new();
        public string SavedVideoPath { get; }

        public RecordControlWindow(Rectangle region, string saveFolder)
        {
            InitializeComponent();
            SavedVideoPath = Path.Combine(saveFolder, $"ScreenSnap_Video_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.avi");

            _recorder = new AviRecorder(region, SavedVideoPath, fps: 15);
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _timer.Tick += (_, _) => TxtTimer.Text = _sw.Elapsed.ToString(@"mm\:ss");

            Loaded += (_, _) =>
            {
                var workArea = SystemParameters.WorkArea;
                Left = (workArea.Width - ActualWidth) / 2 + workArea.Left;
                Top = workArea.Top + 12;

                _sw.Start();
                _timer.Start();
                _recorder.Start();
            };
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private async void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            IsEnabled = false;
            TxtTimer.Text = "Сохранение...";
            _timer.Stop();
            _sw.Stop();

            await _recorder.StopAsync();
            _recorder.Dispose();
            Close();
        }
    }
}
