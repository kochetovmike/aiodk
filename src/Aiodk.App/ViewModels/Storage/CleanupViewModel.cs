using Aiodk.App.Services;

namespace Aiodk.App.ViewModels.Storage;

// OWNED BY THE CLEANUP FEATURE. Stub page created by the foundation; replace freely.
public sealed partial class CleanupViewModel : PageViewModel
{
    public CleanupViewModel(AppServices services, PageKind kind) : base(services, kind)
    {
    }

    protected override string TitleKey => Kind == PageKind.CleanupComputer ? "Tools_CleanupComputerTitle" : "Tools_CleanupDrivesTitle";

    public override bool CanRefresh => false;

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
