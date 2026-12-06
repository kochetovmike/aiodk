using Avalonia.Controls;

namespace Aiodk.App.Controls;

/// <summary>Shows a <see cref="ViewModels.ProbeSection"/>: loading line, or a message card for non-Ok statuses.</summary>
public sealed partial class StatusCard : UserControl
{
    public StatusCard() => InitializeComponent();
}
