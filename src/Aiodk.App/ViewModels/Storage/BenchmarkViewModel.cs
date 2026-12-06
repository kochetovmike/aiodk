using System.Collections.ObjectModel;
using Aiodk.App.Localization;
using Aiodk.App.Services;
using Aiodk.Core.Benchmark;
using Aiodk.Core.Models;
using Aiodk.Core.Reports;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aiodk.App.ViewModels.Storage;

/// <summary>A volume with a drive letter the benchmark can put its test file on.</summary>
public sealed class BenchVolumeChoice
{
    public BenchVolumeChoice(VolumeInfo volume, DiskInfo disk)
    {
        Volume = volume;
        Disk = disk;
        Letter = volume.DriveLetter!.Trim().TrimEnd(':').TrimEnd('\\').ToUpperInvariant();
    }

    public VolumeInfo Volume { get; }
    public DiskInfo Disk { get; }
    public string Letter { get; }

    /// <summary>"C:\" — where the hidden aiodk-bench folder is created.</summary>
    public string Root => Letter + @":\";

    private static Localizer L => Localizer.Instance;

    /// <summary>"C: Windows (NTFS, 312 GB free) · Samsung SSD 990 PRO 1TB"</summary>
    public string Display
    {
        get
        {
            var label = string.IsNullOrWhiteSpace(Volume.Label) ? L["Bench_NoLabel"] : Volume.Label.Trim();
            var free = Volume.FreeBytes is { } f ? ", " + L.Format("Bench_Free", Fmt.Bytes(f)) : "";
            var model = string.IsNullOrWhiteSpace(Disk.Model) ? "" : " · " + Disk.Model.Trim();
            return $"{Letter}: {label} ({Fmt.Text(Volume.FileSystem)}{free}){model}";
        }
    }

    public override string ToString() => Display;
}

public sealed class BenchSizeChoice
{
    public BenchSizeChoice(long bytes) => Bytes = bytes;

    public long Bytes { get; }
    public string Display => Fmt.Bytes(Bytes);

    public override string ToString() => Display;
}

/// <summary>One result row (a test) with its read and write cells.</summary>
public sealed partial class BenchRow : ObservableObject
{
    public BenchRow(BenchmarkTest test) => Test = test;

    public BenchmarkTest Test { get; }

    /// <summary>"SEQ1M Q8T1" (technical label, not translated).</summary>
    public string Name => Test.Name;

    public string Description => L.Format(Test.Pattern == BenchmarkPattern.Sequential ? "Bench_DescSeq" : "Bench_DescRnd", Test.QueueDepth);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReadText), nameof(ReadIops), nameof(HasReadIops))]
    public partial BenchmarkMeasurement? Read { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WriteText), nameof(WriteIops), nameof(HasWriteIops))]
    public partial BenchmarkMeasurement? Write { get; set; }

    public string ReadText => MBps(Read);
    public string WriteText => MBps(Write);
    public string ReadIops => Iops(Read);
    public string WriteIops => Iops(Write);
    public bool HasReadIops => Read is not null && Test.Pattern == BenchmarkPattern.Random;
    public bool HasWriteIops => Write is not null && Test.Pattern == BenchmarkPattern.Random;

    private static Localizer L => Localizer.Instance;

    public static string MBps(BenchmarkMeasurement? m) =>
        m is null ? Fmt.Missing : L.Format("Bench_MBps", m.MegabytesPerSecond.ToString("0.00", L.Culture));

    public static string Iops(BenchmarkMeasurement? m) =>
        m is null ? Fmt.Missing : L.Format("Bench_Iops", m.Iops.ToString("N0", L.Culture));

    public void Set(BenchmarkMeasurement m)
    {
        if (m.Direction == BenchmarkDirection.Read)
        {
            Read = m;
        }
        else
        {
            Write = m;
        }
    }

    public void Clear()
    {
        Read = null;
        Write = null;
    }

    internal void Relocalize()
    {
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ReadText));
        OnPropertyChanged(nameof(WriteText));
        OnPropertyChanged(nameof(ReadIops));
        OnPropertyChanged(nameof(WriteIops));
    }
}

/// <summary>
/// Non-destructive, CrystalDiskMark-style disk benchmark on a temporary file (no administrator rights). Leaving the page
/// cancels a running benchmark; the test file is deleted when the run ends, fails or is cancelled.
/// </summary>
public sealed partial class BenchmarkViewModel : PageViewModel
{
    private CancellationTokenSource? _runCts;
    private BenchmarkProgress? _live;
    private string? _stepKey = "Bench_StepReady";
    private bool _volumesLoaded;
    private BenchmarkReport? _report;

    public BenchmarkViewModel(AppServices services) : base(services, PageKind.Benchmark)
    {
        Sizes = [.. BenchmarkOptions.SizeChoices.Select(b => new BenchSizeChoice(b))];
        SelectedSize = Sizes.First(s => s.Bytes == BenchmarkOptions.DefaultSize);
        PassChoices = [.. Enumerable.Range(BenchmarkOptions.MinPasses, BenchmarkOptions.MaxPasses - BenchmarkOptions.MinPasses + 1)];
        SelectedPasses = BenchmarkOptions.DefaultPasses;
        Rows = [.. BenchmarkTest.Standard.Select(t => new BenchRow(t))];
    }

    protected override string TitleKey => "Tools_BenchmarkTitle";

    public override string? Subtitle => L["Bench_Subtitle"];

    public override bool CanRefresh => IsSupported;

    /// <summary>JSON/HTML export of the last finished run; empty (button hidden) before a run finishes and while one runs.</summary>
    public override IReadOnlyList<ExportOption> ExportOptions => _report is null || IsRunning
        ? []
        :
        [
            JsonOption("Export_AsFormat", () => ExportReportAsync(ReportSchemas.Benchmark, _report, ExportFormat.Json)),
            HtmlOption("Export_AsFormat", () => ExportReportAsync(ReportSchemas.Benchmark, _report, ExportFormat.Html)),
        ];

    /// <summary>The report of the last finished run, if any.</summary>
    internal BenchmarkReport? LastReport => _report;

    public bool IsSupported => Services.Backend.BenchmarkIo.IsSupported;
    public bool IsNotSupported => !IsSupported;

    public ObservableCollection<BenchVolumeChoice> Volumes { get; } = [];
    public ObservableCollection<BenchSizeChoice> Sizes { get; }
    public IReadOnlyList<int> PassChoices { get; }
    public IReadOnlyList<BenchRow> Rows { get; }

    /// <summary>How long each pass runs. Tests shorten it.</summary>
    internal TimeSpan PassDuration { get; set; } = BenchmarkOptions.DefaultPassDuration;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpaceWarning), nameof(HasSpaceWarning))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    public partial BenchVolumeChoice? SelectedVolume { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpaceWarning), nameof(HasSpaceWarning))]
    public partial BenchSizeChoice? SelectedSize { get; set; }

    private long SizeBytes => SelectedSize?.Bytes ?? BenchmarkOptions.DefaultSize;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoreText))]
    public partial int SelectedPasses { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand), nameof(StopCommand))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    /// <summary>0–100 across the whole run.</summary>
    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; set; }

    public bool HasError => !string.IsNullOrEmpty(Error);

    public bool HasNoVolumes => IsSupported && _volumesLoaded && Volumes.Count == 0;

    /// <summary>What the benchmark is doing now, or the state when idle.</summary>
    public string Step => _live is { Stage: BenchmarkStage.Measuring, Test: { } t, Direction: { } d } p && IsRunning
        ? L.Format(d == BenchmarkDirection.Read ? "Bench_StepRead" : "Bench_StepWrite", t.Name, p.Pass, p.Passes)
        : _live is { Stage: BenchmarkStage.Filling } && IsRunning
            ? L.Format("Bench_StepFilling", Fmt.Bytes(SizeBytes))
            : _stepKey is { } key ? L[key] : string.Empty;

    public string ScoreText => L.Format("Bench_ScoreBest", SelectedPasses);

    public string? SpaceWarning => SelectedVolume?.Volume.FreeBytes is { } free && !BenchmarkStatistics.HasRoom(free, SizeBytes)
        ? L.Format("Bench_NoSpace", Fmt.Bytes(BenchmarkStatistics.RequiredFreeBytes(SizeBytes)), Fmt.Bytes(free))
        : null;

    public bool HasSpaceWarning => SpaceWarning is not null;

    /// <summary>Path of the last test file (already deleted), for the "where" caption.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTestFile), nameof(TestFileText))]
    public partial string? TestFile { get; set; }

    public string? TestFileText => TestFile is { } f ? L.Format("Bench_TestFileDeleted", f) : null;

    public bool HasTestFile => !string.IsNullOrEmpty(TestFile);

    private bool CanStart => IsIdle && IsSupported && SelectedVolume is not null;

    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (!IsSupported)
        {
            return;
        }

        var keep = SelectedVolume?.Letter;
        var result = await Services.Backend.Disks.GetAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        Volumes.Clear();
        if (result.Data is { } report)
        {
            foreach (var choice in report.Disks
                .Where(d => !d.IsOffline)
                .SelectMany(d => d.Volumes
                    .Where(v => !string.IsNullOrWhiteSpace(v.DriveLetter) && !string.IsNullOrWhiteSpace(v.FileSystem))
                    .Select(v => new BenchVolumeChoice(v, d)))
                .Where(c => c.Letter.Length == 1 && char.IsAsciiLetter(c.Letter[0]))
                .OrderBy(c => c.Letter, StringComparer.Ordinal))
            {
                Volumes.Add(choice);
            }
        }
        else if (!IsRunning)
        {
            Error = L.Format("Bench_VolumesFailed", result.Message ?? string.Empty);
        }

        SelectedVolume = Volumes.FirstOrDefault(v => v.Letter == keep) ?? Volumes.FirstOrDefault();
        _volumesLoaded = true;
        OnPropertyChanged(nameof(HasNoVolumes));
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync()
    {
        if (SelectedVolume is not { } volume)
        {
            return;
        }

        var cts = _runCts = new CancellationTokenSource();
        var token = cts.Token;
        foreach (var row in Rows)
        {
            row.Clear();
        }

        Error = null;
        TestFile = null;
        SetReport(null);
        Progress = 0;
        _live = null;
        _stepKey = null;
        IsRunning = true;
        OnPropertyChanged(nameof(Step));

        var options = new BenchmarkOptions(SizeBytes, Math.Clamp(SelectedPasses, BenchmarkOptions.MinPasses, BenchmarkOptions.MaxPasses), PassDuration);
        var runner = new BenchmarkRunner(Services.Backend.BenchmarkIo);
        var progress = new Progress<BenchmarkProgress>(p =>
        {
            if (token.IsCancellationRequested || !ReferenceEquals(_runCts, cts))
            {
                return;
            }

            _live = p;
            Progress = 100 * p.Fraction;
            if (p.Completed is { } m)
            {
                Rows.FirstOrDefault(r => r.Test == m.Test)?.Set(m);
            }

            OnPropertyChanged(nameof(Step));
        });

        try
        {
            var result = await Task.Run(() => runner.RunAsync(volume.Root, options, progress, token), token);
            foreach (var m in result.Measurements)
            {
                Rows.FirstOrDefault(r => r.Test == m.Test)?.Set(m);
            }

            TestFile = result.TestFilePath;
            SetReport(BenchmarkReport.Create(BenchmarkVolumeInfo.From(volume.Volume, volume.Disk, volume.Letter), result, options.PassDuration));
            Progress = 100;
            _stepKey = "Bench_StepDone";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            Progress = 0;
            _stepKey = "Bench_StepCancelled";
        }
        catch (BenchmarkException ex)
        {
            Progress = 0;
            _stepKey = "Bench_StepFailed";
            Error = Describe(ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Progress = 0;
            _stepKey = "Bench_StepFailed";
            Error = L.Format("Bench_Failed", ex.Message);
        }
        finally
        {
            _live = null;
            if (ReferenceEquals(_runCts, cts))
            {
                _runCts = null;
            }

            cts.Dispose();
            IsRunning = false;
            OnPropertyChanged(nameof(Step));
            NotifyExport();
        }
    }

    private void SetReport(BenchmarkReport? report)
    {
        _report = report;
        NotifyExport();
    }

    private void NotifyExport()
    {
        OnPropertyChanged(nameof(ExportOptions));
        OnPropertyChanged(nameof(HasExport));
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Stop() => _runCts?.Cancel();

    internal static string Describe(BenchmarkException ex) => ex.Error switch
    {
        BenchmarkError.NotSupported => L["Bench_NotSupported"],
        BenchmarkError.InsufficientSpace => L.Format("Bench_NoSpace", Fmt.Bytes(ex.RequiredBytes), Fmt.Bytes(ex.FreeBytes)),
        BenchmarkError.VolumeUnavailable => L.Format("Bench_VolumeUnavailable", ex.Message),
        BenchmarkError.CannotCreateFile => L.Format("Bench_CannotCreate", ex.Message),
        BenchmarkError.UnsupportedSectorSize => L["Bench_SectorSize"],
        _ => L.Format("Bench_Failed", ex.Message),
    };

    protected override void Relocalize()
    {
        foreach (var row in Rows)
        {
            row.Relocalize();
        }

        // ComboBox items show Display; re-create them so the new language appears.
        var volume = SelectedVolume?.Letter;
        var items = Volumes.Select(v => new BenchVolumeChoice(v.Volume, v.Disk)).ToList();
        Volumes.Clear();
        foreach (var item in items)
        {
            Volumes.Add(item);
        }

        SelectedVolume = Volumes.FirstOrDefault(v => v.Letter == volume);

        var size = SizeBytes;
        Sizes.Clear();
        foreach (var bytes in BenchmarkOptions.SizeChoices)
        {
            Sizes.Add(new BenchSizeChoice(bytes));
        }

        SelectedSize = Sizes.First(s => s.Bytes == size);
        OnPropertyChanged(nameof(Step));
        OnPropertyChanged(nameof(ScoreText));
        OnPropertyChanged(nameof(TestFileText));
        OnPropertyChanged(nameof(SpaceWarning));
        OnPropertyChanged(nameof(HasSpaceWarning));
    }

    protected override void DisposeCore() => _runCts?.Cancel();
}
