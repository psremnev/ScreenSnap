using Microsoft.Win32;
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
        public ObservableCollection<ScreenshotItem> Screenshots { get; } = new();

        public MainWindow()
        {
            InitializeComponent();
            Icon = IconHelper.CreateWindowIcon();
            _settings = AppSettings.Load();

            _saveFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ScreenSnap");
            Directory.CreateDirectory(_saveFolder);
            HistoryList.ItemsSource = Screenshots;

            TxtHotkey.Text = _settings.HotkeyText;
            SetupTrayIcon();
            LoadHistory();

            ChkAutoStart.IsChecked = IsAutoStartEnabled();
            _isInitializing = false;

            Loaded += (_, _) =>
            {
                Hide();
                // Показываем собственное уведомление поверх режима «Не беспокоить»
                var toast = new ToastWindow(_settings.HotkeyText, StartCapture);
                toast.Show();
            };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var helper = new WindowInteropHelper(this);
            var source = HwndSource.FromHwnd(helper.Handle);
            source?.AddHook(HwndHook);
            ApplyHotkey();
        }

        private void ApplyHotkey()
        {
            var helper = new WindowInteropHelper(this);
            if (helper.Handle == IntPtr.Zero) return;

            UnregisterHotKey(helper.Handle, HOTKEY_ID);
            bool ok = RegisterHotKey(helper.Handle, HOTKEY_ID, _settings.Modifiers, _settings.KeyCode);
            TxtStatus.Text = ok
                ? $"Активна горячая клавиша: {_settings.HotkeyText}"
                : $"Не удалось занять {_settings.HotkeyText} (занята другой программой).";
            if (_notifyIcon != null)
            {
                _notifyIcon.Text = $"ScreenSnap ({_settings.HotkeyText})";
            }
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
                Icon = IconHelper.CreateTrayIcon(),
                Visible = true,
                Text = $"ScreenSnap ({_settings.HotkeyText})"
            };

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Открыть", null, (_, _) => ShowMainWindow());
            menu.Items.Add("Сделать скриншот", null, (_, _) => StartCapture());
            menu.Items.Add("Записать область", null, (_, _) => StartVideoRecording());
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Выход", null, (_, _) => ExitApplication());

            _notifyIcon.ContextMenuStrip = menu;

            // Одиночный клик ЛКМ по иконке в трее открывает окно
            _notifyIcon.MouseClick += (_, args) =>
            {
                if (args.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    ShowMainWindow();
                }
            };
        }
                private void CenterOnScreen()
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Left + (workArea.Width - Width) / 2;
            Top = workArea.Top + (workArea.Height - Height) / 2;
        }

        private void ShowMainWindow()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = WindowState.Normal;
            CenterOnScreen();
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
            UnregisterHotKey(helper.Handle, HOTKEY_ID);
            _notifyIcon?.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        private void TxtHotkey_GotFocus(object sender, RoutedEventArgs e) => TxtHotkey.Text = "Нажмите комбинацию...";
        private void TxtHotkey_LostFocus(object sender, RoutedEventArgs e) => TxtHotkey.Text = _settings.HotkeyText;

        private void TxtHotkey_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            e.Handled = true;
            Key key = (e.Key == Key.System ? e.SystemKey : e.Key);

            if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift ||
                key == Key.LWin || key == Key.RWin)
            {
                return;
            }

            uint mods = 0;
            var parts = new List<string>();
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) { mods |= 0x0002; parts.Add("Ctrl"); }
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) { mods |= 0x0001; parts.Add("Alt"); }
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) { mods |= 0x0004; parts.Add("Shift"); }

            uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            parts.Add(key == Key.Snapshot ? "PrintScreen" : key.ToString());

            _settings.Modifiers = mods;
            _settings.KeyCode = vk;
            _settings.HotkeyText = string.Join(" + ", parts);
            _settings.Save();

            TxtHotkey.Text = _settings.HotkeyText;
            Keyboard.ClearFocus();
            ApplyHotkey();
        }

        private void BtnResetHotkey_Click(object sender, RoutedEventArgs e)
        {
            _settings.Modifiers = 0;
            _settings.KeyCode = 0x2C;
            _settings.HotkeyText = "PrintScreen";
            _settings.Save();
            TxtHotkey.Text = _settings.HotkeyText;
            ApplyHotkey();
        }

        private void BtnCapture_Click(object sender, RoutedEventArgs e) => StartCapture();
        private void BtnRecordVideo_Click(object sender, RoutedEventArgs e) => StartVideoRecording();

        public async void StartCapture()
        {
            bool wasVisible = IsVisible;
            if (wasVisible) Hide();

            await Task.Delay(180);

            var captureWin = new CaptureWindow(_saveFolder, selectRegionOnly: false);
            if (captureWin.ShowDialog() == true && !string.IsNullOrEmpty(captureWin.SavedFilePath))
            {
                LoadHistory();
                var editor = new EditorWindow(captureWin.SavedFilePath);
                editor.ShowDialog();
                LoadHistory();
            }

            if (wasVisible) ShowMainWindow();
        }

        public async void StartVideoRecording()
        {
            bool wasVisible = IsVisible;
            if (wasVisible) Hide();

            await Task.Delay(180);

            var captureWin = new CaptureWindow(_saveFolder, selectRegionOnly: true);
            if (captureWin.ShowDialog() == true)
            {
                var recorderWin = new RecordControlWindow(captureWin.SelectedRegion, _saveFolder);
                recorderWin.ShowDialog();

                if (File.Exists(recorderWin.SavedVideoPath))
                {
                    Process.Start("explorer.exe", $"/select,\"{recorderWin.SavedVideoPath}\"");
                }
            }

            if (wasVisible) ShowMainWindow();
        }

        private void BtnOpenFolder_Click(object sender, RoutedEventArgs e) => Process.Start("explorer.exe", _saveFolder);

        private void Thumbnail_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is string path && File.Exists(path))
            {
                var editor = new EditorWindow(path);
                editor.ShowDialog();
                LoadHistory();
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
                    bmp.DecodePixelWidth = 320;
                    bmp.UriSource = new Uri(file);
                    bmp.EndInit();
                    bmp.Freeze();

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
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        key.SetValue(APP_NAME, $"\"{exePath}\"");
                    }
                }
                else
                {
                    key.DeleteValue(APP_NAME, false);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Не удалось изменить настройки автозапуска: {ex.Message}",
                    "ScreenSnap", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
