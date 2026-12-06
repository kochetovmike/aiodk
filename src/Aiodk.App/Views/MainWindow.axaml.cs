using Aiodk.App.ViewModels;
using Avalonia;
using Avalonia.Controls;

namespace Aiodk.App.Views;

public sealed partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // Only the visible page polls: stop polling while minimized.
        if (change.Property == WindowStateProperty && DataContext is MainViewModel main)
        {
            main.SetWindowVisible(WindowState != WindowState.Minimized);
        }
    }
}
