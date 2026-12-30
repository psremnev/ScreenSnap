using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace ScreenSnap
{
    public partial class ToastWindow : Window
    {
        private readonly Action? _onClick;

        public ToastWindow(string hotkeyText, Action? onClick = null)
        {
            InitializeComponent();
            _onClick = onClick;
            TxtTitle.Text = Lang.Get("ToastTitle");
            TxtHint.Text = Lang.Get("ToastHint", hotkeyText);

            Loaded += (_, _) =>
            {
                var workArea = SystemParameters.WorkArea;
                Left = workArea.Right - ActualWidth - 12;
                Top = workArea.Bottom - ActualHeight - 12;

                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
                timer.Tick += (_, _) => { timer.Stop(); Close(); };
                timer.Start();
            };
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Close();
            _onClick?.Invoke();
        }
    }
}
