using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

// OWNED BY THE STARTUP/WIFI FEATURE (v0.3.1). Stub page from the foundation; replace freely (keep name and constructor).
public sealed partial class StartupViewModel : PageViewModel
{
    public StartupViewModel(AppServices services) : base(services, PageKind.Startup)
    {
    }

    protected override string TitleKey => "Nav_Startup";

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
