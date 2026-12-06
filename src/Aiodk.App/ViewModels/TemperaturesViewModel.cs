using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

// OWNED BY THE SENSORS/DISPLAYS FEATURE (v0.3.1). Stub page from the foundation; replace freely (keep name and constructor).
public sealed partial class TemperaturesViewModel : PageViewModel
{
    public TemperaturesViewModel(AppServices services) : base(services, PageKind.Temperatures)
    {
    }

    protected override string TitleKey => "Nav_Temperatures";

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
