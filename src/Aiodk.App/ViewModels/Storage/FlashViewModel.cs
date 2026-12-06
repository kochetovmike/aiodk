using Aiodk.App.Services;

namespace Aiodk.App.ViewModels.Storage;

// OWNED BY THE FLASH FEATURE. Stub page created by the foundation; replace freely.
public sealed partial class FlashViewModel : PageViewModel
{
    public FlashViewModel(AppServices services) : base(services, PageKind.Flash)
    {
    }

    protected override string TitleKey => "Tools_FlashTitle";

    public override bool CanRefresh => false;

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
