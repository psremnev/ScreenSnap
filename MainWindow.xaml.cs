using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace ScreenSnap
{
    public class ScreenshotItem
    {
        public string FilePath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public BitmapImage? Thumbnail { get; set; }
    }

    public partial class MainWindow : Window
    {
        private const int HOTKEY_ID = 9000;
        private const uint VK_SNAPSHOT = 0x2C;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private System.Windows.Forms.NotifyIcon? _notifyIcon;
        private readonly string _saveFolder;
        public ObservableCollection<ScreenshotItem> Screenshots { get; } = new();

        public MainWindow()
        {
            InitializeComponent();
            _saveFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ScreenSnap");
            Directory.CreateDirectory(_saveFolder);
            HistoryList.ItemsSource = Screenshots;

            SetupTrayIcon();
            LoadHistory();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var helper = new WindowInteropHelper(this);
            var source = HwndSource.FromHwnd(helper.Handle);
            source?.AddHook(HwndHook);
            RegisterHotKey(helper.Handle, HOTKEY_ID, 0, VK_SNAPSHOT);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                StartCapture();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void SetupTrayIcon()
        {
            _notifyIcon = new System.Windows.Forms.NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Visible = true,
                Text = "ScreenSnap (PrintScreen — захват)"
            };

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Сделать скриншот", null, (_, _) => StartCapture());
            menu.Items.Add("Открыть рабочую область", null, (_, _) => ShowMainWindow());
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Выход", null, (_, _) => ExitApplication());

            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.DoubleClick += (_, _) => ShowMainWindow();
        }

        private void ShowMainWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = true;
            Hide();
        }

        private void ExitApplication()
        {
            var helper = new WindowInteropHelper(this);
            UnregisterHotKey(helper.Handle, HOTKEY_ID);
            _notifyIcon?.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        private void BtnCapture_Click(object sender, RoutedEventArgs e) => StartCapture();

        public async void StartCapture()
        {
            bool wasVisible = IsVisible;
            if (wasVisible) Hide();

            await Task.Delay(180);

            var captureWin = new CaptureWindow(_saveFolder);
            if (captureWin.ShowDialog() == true && !string.IsNullOrEmpty(captureWin.SavedFilePath))
            {
                LoadHistory();
                var editor = new EditorWindow(captureWin.SavedFilePath);
                editor.ShowDialog();
                LoadHistory();
            }

            if (wasVisible) ShowMainWindow();
        }

        private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            Process.Start("explorer.exe", _saveFolder);
        }

        private void Thumbnail_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is string path && File.Exists(path))
            {
                var editor = new EditorWindow(path);
                editor.ShowDialog();
                LoadHistory();
            }
        }

        private void LoadHistory()
        {
            Screenshots.Clear();
            var files = Directory.GetFiles(_saveFolder, "*.png")
                                 .OrderByDescending(File.GetCreationTime)
                                 .Take(30);

            foreach (var file in files)
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 300;
                    bmp.UriSource = new Uri(file);
                    bmp.EndInit();

                    Screenshots.Add(new ScreenshotItem
                    {
                        FilePath = file,
                        FileName = Path.GetFileName(file),
                        Thumbnail = bmp
                    });
                }
                catch { }
            }
        }
    }
}
