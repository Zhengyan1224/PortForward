using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Zhengyan.PortForward.Core.Services;
using Zhengyan.PortForward.GUI.ViewModels;
using Zhengyan.PortForward.GUI.Views;

namespace Zhengyan.PortForward.GUI;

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
            var configPath = ConfigPathResolver.ResolveConfigPath();
            var viewModel = new MainWindowViewModel(
                new ConfigStore(configPath),
                new PortForwardService(new SshClientFactory()));

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
