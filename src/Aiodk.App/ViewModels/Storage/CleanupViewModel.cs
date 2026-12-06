using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Aiodk.App.Localization;
using Aiodk.App.Services;
using Aiodk.Core.Abstractions;
using Aiodk.Core.Cleanup;
using Aiodk.Core.Helper;
using Aiodk.Core.Models;
using Aiodk.Core.Safety;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aiodk.App.ViewModels.Storage;

/// <summary>A volume of a removable disk the drive cleanup may scan.</summary>
public sealed record CleanupVolumeChoice(string Root, string Letter, string Display, DiskInfo Disk)
{
    public override string ToString() => Display;
}

/// <summary>One planned item in the expandable list of a category.</summary>
public sealed record CleanupPathRow(string Path, string Size);

/// <summary>One category of the reviewed plan: tick box, size, count, notes and its biggest items.</summary>
public sealed partial class CleanupCategoryRow : ObservableObject
{
    /// <summary>Paths shown per category; the rest are only counted.</summary>
    public const int MaxPaths = 200;

    private IReadOnlyList<CleanupPathRow>? _paths;

    public CleanupCategoryRow(CategoryPlan plan, bool helperAvailable)
    {
        Plan = plan;
        HelperAvailable = helperAvailable;
        IsSelected = CanSelect && plan.Info.SelectedByDefault;
    }

    private static Localizer L => Localizer.Instance;

    public CategoryPlan Plan { get; }
    public CleanupCategory Id => Plan.Id;
    public bool HelperAvailable { get; }
    public bool NeedsAdmin => Plan.Info.RequiresAdmin;

    /// <summary>The scan couldn't see everything; the helper re-scans with the same rules (admin categories only).</summary>
    public bool NeedsRescanInHelper => NeedsAdmin && !Plan.IsComplete && Plan.Problem is null;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExpandText), nameof(Paths), nameof(MoreText), nameof(HasMore))]
    public partial bool IsExpanded { get; set; }

    public bool CanSelect
    {
        get
        {
            if (Plan.Problem is not null || (NeedsAdmin && !HelperAvailable))
            {
                return false;
            }

            if (Plan.Info.IsRecycleBin)
            {
                return Plan.RecycleBin is { Items: > 0 };
            }

            return Plan.Count > 0 || (NeedsAdmin && Plan.InaccessibleFolders > 0);
        }
    }

    public string Name => L["Clean_Cat" + Id];
    public string Description => L["Clean_CatDesc" + Id];

    public string SizeText => Plan.Problem is not null ? Fmt.Missing
        : NeedsRescanInHelper ? (Plan.TotalBytes > 0 ? "≥ " + Fmt.Bytes(Plan.TotalBytes) : L["Clean_SizeUnknown"])
        : Fmt.Bytes(Plan.TotalBytes);

    public string CountText => Plan.Problem is not null ? ""
        : Plan.Info.IsRecycleBin ? Count("Clean_RecycleItems", Plan.TotalItems)
        : Id == CleanupCategory.EmptyFolders ? Count("Clean_Folders", Plan.Folders)
        : Count("Clean_Files", Plan.Files);

    public string? Note
    {
        get
        {
            if (Plan.Problem is { } p)
            {
                return L["Clean_Problem" + p];
            }

            if (NeedsAdmin && !HelperAvailable)
            {
                return L["Clean_NoteNoHelper"];
            }

            var notes = new List<string>();
            if (Plan.InaccessibleFolders > 0)
            {
                notes.Add(NeedsAdmin ? L["Clean_NoteAdminUnreadable"] : L.Format("Clean_NoteInaccessible", Plan.InaccessibleFolders, Fmt.Number(Plan.InaccessibleFolders)));
            }

            if (Plan.Truncated)
            {
                notes.Add(L.Format("Clean_NoteTruncated", Fmt.Number(Plan.Count)));
            }

            if (notes.Count == 0 && Plan.IsEmpty)
            {
                notes.Add(L["Clean_NothingFound"]);
            }

            return notes.Count == 0 ? null : string.Join(" ", notes);
        }
    }

    public bool HasNote => Note is not null;

    public bool CanExpand => !Plan.Info.IsRecycleBin && Plan.Count > 0;

    public string ExpandText => IsExpanded ? L["Clean_HideItems"] : L["Clean_ShowItems"];

    /// <summary>The biggest planned files (at most <see cref="MaxPaths"/>), built only when expanded.</summary>
    public IReadOnlyList<CleanupPathRow> Paths
    {
        get
        {
            if (!IsExpanded)
            {
                return [];
            }

            if (_paths is null)
            {
                var rows = Plan.Largest(MaxPaths).Select(i => new CleanupPathRow(i.Path, Fmt.Bytes(i.Size))).ToList();
                if (rows.Count == 0)
                {
                    // Only folders (empty-folder category): list them.
                    rows = [.. Plan.Items.Take(MaxPaths).Select(i => new CleanupPathRow(i.Path, ""))];
                }

                _paths = rows;
            }

            return _paths;
        }
    }

    public bool HasMore => IsExpanded && Plan.Count > Paths.Count;

    public string MoreText => HasMore ? L.Format("Clean_MoreItems", Plan.Count - Paths.Count, Fmt.Number(Plan.Count - Paths.Count)) : "";

    private static string Count(string key, long n) => L.Format(key, n, Fmt.Number(n));

    [RelayCommand]
    private void ToggleExpand() => IsExpanded = !IsExpanded;

    public void Relocalize()
    {
        _paths = null;
        OnPropertyChanged(string.Empty);
    }
}

/// <summary>
/// "Clean up computer" and "Clean up drives": scan → reviewed plan (tick categories, expand to see items) → confirm →
/// execute only the plan → report. Ordinary categories run in-process; administrator categories go to the elevated helper
/// in one batch after one UAC prompt. All deletes go through <see cref="CleanupExecutor"/>, which re-checks every item.
/// </summary>
public sealed partial class CleanupViewModel : PageViewModel
{
    private CancellationTokenSource? _cts;
    private CleanupPlan? _plan;
    private CleanupRunResult? _lastResult;
    private string? _lastAdminError;

    public CleanupViewModel(AppServices services, PageKind kind) : base(services, kind)
    {
        StatusText = L["Clean_Ready"];
    }

    protected override string TitleKey => Kind == PageKind.CleanupComputer ? "Tools_CleanupComputerTitle" : "Tools_CleanupDrivesTitle";

    public override string? Subtitle => L[IsDrives ? "Clean_SubtitleDrives" : "Clean_SubtitleComputer"];

    public override bool CanRefresh => false;

    /// <summary>Audit log for the in-process part (the helper keeps its own). Tests point it at a temp file.</summary>
    internal AuditLog Audit { get; set; } = new(AuditLog.DefaultPath());

    private ICleanupPlatform Platform => Services.Backend.Cleanup;

    public bool IsDrives => Kind == PageKind.CleanupDrives;
    public bool IsComputer => !IsDrives;
    public bool IsSupported => Platform.IsSupported;
    public bool IsUnsupported => !IsSupported;

    public string PermanentNote => L[IsDrives ? "Clean_PermanentDrives" : "Clean_PermanentComputer"];

    public ObservableCollection<CleanupCategoryRow> Rows { get; } = [];
    public ObservableCollection<CleanupVolumeChoice> Volumes { get; } = [];
    public ObservableCollection<string> Log { get; } = [];
    public ObservableCollection<string> ResultLines { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    public partial CleanupVolumeChoice? SelectedVolume { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoVolumes))]
    public partial bool VolumesLoaded { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVolumeError))]
    public partial string? VolumeError { get; set; }

    public bool HasVolumeError => !string.IsNullOrEmpty(VolumeError);
    public bool HasNoVolumes => VolumesLoaded && Volumes.Count == 0 && !HasVolumeError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand), nameof(CleanCommand), nameof(CancelCommand), nameof(RefreshVolumesCommand))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; set; }

    public bool HasError => !string.IsNullOrEmpty(Error);

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CleanCommand))]
    public partial bool HasPlan { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CleanCommand))]
    public partial bool IsConfirmOpen { get; set; }

    [ObservableProperty]
    public partial string ConfirmText { get; set; } = "";

    [ObservableProperty]
    public partial bool HasResult { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "";

    public bool HasLog => Log.Count > 0;

    public IReadOnlyList<CleanupCategoryRow> SelectedRows => [.. Rows.Where(r => r.IsSelected && r.CanSelect)];

    public string SelectedText
    {
        get
        {
            var rows = SelectedRows;
            var bytes = rows.Sum(r => r.Plan.TotalBytes);
            return L.Format("Clean_Selected", Fmt.Bytes(bytes), rows.Count);
        }
    }

    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (IsDrives && IsSupported)
        {
            await LoadVolumesAsync(cancellationToken);
        }
    }

    // ---- Drives ----

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task RefreshVolumesAsync() => LoadVolumesAsync(CancellationToken.None);

    private async Task LoadVolumesAsync(CancellationToken cancellationToken)
    {
        VolumeError = null;
        var keep = SelectedVolume?.Root;
        try
        {
            var result = await Services.Backend.Disks.GetAsync(cancellationToken);
            Volumes.Clear();
            if (result.Data is { } report)
            {
                foreach (var v in RemovableVolumes(report.Disks))
                {
                    Volumes.Add(v);
                }
            }
            else
            {
                VolumeError = L.Format("Clean_DrivesReadFailed", result.Message ?? "");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            VolumeError = L.Format("Clean_DrivesReadFailed", ex.Message);
        }

        SelectedVolume = Volumes.FirstOrDefault(v => v.Root == keep) ?? Volumes.FirstOrDefault();
        VolumesLoaded = true;
        OnPropertyChanged(nameof(HasNoVolumes));
    }

    /// <summary>
    /// Lettered volumes of removable disks (USB, SD, MMC) that are online and writable. The system disk never appears, and a
    /// volume carrying the system drive letter is left out as well.
    /// </summary>
    public static IReadOnlyList<CleanupVolumeChoice> RemovableVolumes(IEnumerable<DiskInfo> disks)
    {
        var systemDrive = DiskTargetPickerViewModel.SystemDrive;
        var systemLetter = systemDrive?.Trim().TrimEnd('\\', ':').ToUpperInvariant();
        var list = new List<CleanupVolumeChoice>();
        foreach (var verdict in TargetPolicy.EvaluateAll(disks, new TargetPolicyOptions(Advanced: true), systemDrive))
        {
            var d = verdict.Disk;
            if (!TargetPolicy.IsRemovableMedia(d) || d.IsOffline || d.IsReadOnly)
            {
                continue;
            }

            foreach (var v in d.Volumes)
            {
                var letter = v.DriveLetter?.Trim().TrimEnd('\\', ':').ToUpperInvariant();
                if (letter is not { Length: 1 } || !char.IsAsciiLetter(letter[0]) || letter == systemLetter)
                {
                    continue;
                }

                var label = string.IsNullOrWhiteSpace(v.Label) ? Localizer.Instance["Picker_NoLabel"] : v.Label.Trim();
                var details = string.Join(", ", new[] { v.FileSystem, v.SizeBytes is { } s ? Fmt.Bytes(s) : null }.Where(x => !string.IsNullOrEmpty(x)));
                var display = $"{letter}: {label} ({details}) · {d.Model.Trim()}";
                list.Add(new CleanupVolumeChoice(letter + @":\", letter, display, d));
            }
        }

        return list;
    }

    // ---- Scan ----

    public bool CanScan => IsIdle && IsSupported && (IsComputer || SelectedVolume is not null);

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync()
    {
        var cts = StartRun();
        var token = cts.Token;
        ClearPlan();
        HasResult = false;
        ResultLines.Clear();
        Log.Clear();
        OnPropertyChanged(nameof(HasLog));
        var drive = IsDrives ? SelectedVolume?.Root : null;
        var progress = new Progress<CleanupScanProgress>(p =>
        {
            if (!token.IsCancellationRequested)
            {
                StatusText = L.Format("Clean_Scanning", L["Clean_Cat" + p.Category]);
            }
        });
        try
        {
            var scanner = new CleanupScanner(Platform);
            var scope = IsDrives ? CleanupScope.Drive : CleanupScope.Computer;
            var cutoff = DateTimeOffset.UtcNow;
            var plan = await Task.Run(() => scanner.Scan(scope, drive, cutoff, progress, token), token);
            _plan = plan;
            var helper = Services.Backend.Helper.IsSupported;
            foreach (var c in plan.Categories)
            {
                var row = new CleanupCategoryRow(c, helper);
                row.PropertyChanged += OnRowChanged;
                Rows.Add(row);
            }

            HasPlan = true;
            StatusText = L["Clean_ScanDone"];
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            StatusText = L["Clean_ScanCancelled"];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Error = L.Format("Clean_ScanFailed", ex.Message);
            StatusText = L["Clean_Ready"];
        }
        finally
        {
            EndRun(cts);
            NotifySelection();
        }
    }

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CleanupCategoryRow.IsSelected))
        {
            NotifySelection();
        }
    }

    private void NotifySelection()
    {
        OnPropertyChanged(nameof(SelectedText));
        OnPropertyChanged(nameof(SelectedRows));
        CleanCommand.NotifyCanExecuteChanged();
    }

    // ---- Clean ----

    public bool CanClean => IsIdle && HasPlan && !IsConfirmOpen && SelectedRows.Count > 0;

    [RelayCommand(CanExecute = nameof(CanClean))]
    private void Clean()
    {
        var rows = SelectedRows;
        if (rows.Count == 0)
        {
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine(L["Clean_ConfirmIntro"]);
        sb.AppendLine(L[IsDrives ? "Clean_ConfirmPermanentDrive" : "Clean_ConfirmPermanent"]);
        sb.AppendLine();
        foreach (var r in rows)
        {
            sb.Append("• ");
            sb.AppendLine(r.Plan.Info.IsRecycleBin ? L.Format("Clean_ConfirmLineRecycle", r.Name, r.SizeText, r.CountText)
                : r.NeedsRescanInHelper ? L.Format("Clean_ConfirmLineRescan", r.Name)
                : L.Format("Clean_ConfirmLine", r.Name, r.SizeText, r.CountText));
        }

        var admin = rows.Where(r => r.NeedsAdmin).Select(r => r.Name).ToList();
        if (admin.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine(L.Format("Clean_ConfirmAdmin", string.Join(", ", admin)));
        }

        if (IsDrives && SelectedVolume is { } v)
        {
            sb.AppendLine();
            sb.AppendLine(L.Format("Clean_ConfirmDrive", v.Display));
        }

        if (AppServices.DryRun)
        {
            sb.AppendLine();
            sb.AppendLine(L["Clean_ConfirmDryRun"]);
        }

        ConfirmText = sb.ToString().TrimEnd();
        IsConfirmOpen = true;
    }

    [RelayCommand]
    private void CancelConfirm() => IsConfirmOpen = false;

    [RelayCommand]
    private async Task ConfirmCleanAsync()
    {
        if (!IsConfirmOpen || _plan is not { } plan)
        {
            return;
        }

        IsConfirmOpen = false;
        var rows = SelectedRows;
        if (rows.Count == 0)
        {
            return;
        }

        var cts = StartRun();
        var token = cts.Token;
        Log.Clear();
        ResultLines.Clear();
        HasResult = false;
        _lastAdminError = null;
        var results = new List<CleanupCategoryResult>();
        var cancelled = false;
        try
        {
            if (IsDrives && !await DriveStillRemovableAsync(token))
            {
                Error = L["Clean_DriveChanged"];
                return;
            }

            var local = rows.Where(r => !r.NeedsAdmin).Select(r => r.Id).ToList();
            var admin = rows.Where(r => r.NeedsAdmin).Select(r => r.Id).ToList();
            var dryRun = AppServices.DryRun;

            if (local.Count > 0)
            {
                var progress = new Progress<CleanupRunProgress>(p =>
                {
                    Progress = 100 * p.Fraction * (admin.Count > 0 ? 0.5 : 1);
                    StatusText = L.Format("Clean_Cleaning", L["Clean_Cat" + p.Category]);
                });
                var executor = new CleanupExecutor(Platform);
                var run = await Task.Run(() => executor.Execute(plan, local, dryRun, progress, token), CancellationToken.None);
                results.AddRange(run.Categories);
                cancelled |= run.Cancelled;
                foreach (var r in run.Categories)
                {
                    AuditCategory(r, run.DryRun, run.Cancelled);
                }
            }

            if (admin.Count > 0 && !token.IsCancellationRequested)
            {
                StatusText = L["Clean_WaitingForAdmin"];
                AddLog(L["Clean_WaitingForAdmin"]);
                var payload = CleanPathsProtocol.Build(plan, admin);
                var helperProgress = new Progress<HelperProgress>(p =>
                {
                    if (p.IsLog)
                    {
                        AddLog(p.Text ?? "");
                    }
                    else if (p.Fraction is { } f)
                    {
                        Progress = 100 * (local.Count > 0 ? 0.5 + f / 2 : f);
                        StatusText = L["Clean_CleaningAdmin"];
                    }
                });
                try
                {
                    var element = JsonSerializer.SerializeToElement(payload, CleanupJsonContext.Default.CleanPathsPayload);
                    var reply = await HelperRunner.RunAsync(Services, HelperCommands.CleanPaths, element, helperProgress, token);
                    if (reply?.Deserialize(CleanupJsonContext.Default.CleanupRunResult) is { } adminRun)
                    {
                        results.AddRange(adminRun.Categories);
                        cancelled |= adminRun.Cancelled;
                    }
                }
                catch (Exception ex) when (ex is HelperLaunchException or HelperOperationException or HelperProtocolException
                    or OperationCanceledException or IOException or JsonException)
                {
                    _lastAdminError = HelperRunner.Describe(ex);
                    AddLog(_lastAdminError);
                    cancelled |= ex is OperationCanceledException;
                }
            }

            cancelled |= token.IsCancellationRequested;
            _lastResult = new CleanupRunResult(results, dryRun, cancelled);
            ShowResult();
            ClearPlan();
            Progress = 100;
            StatusText = cancelled ? L["Clean_Cancelled"] : L["Clean_Done"];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Error = L.Format("Clean_CleanFailed", ex.Message);
        }
        finally
        {
            EndRun(cts);
        }
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Cancel() => _cts?.Cancel();

    private async Task<bool> DriveStillRemovableAsync(CancellationToken token)
    {
        if (SelectedVolume is not { } v || _plan?.DriveRoot is not { } root || !string.Equals(root, v.Root, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var result = await Services.Backend.Disks.GetAsync(token);
        return result.Data is { } report && RemovableVolumes(report.Disks).Any(x => x.Root == v.Root);
    }

    private void AuditCategory(CleanupCategoryResult r, bool dryRun, bool cancelled)
    {
        var target = IsDrives && _plan?.DriveRoot is { } d ? $"{r.Id} on {d}" : r.Id.ToString();
        var detail = string.Create(CultureInfo.InvariantCulture,
            $"deleted {r.Deleted}, freed {r.FreedBytes} bytes, in use {r.InUse}, denied {r.Denied}, changed {r.Changed}, rejected {r.Rejected}, failed {r.Failed}{(r.Problem is { } p ? ", problem " + p : "")}");
        var outcome = r.Problem is not null || r.Rejected > 0 ? "failed" : cancelled ? "cancelled" : "ok";
        Audit.Append(new AuditEntry(DateTimeOffset.Now, "clean", null, target, outcome, dryRun, detail));
    }

    private void ShowResult()
    {
        ResultLines.Clear();
        if (_lastResult is not { } run)
        {
            HasResult = false;
            return;
        }

        ResultSummary = L.Format(run.DryRun ? "Clean_ResultSummaryDry" : "Clean_ResultSummary", Fmt.Bytes(run.FreedBytes), run.Deleted, Fmt.Number(run.Deleted));
        foreach (var r in run.Categories)
        {
            var name = L["Clean_Cat" + r.Id];
            if (r.Problem is { } p)
            {
                ResultLines.Add(L.Format("Clean_ResultProblem", name, L["Clean_Problem" + p]));
                continue;
            }

            var line = L.Format("Clean_ResultLine", name, Fmt.Number(r.Deleted), Fmt.Bytes(r.FreedBytes));
            if (r.InUse + r.Denied + r.Changed > 0)
            {
                line += " · " + L.Format("Clean_ResultSkipped", Fmt.Number(r.InUse), Fmt.Number(r.Denied), Fmt.Number(r.Changed));
            }

            if (r.Rejected + r.Failed > 0)
            {
                line += " · " + L.Format("Clean_ResultRejected", Fmt.Number(r.Rejected), Fmt.Number(r.Failed));
            }

            ResultLines.Add(line);
        }

        if (_lastAdminError is { } err)
        {
            ResultLines.Add(L.Format("Clean_AdminFailed", err));
        }

        if (run.Cancelled)
        {
            ResultLines.Add(L["Clean_Cancelled"]);
        }

        HasResult = true;
    }

    private void AddLog(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (Log.Count >= 200)
        {
            Log.RemoveAt(0);
        }

        Log.Add(text);
        OnPropertyChanged(nameof(HasLog));
    }

    private CancellationTokenSource StartRun()
    {
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        Error = null;
        Progress = 0;
        IsRunning = true;
        return _cts;
    }

    private void EndRun(CancellationTokenSource cts)
    {
        if (ReferenceEquals(_cts, cts))
        {
            _cts = null;
        }

        cts.Dispose();
        IsRunning = false;
        OnPropertyChanged(nameof(CanScan));
    }

    private void ClearPlan()
    {
        foreach (var r in Rows)
        {
            r.PropertyChanged -= OnRowChanged;
        }

        Rows.Clear();
        _plan = null;
        HasPlan = false;
        NotifySelection();
    }

    partial void OnSelectedVolumeChanged(CleanupVolumeChoice? value)
    {
        OnPropertyChanged(nameof(CanScan));
        if (_plan is not null && !IsRunning)
        {
            ClearPlan(); // a plan belongs to the drive it was made for
            StatusText = L["Clean_Ready"];
        }
    }

    partial void OnIsRunningChanged(bool value) => OnPropertyChanged(nameof(CanScan));

    protected override void Relocalize()
    {
        foreach (var r in Rows)
        {
            r.Relocalize();
        }

        OnPropertyChanged(nameof(PermanentNote));
        OnPropertyChanged(nameof(SelectedText));
        StatusText = HasPlan ? L["Clean_ScanDone"] : L["Clean_Ready"];
        ShowResult();
    }

    protected override void DisposeCore()
    {
        _cts?.Cancel();
        ClearPlan();
    }
}
