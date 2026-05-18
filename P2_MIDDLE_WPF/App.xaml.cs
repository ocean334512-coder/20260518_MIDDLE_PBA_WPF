using System.Windows;

namespace P2_MIDDLE_WPF
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            AppState.LoadFromFile();
        }
    }
}
