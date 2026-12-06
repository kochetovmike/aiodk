using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

// OWNED BY THE STARTUP/WIFI FEATURE (v0.3.1). Stub page from the foundation; replace freely (keep name and constructor).
public sealed partial class WiFiViewModel : PageViewModel
{
    public WiFiViewModel(AppServices services) : base(services, PageKind.WiFi)
    {
    }

    protected override string TitleKey => "Nav_WiFi";

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
