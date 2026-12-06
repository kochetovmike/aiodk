using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

// OWNED BY THE BATTERY-HISTORY/CRASHES FEATURE (v0.3.1). Stub page from the foundation; replace freely (keep name and constructor).
public sealed partial class CrashesViewModel : PageViewModel
{
    public CrashesViewModel(AppServices services) : base(services, PageKind.Crashes)
    {
    }

    protected override string TitleKey => "Nav_Crashes";

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
