using System.Windows;

namespace ScreenSnap
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var mainWin = new MainWindow();
            // Окно создается в памяти (регистрирует иконку в трее и горячую клавишу), но не показывается
        }
    }
}
