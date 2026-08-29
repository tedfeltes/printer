using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PNC1050.ControlPanel.ViewModels;
using PNC1050.ControlPanel.Views;

namespace PNC1050.ControlPanel;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var splash = new SplashWindow();
            desktop.MainWindow = splash;
            splash.Opened += async (_, _) =>
            {
                await splash.RunIntroAsync();
                var main = new MainWindow
                {
                    DataContext = new MainViewModel()
                };
                desktop.MainWindow = main;
                main.Show();
                splash.Close();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
