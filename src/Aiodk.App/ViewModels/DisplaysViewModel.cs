using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

// OWNED BY THE SENSORS/DISPLAYS FEATURE (v0.3.1). Stub page from the foundation; replace freely (keep name and constructor).
public sealed partial class DisplaysViewModel : PageViewModel
{
    public DisplaysViewModel(AppServices services) : base(services, PageKind.Displays)
    {
    }

    protected override string TitleKey => "Nav_Displays";

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
