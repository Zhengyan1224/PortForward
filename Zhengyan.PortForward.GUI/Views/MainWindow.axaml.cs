using Avalonia.Controls;
using Avalonia.Interactivity;
using Zhengyan.PortForward.GUI.ViewModels;

namespace Zhengyan.PortForward.GUI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.StopAllSessionsAsync();
        }

        base.OnClosing(e);
    }

    private async void SaveConfig_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.SaveAsync();
        }
    }

    private void AddServer_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.AddServer();
        }
    }

    private async void TestConnection_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ServerTabViewModel server })
        {
            await server.TestConnectionAsync();
        }
    }

    private async void StartAllMappings_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ServerTabViewModel server })
        {
            await server.StartAllAsync();
        }
    }

    private async void StopAllMappings_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ServerTabViewModel server })
        {
            await server.StopAllAsync();
        }
    }

    private async void DeleteServer_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Button { Tag: ServerTabViewModel server })
        {
            await server.StopAllAsync();
            viewModel.RemoveServer(server);
        }
    }

    private void AddMapping_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ServerTabViewModel server })
        {
            server.AddEmptyPortMapping();
        }
    }

    private async void StartMapping_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PortMappingItemViewModel mapping })
        {
            await mapping.Owner.StartMappingAsync(mapping);
        }
    }

    private async void StopMapping_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PortMappingItemViewModel mapping })
        {
            await mapping.Owner.StopMappingAsync(mapping);
        }
    }

    private async void DeleteMapping_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PortMappingItemViewModel mapping })
        {
            await mapping.Owner.StopMappingAsync(mapping);
            mapping.Owner.RemovePortMapping(mapping);
        }
    }
}
