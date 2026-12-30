using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ScreenSnap
{
    public class MediaItem
    {
        public string FilePath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public bool IsVideo { get; set; }
        public Visibility VideoBadgeVisibility => IsVideo ? Visibility.Visible : Visibility.Collapsed;
        public ImageSource? Thumbnail { get; set; }
    }

    public partial class MainWindow : Window
    {
        private const int HOTKEY_SCREENSHOT_ID = 9000;
        private const int HOTKEY_VIDEO_ID = 9001;
        private const int HOTKEY_STOP_VIDEO_ID = 9002;
        private const string AUTOSTART_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string APP_NAME = "ScreenSnap";

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private System.Windows.Forms.NotifyIcon? _notifyIcon;
        private readonly string _saveFolder;
        private AppSettings _settings;
        private bool _isInitializing = true;
        private RecordControlWindow? _activeRecorderWin;
        public ObservableCollection<MediaItem> MediaItems { get; } = new();

        public MainWindow()
        {
            InitializeComponent();
            Icon = IconHelper.CreateWindowIcon();
            _settings = AppSettings.Load();
            Lang.Current = _settings.Language;

            _saveFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ScreenSnap");
            Directory.CreateDirectory(_saveFolder);
            HistoryList.ItemsSource = MediaItems;

            TxtHotkey.Text = _settings.HotkeyText;
            TxtVideoHotkey.Text = _settings.VideoHotkeyText;
            TxtStopVideoHotkey.Text = _settings.StopVideoHotkeyText;
            ChkClickCircle.IsChecked = _settings.ShowClickCircle;
            ChkLiveDraw.IsChecked = _settings.EnableLiveDraw;
            ChkShowKeys.IsChecked = _settings.ShowKeystrokes;

            ApplyLanguage();
            SetupTrayIcon();

            ChkAutoStart.IsChecked = IsAutoStartEnabled();
            _isInitializing = false;

            Loaded += (_, _) =>
            {
                Hide();
                new ToastWindow(_settings.HotkeyText, StartCapture).Show();
                LoadHistory();
            };
        }

        private void BtnLang_Click(object sender, RoutedEventArgs e)
        {
            _settings.Language = _settings.Language == "ru" ? "en" : "ru";
            _settings.Save();
            Lang.Current = _settings.Language;

            ApplyLanguage();
            SetupTrayIcon();
            ApplyHotkeys();
        }

        private void ApplyLanguage()
        {
            BtnLang.Content = _settings.Language.ToUpper();
            BtnCapture.Content = Lang.Get("BtnScreenshot");
            BtnRecord.Content = Lang.Get("BtnRecord");
            BtnFolder.Content = Lang.Get("BtnFolder");
            BtnClear.Content = Lang.Get("BtnClear");
            ChkAutoStart.Content = Lang.Get("ChkAutoStart");
            LblSnapKey.Text = Lang.Get("LblSnapKey");
            LblRecKey.Text = Lang.Get("LblRecKey");
            LblStopKey.Text = Lang.Get("LblStopKey");
            ChkClickCircle.Content = Lang.Get("ChkClickCircle");
            ChkLiveDraw.Content = Lang.Get("ChkLiveDraw");
            ChkShowKeys.Content = Lang.Get("ChkShowKeys");
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var helper = new WindowInteropHelper(this);
            var source = HwndSource.FromHwnd(helper.Handle);
            source?.AddHook(HwndHook);
            ApplyHotkeys();
        }

        private void ApplyHotkeys()
        {
            var helper = new WindowInteropHelper(this);
            if (helper.Handle == IntPtr.Zero) return;

            UnregisterHotKey(helper.Handle, HOTKEY_SCREENSHOT_ID);
            UnregisterHotKey(helper.Handle, HOTKEY_VIDEO_ID);
            UnregisterHotKey(helper.Handle, HOTKEY_STOP_VIDEO_ID);

            bool okSnap = RegisterHotKey(helper.Handle, HOTKEY_SCREENSHOT_ID, _settings.Modifiers, _settings.KeyCode);
            bool okVid = RegisterHotKey(helper.Handle, HOTKEY_VIDEO_ID, _settings.VideoModifiers, _settings.VideoKeyCode);
            bool okStop = RegisterHotKey(helper.Handle, HOTKEY_STOP_VIDEO_ID, _settings.StopVideoModifiers, _settings.StopVideoKeyCode);

            TxtStatus.Text = (okSnap && okVid && okStop)
                ? Lang.Get("StatusKeys", _settings.HotkeyText, _settings.VideoHotkeyText, _settings.StopVideoHotkeyText)
                : Lang.Get("StatusBusy");

            if (_notifyIcon != null)
            {
                _notifyIcon.Text = $"ScreenSnap ({_settings.HotkeyText})";
            }
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_SCREENSHOT_ID)
                {
                    StartCapture();
                    handled = true;
                }
                else if (id == HOTKEY_VIDEO_ID)
                {
                    StartVideoRecording();
                    handled = true;
                }
                else if (id == HOTKEY_STOP_VIDEO_ID)
                {
                    _activeRecorderWin?.StopRecordingExternally();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void SetupTrayIcon()
        {
            _notifyIcon?.Dispose();
            _notifyIcon = new System.Windows.Forms.NotifyIcon
            {
                Icon = IconHelper.CreateTrayIcon(),
                Visible = true,
                Text = $"ScreenSnap ({_settings.HotkeyText})"
            };

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add(Lang.Get("TrayOpen"), null, (_, _) => ShowMainWindow());
            menu.Items.Add(Lang.Get("TraySnap"), null, (_, _) => StartCapture());
            menu.Items.Add(Lang.Get("TrayRec"), null, (_, _) => StartVideoRecording());
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add(Lang.Get("TrayExit"), null, (_, _) => ExitApplication());

            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.MouseClick += (_, args) =>
            {
                if (args.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    ShowMainWindow();
                }
            };
        }
                private void PositionBottomRight()
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 12;
            Top = workArea.Bottom - Height - 12;
        }

        private void ShowMainWindow()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = WindowState.Normal;
            PositionBottomRight();
            Activate();
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void BtnCloseToTray_Click(object sender, RoutedEventArgs e) => Hide();

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = true;
            Hide();
        }

        private void ExitApplication()
        {
            var helper = new WindowInteropHelper(this);
            UnregisterHotKey(helper.Handle, HOTKEY_SCREENSHOT_ID);
            UnregisterHotKey(helper.Handle, HOTKEY_VIDEO_ID);
            UnregisterHotKey(helper.Handle, HOTKEY_STOP_VIDEO_ID);
            _notifyIcon?.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        private void TxtHotkey_GotFocus(object sender, RoutedEventArgs e) => TxtHotkey.Text = Lang.Get("PressCombo");
        private void TxtHotkey_LostFocus(object sender, RoutedEventArgs e) => TxtHotkey.Text = _settings.HotkeyText;
        private void TxtVideoHotkey_GotFocus(object sender, RoutedEventArgs e) => TxtVideoHotkey.Text = Lang.Get("PressCombo");
        private void TxtVideoHotkey_LostFocus(object sender, RoutedEventArgs e) => TxtVideoHotkey.Text = _settings.VideoHotkeyText;
        private void TxtStopVideoHotkey_GotFocus(object sender, RoutedEventArgs e) => TxtStopVideoHotkey.Text = Lang.Get("PressCombo");
        private void TxtStopVideoHotkey_LostFocus(object sender, RoutedEventArgs e) => TxtStopVideoHotkey.Text = _settings.StopVideoHotkeyText;

        private static bool TryParseHotkey(System.Windows.Input.KeyEventArgs e, out uint mods, out uint vk, out string text)
        {
            mods = 0; vk = 0; text = "";
            Key key = (e.Key == Key.System ? e.SystemKey : e.Key);
            if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift ||
                key == Key.LWin || key == Key.RWin) return false;

            var parts = new List<string>();
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) { mods |= 0x0002; parts.Add("Ctrl"); }
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) { mods |= 0x0001; parts.Add("Alt"); }
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) { mods |= 0x0004; parts.Add("Shift"); }

            vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            parts.Add(key == Key.Snapshot ? "PrintScreen" : key.ToString());
            text = string.Join(" + ", parts);
            return true;
        }

        private void TxtHotkey_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            e.Handled = true;
            if (!TryParseHotkey(e, out uint mods, out uint vk, out string text)) return;
            _settings.Modifiers = mods; _settings.KeyCode = vk; _settings.HotkeyText = text;
            _settings.Save();
            TxtHotkey.Text = text;
            Keyboard.ClearFocus();
            ApplyHotkeys();
        }

        private void TxtVideoHotkey_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            e.Handled = true;
            if (!TryParseHotkey(e, out uint mods, out uint vk, out string text)) return;
            _settings.VideoModifiers = mods; _settings.VideoKeyCode = vk; _settings.VideoHotkeyText = text;
            _settings.Save();
            TxtVideoHotkey.Text = text;
            Keyboard.ClearFocus();
            ApplyHotkeys();
        }

        private void TxtStopVideoHotkey_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            e.Handled = true;
            if (!TryParseHotkey(e, out uint mods, out uint vk, out string text)) return;
            _settings.StopVideoModifiers = mods; _settings.StopVideoKeyCode = vk; _settings.StopVideoHotkeyText = text;
            _settings.Save();
            TxtStopVideoHotkey.Text = text;
            Keyboard.ClearFocus();
            ApplyHotkeys();
        }

        private void BtnResetHotkey_Click(object sender, RoutedEventArgs e)
        {
            _settings.Modifiers = 0; _settings.KeyCode = 0x2C; _settings.HotkeyText = "PrintScreen";
            _settings.Save(); TxtHotkey.Text = _settings.HotkeyText; ApplyHotkeys();
        }

        private void BtnResetVideoHotkey_Click(object sender, RoutedEventArgs e)
        {
            _settings.VideoModifiers = 0x0002 | 0x0004; _settings.VideoKeyCode = 0x56; _settings.VideoHotkeyText = "Ctrl + Shift + V";
            _settings.Save(); TxtVideoHotkey.Text = _settings.VideoHotkeyText; ApplyHotkeys();
        }

        private void BtnResetStopVideoHotkey_Click(object sender, RoutedEventArgs e)
        {
            _settings.StopVideoModifiers = 0x0002 | 0x0004; _settings.StopVideoKeyCode = 0x53; _settings.StopVideoHotkeyText = "Ctrl + Shift + S";
            _settings.Save(); TxtStopVideoHotkey.Text = _settings.StopVideoHotkeyText; ApplyHotkeys();
        }

        private void VideoOption_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _settings.ShowClickCircle = ChkClickCircle.IsChecked == true;
            _settings.EnableLiveDraw = ChkLiveDraw.IsChecked == true;
            _settings.ShowKeystrokes = ChkShowKeys.IsChecked == true;
            _settings.Save();
        }

        private void BtnCapture_Click(object sender, RoutedEventArgs e) => StartCapture();
        private void BtnRecordVideo_Click(object sender, RoutedEventArgs e) => StartVideoRecording();

        public async void StartCapture()
        {
            bool wasVisible = IsVisible;
            if (wasVisible) Hide();
            await Task.Delay(160);

            var captureWin = new CaptureWindow(_saveFolder, selectRegionOnly: false);
            if (captureWin.ShowDialog() == true && !string.IsNullOrEmpty(captureWin.SavedFilePath))
            {
                var editor = new EditorWindow(captureWin.SavedFilePath);
                editor.ShowDialog();
                LoadHistory();
            }

            if (wasVisible) ShowMainWindow();
        }

        public async void StartVideoRecording()
        {
            if (_activeRecorderWin != null) return;
            bool wasVisible = IsVisible;
            if (wasVisible) Hide();
            await Task.Delay(160);

            var captureWin = new CaptureWindow(_saveFolder, selectRegionOnly: true);
            if (captureWin.ShowDialog() == true)
            {
                _activeRecorderWin = new RecordControlWindow(captureWin.SelectedRegion, _saveFolder, _settings);
                _activeRecorderWin.ShowDialog();
                _activeRecorderWin = null;
                LoadHistory();
            }

            if (wasVisible) ShowMainWindow();
        }

        private void BtnOpenFolder_Click(object sender, RoutedEventArgs e) => Process.Start("explorer.exe", _saveFolder);

        private void MediaItem_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is string path && File.Exists(path))
            {
                if (path.EndsWith(".avi", StringComparison.OrdinalIgnoreCase))
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                }
                else
                {
                    var editor = new EditorWindow(path);
                    editor.ShowDialog();
                    LoadHistory();
                }
            }
        }

        private void BtnDeleteItem_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is System.Windows.Controls.Button btn && btn.Tag is string path && File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                    LoadHistory();
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Не удалось удалить файл: {ex.Message}",
                        "ScreenSnap", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void BtnClearAll_Click(object sender, RoutedEventArgs e)
        {
            if (MediaItems.Count == 0) return;

            var result = System.Windows.MessageBox.Show(
                Lang.Get("ClearConfirm"),
                "ScreenSnap",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                var files = Directory.GetFiles(_saveFolder, "*.*")
                                     .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                                 f.EndsWith(".avi", StringComparison.OrdinalIgnoreCase));
                foreach (var file in files)
                {
                    File.Delete(file);
                }
                LoadHistory();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Не удалось удалить некоторые файлы: {ex.Message}",
                    "ScreenSnap", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

                private void LoadHistory()
        {
            MediaItems.Clear();
            var files = Directory.GetFiles(_saveFolder, "*.*")
                                 .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                             f.EndsWith(".avi", StringComparison.OrdinalIgnoreCase))
                                 .OrderByDescending(File.GetCreationTime)
                                 .Take(30);

            foreach (var file in files)
            {
                try
                {
                    bool isVideo = file.EndsWith(".avi", StringComparison.OrdinalIgnoreCase);
                    ImageSource? thumb = isVideo ? CreateVideoPlaceholder() : LoadFreshThumbnail(file);

                    MediaItems.Add(new MediaItem
                    {
                        FilePath = file,
                        FileName = Path.GetFileName(file),
                        IsVideo = isVideo,
                        Thumbnail = thumb
                    });
                }
                catch { }
            }
        }

        private static BitmapImage LoadFreshThumbnail(string filePath)
        {
            byte[] bytes = File.ReadAllBytes(filePath);
            using var ms = new MemoryStream(bytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 300;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }

        private static DrawingImage CreateVideoPlaceholder()
        {
            var group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing(
                new SolidColorBrush(System.Windows.Media.Color.FromRgb(24, 24, 30)),
                null,
                new RectangleGeometry(new Rect(0, 0, 220, 120))));
            return new DrawingImage(group);
        }

        private bool IsAutoStartEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(AUTOSTART_KEY, false);
            return key?.GetValue(APP_NAME) != null;
        }

        private void ChkAutoStart_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(AUTOSTART_KEY, true);
                if (key == null) return;
                if (ChkAutoStart.IsChecked == true)
                {
                    string? exePath = Environment.ProcessPath;
                    if (!string.IsNullOrEmpty(exePath)) key.SetValue(APP_NAME, $"\"{exePath}\"");
                }
                else
                {
                    key.DeleteValue(APP_NAME, false);
                }
            }
            catch { }
        }
    }
}
