using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

public sealed record ToolItem(string Title, string Description, string Risk, bool IsDestructive);

/// <summary>Destructive tools are listed but not available in v0.1; they ship only after the safety layer passes its tests.</summary>
public sealed partial class ToolsViewModel : PageViewModel
{
    public ToolsViewModel(AppServices services) : base(services, PageKind.Tools) => Rebuild();

    protected override string TitleKey => "Tools_Title";

    public override string? Subtitle => L["Tools_Subtitle"];

    public override bool CanRefresh => false;

    public IReadOnlyList<ToolItem> Tools { get; private set; } = [];

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override void Relocalize()
    {
        Rebuild();
        OnPropertyChanged(nameof(Tools));
    }

    private void Rebuild() => Tools =
    [
        new(L["Tools_BenchmarkTitle"], L["Tools_BenchmarkText"], L["Tools_RiskLow"], false),
        new(L["Tools_FormatTitle"], L["Tools_FormatText"], L["Tools_RiskHigh"], true),
        new(L["Tools_FlashTitle"], L["Tools_FlashText"], L["Tools_RiskHighest"], true),
        new(L["Tools_CleanupTitle"], L["Tools_CleanupText"], L["Tools_RiskMedium"], true),
    ];
}
