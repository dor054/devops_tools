using System.Windows;
using SwitchHostsWpf.Services;
using SwitchHostsWpf.ViewModels;
using SwitchHostsWpf.Views;

namespace SwitchHostsWpf;

/// <summary>
/// Composition root: constructs the services and the main window, wiring them together.
/// A tiny hand-rolled composition is enough here; no DI container is warranted for one window.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        IHostsService hostsService = new HostsService();
        IDialogService dialogService = new DialogService();
        var viewModel = new MainViewModel(hostsService, dialogService);

        var window = new MainWindow { DataContext = viewModel };
        window.Show();
    }
}
