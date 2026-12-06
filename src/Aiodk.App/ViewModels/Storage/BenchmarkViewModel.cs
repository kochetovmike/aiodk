using Aiodk.App.Services;

namespace Aiodk.App.ViewModels.Storage;

// OWNED BY THE BENCHMARK FEATURE. Stub page created by the foundation; replace freely.
public sealed partial class BenchmarkViewModel : PageViewModel
{
    public BenchmarkViewModel(AppServices services) : base(services, PageKind.Benchmark)
    {
    }

    protected override string TitleKey => "Tools_BenchmarkTitle";

    public override bool CanRefresh => false;

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
