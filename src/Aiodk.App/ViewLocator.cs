using Aiodk.App.ViewModels;
using Aiodk.App.Views;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace Aiodk.App;

/// <summary>Maps page view models to views with a plain switch: no reflection, trim-safe.</summary>
public sealed class ViewLocator : IDataTemplate
{
    public Control? Build(object? param) => param switch
    {
        DashboardViewModel => new DashboardView(),
        CardsPageViewModel => new CardsPageView(),
        StorageViewModel => new StorageView(),
        PortsViewModel => new PortsView(),
        ToolPageViewModel => new ToolPageView(),
        HomeViewModel => new HomeView(),
        SpeedTestViewModel => new SpeedTestView(),
        NetToolViewModel => new NetToolView(),
        _ => new TextBlock { Text = param?.GetType().Name },
    };

    public bool Match(object? data) => data is PageViewModel;
}
