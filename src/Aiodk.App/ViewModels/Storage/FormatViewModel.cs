using Aiodk.App.Services;

namespace Aiodk.App.ViewModels.Storage;

// OWNED BY THE FORMAT FEATURE. Stub page created by the foundation; replace freely.
public sealed partial class FormatViewModel : PageViewModel
{
    public FormatViewModel(AppServices services) : base(services, PageKind.Format)
    {
    }

    protected override string TitleKey => "Tools_FormatTitle";

    public override bool CanRefresh => false;

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
