using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using Aiodk.App.Localization;
using Aiodk.App.Services;
using Aiodk.Core.Format;
using Aiodk.Core.Helper;
using Aiodk.Core.Models;
using Aiodk.Core.Safety;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aiodk.App.ViewModels.Storage;

/// <summary>A file system in the Format options; the name is a technical term and is never translated.</summary>
public sealed record FileSystemChoice(FormatFileSystem Value)
{
    public string Name => FormatRules.Name(Value);

    public override string ToString() => Name;
}

public sealed record SchemeChoice(PartitionScheme Value)
{
    public string Name => FormatRules.Name(Value);

    public override string ToString() => Name;
}

/// <summary>
/// Format: erase a whole drive and create one partition (FAT32 / exFAT / NTFS, MBR or GPT), as a quick format or a full
/// format that first overwrites the whole drive with zeros.
/// The page picks the target, checks the options, asks for a typed confirmation plus countdown, re-checks the disk
/// identity, and hands the job to the elevated helper, which repeats every check itself.
/// </summary>
public sealed partial class FormatViewModel : PageViewModel
{
    private const int MaxLogLines = 500;

    private CancellationTokenSource? _runCts;
    private DiskIdentity? _optionsFor;

    public FormatViewModel(AppServices services) : this(services, new DestructiveConfirmViewModel())
    {
    }

    /// <param name="confirm">Injectable for tests (e.g. with an instant countdown).</param>
    internal FormatViewModel(AppServices services, DestructiveConfirmViewModel confirm) : base(services, PageKind.Format)
    {
        Picker = new DiskTargetPickerViewModel(services);
        Picker.SelectionChanged += OnSelectionChanged;
        Confirm = confirm;
        Confirm.PropertyChanged += OnConfirmChanged;
        SelectedFileSystem = FileSystems[0];
        SelectedScheme = Schemes[0];
    }

    protected override string TitleKey => "Tools_FormatTitle";

    public override string? Subtitle => L["Format_Subtitle"];

    public override bool CanRefresh => false;

    public DiskTargetPickerViewModel Picker { get; }

    public DestructiveConfirmViewModel Confirm { get; }

    public IReadOnlyList<FileSystemChoice> FileSystems { get; } =
        [new(FormatFileSystem.Fat32), new(FormatFileSystem.ExFat), new(FormatFileSystem.Ntfs)];

    public IReadOnlyList<SchemeChoice> Schemes { get; } = [new(PartitionScheme.Mbr), new(PartitionScheme.Gpt)];

    [ObservableProperty]
    public partial FileSystemChoice SelectedFileSystem { get; set; }

    [ObservableProperty]
    public partial SchemeChoice SelectedScheme { get; set; }

    [ObservableProperty]
    public partial string? Label { get; set; } = "";

    /// <summary>Full format (zero-fill the whole drive first). Quick is the default.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsQuick))]
    public partial bool IsFull { get; set; }

    /// <summary>The other radio button of <see cref="IsFull"/>.</summary>
    public bool IsQuick
    {
        get => !IsFull;
        set => IsFull = !value;
    }

    /// <summary>"Estimate: about 35 min at 30 MB/s." for the selected drive.</summary>
    public string? FullEstimate => Disk is { } d ? L.Format("Format_FullEstimate", Fmt.Duration(FullFormat.Estimate(d.SizeBytes))) : null;

    public bool ShowFullEstimate => IsFull && FullEstimate is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    /// <summary>0–100.</summary>
    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    public partial string? Status { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; set; }

    public bool HasError => !string.IsNullOrEmpty(Error);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResult))]
    public partial string? ResultText { get; set; }

    public bool HasResult => !string.IsNullOrEmpty(ResultText);

    /// <summary>Steps reported by the helper (English, technical), newest last.</summary>
    public ObservableCollection<string> Log { get; } = [];

    public bool HasLog => Log.Count > 0;

    public bool ShowProgress => IsRunning || HasLog;

    private DiskInfo? Disk => Picker.SelectedAllowed?.Disk;

    /// <summary>The label as it will be written (trimmed; upper case for FAT32).</summary>
    public string NormalizedLabel => FormatRules.NormalizeLabel(SelectedFileSystem.Value, Label);

    public string LabelHint => L.Format("Format_LabelHint", FormatRules.MaxLabelLength(SelectedFileSystem.Value));

    public string? LabelError => FormatRules.CheckLabel(SelectedFileSystem.Value, NormalizedLabel) switch
    {
        null => null,
        LabelProblem.TooLong => L.Format("Format_LabelTooLong", SelectedFileSystem.Name, FormatRules.MaxLabelLength(SelectedFileSystem.Value)),
        _ => L.Format("Format_LabelInvalid", SelectedFileSystem.Name),
    };

    public bool HasLabelError => LabelError is not null;

    /// <summary>Why the options don't fit the selected disk (checked with 512-byte sectors; the helper checks the real ones).</summary>
    public string? PlanError => Disk is { } d && FormatPlanner.Check(SelectedFileSystem.Value, SelectedScheme.Value, d.SizeBytes) is { } p
        ? L["Format_Problem" + p]
        : null;

    public bool HasPlanError => PlanError is not null;

    /// <summary>Shown when aiodk writes FAT32 itself (above 32 GiB).</summary>
    public bool ShowCustomFat32Note => Disk is { } d && SelectedFileSystem.Value == FormatFileSystem.Fat32
        && FormatRules.UsesCustomFat32(FormatFileSystem.Fat32, d.SizeBytes - (1024 * 1024)) && !HasPlanError;

    /// <summary>"This erases everything on SanDisk Ultra (57.3 GB): E: STICK."</summary>
    public string? Summary => Disk is { } d ? BuildSummary(d) : null;

    public bool HasSummary => Summary is not null;

    public bool CanFormat => Disk is not null && !HasLabelError && !HasPlanError && !IsRunning && !Confirm.IsOpen;

    protected override Task LoadAsync(CancellationToken cancellationToken) => Picker.RefreshAsync(cancellationToken);

    [RelayCommand(CanExecute = nameof(CanFormat))]
    private async Task FormatAsync()
    {
        if (Picker.SelectedAllowed is not { } choice)
        {
            return;
        }

        Error = null;
        ResultText = null;
        var fs = SelectedFileSystem.Value;
        var scheme = SelectedScheme.Value;
        var label = NormalizedLabel;
        var expected = choice.Identity;
        var advanced = Picker.Advanced;
        var full = IsFull;

        _runCts = new CancellationTokenSource();
        var token = _runCts.Token;
        var started = false;
        try
        {
            // The disk list may be minutes old: re-read it before asking, and again right before starting.
            var disk = await RecheckAsync(expected, token);
            if (disk is null)
            {
                return;
            }

            var confirmed = await Confirm.AskAsync(full ? BuildFullSummary(disk) : BuildSummary(disk), Confirmation.SizeText(disk.SizeBytes),
                full ? L["Format_ConfirmActionFull"] : L["Format_ConfirmAction"],
                t => Confirmation.Matches(t, disk));
            if (!confirmed || token.IsCancellationRequested || await RecheckAsync(expected, token) is null)
            {
                return;
            }

            started = true;
            IsRunning = true;
            Progress = 0;
            Status = L["Format_Starting"];
            Log.Clear();
            RefreshLog();
            var progress = new Progress<HelperProgress>(p =>
            {
                if (p.IsLog)
                {
                    if (p.Text is { } t)
                    {
                        if (Log.Count >= MaxLogLines)
                        {
                            Log.RemoveAt(0);
                        }

                        Log.Add(t);
                        RefreshLog();
                    }
                }
                else if (p.Fraction is { } f)
                {
                    Progress = 100 * f;
                    Status = FullFormatProgress.FromWire(p.Text) is { } fill
                        ? DescribeFill(fill)
                        : L.Format("Format_Running", Fmt.Percent(Progress));
                }
            });

            var request = new FormatRequest(expected, advanced, fs, scheme, label, full);
            var payload = JsonSerializer.SerializeToElement(request, FormatJsonContext.Default.FormatRequest);
            var json = await HelperRunner.RunAsync(Services, HelperCommands.FormatDisk, payload, progress, token);
            var result = json?.Deserialize(FormatJsonContext.Default.FormatResult);
            Progress = 100;
            Status = null;
            ResultText = result switch
            {
                null => L["Format_Done"],
                { DryRun: true } => L["Format_DoneDryRun"],
                { DriveLetter: { Length: > 0 } letter } => L.Format("Format_DoneLetter", FormatRules.Name(result.FileSystem), letter),
                _ => L.Format("Format_DoneNoLetter", FormatRules.Name(result.FileSystem)),
            };
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Status = null;
            Error = HelperRunner.Describe(ex);
        }
        finally
        {
            IsRunning = false;
            _runCts?.Dispose();
            _runCts = null;
        }

        if (started)
        {
            // Show the drive as it is now (new volume, or whatever is left after a failure).
            try
            {
                await Picker.RefreshAsync(CancellationToken.None);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Picker.Error = ex.Message;
            }
        }
    }

    /// <summary>Re-reads the disk list and compares number + serial + size + model with what the user picked.</summary>
    private async Task<DiskInfo?> RecheckAsync(DiskIdentity expected, CancellationToken token)
    {
        var current = await Picker.RereadSelectedAsync(token);
        token.ThrowIfCancellationRequested();
        if (IdentityCheck.Compare(expected, current).Count == 0)
        {
            return current;
        }

        Error = L["Format_DiskChanged"];
        await Picker.RefreshAsync(token);
        return null;
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Cancel() => _runCts?.Cancel();

    private string BuildSummary(DiskInfo d)
    {
        var name = string.IsNullOrWhiteSpace(d.Model) ? L.Format("Picker_DiskNumber", d.Number) : d.Model.Trim();
        var volumes = d.Volumes.Count == 0
            ? L["Format_NoVolumes"]
            : string.Join(", ", d.Volumes.Select(v =>
                $"{(string.IsNullOrEmpty(v.DriveLetter) ? "" : v.DriveLetter.TrimEnd(':') + ": ")}{(string.IsNullOrWhiteSpace(v.Label) ? L["Picker_NoLabel"] : v.Label.Trim())}"));
        return L.Format("Format_Summary", name, Fmt.Bytes(d.SizeBytes), volumes);
    }

    /// <summary>The confirmation text for a full format: stronger, with the estimated time.</summary>
    private string BuildFullSummary(DiskInfo d)
    {
        var name = string.IsNullOrWhiteSpace(d.Model) ? L.Format("Picker_DiskNumber", d.Number) : d.Model.Trim();
        var volumes = d.Volumes.Count == 0
            ? L["Format_NoVolumes"]
            : string.Join(", ", d.Volumes.Select(v =>
                $"{(string.IsNullOrEmpty(v.DriveLetter) ? "" : v.DriveLetter.TrimEnd(':') + ": ")}{(string.IsNullOrWhiteSpace(v.Label) ? L["Picker_NoLabel"] : v.Label.Trim())}"));
        return L.Format("Format_SummaryFull", name, Fmt.Bytes(d.SizeBytes), volumes, Fmt.Duration(FullFormat.Estimate(d.SizeBytes)));
    }

    private string DescribeFill(FullFormatProgress p)
    {
        var speed = L.Format("Flash_Speed", (p.BytesPerSecond / 1e6).ToString("0.0", L.Culture));
        var eta = p.EtaSeconds is { } s ? Fmt.Duration(TimeSpan.FromSeconds(s)) : Fmt.Missing;
        return L.Format("Format_Filling", Fmt.Percent(Progress), Fmt.Bytes(p.Bytes), Fmt.Bytes(p.Total), speed, eta);
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        // New disk: suggest the defaults for its size (FAT32 up to 32 GiB, exFAT above; MBR unless too big).
        if (Picker.SelectedAllowed is { } c && c.Identity != _optionsFor)
        {
            _optionsFor = c.Identity;
            SelectedFileSystem = FileSystems.First(f => f.Value == FormatRules.DefaultFileSystem(c.Disk.SizeBytes));
            SelectedScheme = Schemes.First(s => s.Value == FormatRules.DefaultScheme(c.Disk.SizeBytes));
        }

        RefreshOptions();
    }

    private void OnConfirmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DestructiveConfirmViewModel.IsOpen))
        {
            RefreshOptions();
        }
    }

    partial void OnSelectedFileSystemChanged(FileSystemChoice value) => RefreshOptions();

    partial void OnSelectedSchemeChanged(SchemeChoice value) => RefreshOptions();

    partial void OnLabelChanged(string? value) => RefreshOptions();

    partial void OnIsFullChanged(bool value) => RefreshOptions();

    partial void OnIsRunningChanged(bool value)
    {
        CancelCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(ShowProgress));
        RefreshOptions();
    }

    private void RefreshLog()
    {
        OnPropertyChanged(nameof(HasLog));
        OnPropertyChanged(nameof(ShowProgress));
    }

    private void RefreshOptions()
    {
        OnPropertyChanged(nameof(NormalizedLabel));
        OnPropertyChanged(nameof(LabelHint));
        OnPropertyChanged(nameof(LabelError));
        OnPropertyChanged(nameof(HasLabelError));
        OnPropertyChanged(nameof(PlanError));
        OnPropertyChanged(nameof(HasPlanError));
        OnPropertyChanged(nameof(ShowCustomFat32Note));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HasSummary));
        OnPropertyChanged(nameof(FullEstimate));
        OnPropertyChanged(nameof(ShowFullEstimate));
        OnPropertyChanged(nameof(CanFormat));
        FormatCommand.NotifyCanExecuteChanged();
    }

    protected override void Relocalize() => RefreshOptions();

    protected override void DisposeCore()
    {
        _runCts?.Cancel();
        Confirm.Cancel();
        Picker.SelectionChanged -= OnSelectionChanged;
        Confirm.PropertyChanged -= OnConfirmChanged;
    }
}
