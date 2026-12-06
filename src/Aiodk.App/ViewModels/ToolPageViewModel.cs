using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

/// <summary>
/// Information page for a tool that isn't available yet (Storage tools, Driver tools). Every one uses the same layout:
/// what it does, an availability notice, a details table (status, risk, admin rights, target) and its safety rules.
/// Storage tools ship only after the safety layer (Aiodk.Core/Safety) passes its tests; driver tools are being scoped.
/// </summary>
public sealed partial class ToolPageViewModel : PageViewModel
{
    private readonly ToolSpec _spec;

    public ToolPageViewModel(AppServices services, PageKind kind) : base(services, kind) => _spec = SpecFor(kind);

    protected override string TitleKey => _spec.TitleKey;

    public override string? Subtitle => L[_spec.TextKey];

    public override bool CanRefresh => false;

    public string Status => L[_spec.StatusKey];
    public string Unavailable => L[_spec.NoticeKey];
    public string Risk => L[_spec.RiskKey];
    public string Admin => L[_spec.AdminKey];
    public string Target => L[_spec.TargetKey];
    public string Safety => L[_spec.SafetyKey];

    /// <summary>Erases or deletes data: the risk badge is red.</summary>
    public bool IsDestructive => _spec.IsDestructive;

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override void Relocalize()
    {
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(Unavailable));
        OnPropertyChanged(nameof(Risk));
        OnPropertyChanged(nameof(Admin));
        OnPropertyChanged(nameof(Target));
        OnPropertyChanged(nameof(Safety));
    }

    /// <summary>Tools that exist only as an information page so far.</summary>
    public static bool IsPlaceholder(PageKind kind) =>
        kind is >= PageKind.Benchmark and <= PageKind.CleanupDrives or PageKind.DriverUpdates;

    private sealed record ToolSpec(
        string TitleKey, string TextKey, string RiskKey, string AdminKey, string TargetKey, string SafetyKey, bool IsDestructive,
        string StatusKey = "Tools_ComingLater", string NoticeKey = "Tools_Unavailable");

    // Risk and admin columns follow the tool map in the architecture plan.
    private static ToolSpec SpecFor(PageKind kind) => kind switch
    {
        PageKind.Benchmark => new("Tools_BenchmarkTitle", "Tools_BenchmarkText", "Tools_RiskLow", "Tools_AdminNotNeeded",
            "Tools_BenchmarkTarget", "Tools_BenchmarkSafety", false),
        PageKind.Format => new("Tools_FormatTitle", "Tools_FormatText", "Tools_RiskHigh", "Tools_AdminRequired",
            "Tools_FormatTarget", "Tools_FormatSafety", true),
        PageKind.Flash => new("Tools_FlashTitle", "Tools_FlashText", "Tools_RiskHighest", "Tools_AdminRequired",
            "Tools_FlashTarget", "Tools_FlashSafety", true),
        PageKind.CleanupComputer => new("Tools_CleanupComputerTitle", "Tools_CleanupComputerText", "Tools_RiskMedium",
            "Tools_AdminSystemFolders", "Tools_CleanupComputerTarget", "Tools_CleanupComputerSafety", true),
        PageKind.CleanupDrives => new("Tools_CleanupDrivesTitle", "Tools_CleanupDrivesText", "Tools_RiskMedium",
            "Tools_AdminNotNeeded", "Tools_CleanupDrivesTarget", "Tools_CleanupDrivesSafety", true),
        PageKind.DriverUpdates => new("Tools_DriverUpdatesTitle", "Tools_DriverUpdatesText", "Tools_RiskDrivers",
            "Tools_AdminRequired", "Tools_DriverUpdatesTarget", "Tools_DriverUpdatesSafety", true,
            "Tools_Tbd", "Tools_DriverUnavailable"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a tool page."),
    };
}
