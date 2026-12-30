using System.Windows;

namespace ScreenSnap
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (_, args) =>
            {
                System.Windows.MessageBox.Show($"Ошибка: {args.Exception.Message}",
                    "ScreenSnap", MessageBoxButton.OK, MessageBoxImage.Warning);
                args.Handled = true;
            };

            var mainWin = new MainWindow();
        }
    }
}
