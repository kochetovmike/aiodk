using Aiodk.App.Localization;
using Aiodk.App.Services;
using Aiodk.Core.Network;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aiodk.App.ViewModels;

/// <summary>
/// Internet speed test (ping, jitter, download, upload) against Cloudflare's speed endpoints, the same method as
/// kochetovmike.github.io/netspeedtest. Nothing is sent until the user presses Start; leaving the page stops the test.
/// </summary>
public sealed partial class SpeedTestViewModel : PageViewModel
{
    private CancellationTokenSource? _runCts;
    private SpeedTestResult? _result;
    private SpeedTestProgress? _live;

    public SpeedTestViewModel(AppServices services) : base(services, PageKind.SpeedTest)
    {
    }

    protected override string TitleKey => "Speed_Title";

    public override string? Subtitle => L["Speed_Subtitle"];

    public override bool CanRefresh => false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand), nameof(StopCommand))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    /// <summary>0–100 across the whole test (latency 10 %, download 45 %, upload 45 %).</summary>
    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; set; }

    public bool HasError => !string.IsNullOrEmpty(Error);

    public string Status => IsRunning && _live is { } p
        ? L[p.Phase switch
        {
            SpeedTestPhase.Latency => "Speed_PhaseLatency",
            SpeedTestPhase.Download => "Speed_PhaseDownload",
            _ => "Speed_PhaseUpload",
        }]
        : _result is not null ? L["Speed_Done"] : L["Speed_Ready"];

    public string Ping => Fmt.Ms(_result?.Latency.PingMs ?? _live?.Latency?.PingMs, 1);
    public string Jitter => Fmt.Ms(_result?.Latency.JitterMs ?? _live?.Latency?.JitterMs, 1);

    public string Download => _result is { } r ? Fmt.Throughput(r.DownloadMbps)
        : _live is { Phase: SpeedTestPhase.Download } p ? Fmt.Throughput(p.LiveMbps) : Fmt.Missing;

    public string Upload => _result is { } r ? Fmt.Throughput(r.UploadMbps)
        : _live is { Phase: SpeedTestPhase.Upload } p ? Fmt.Throughput(p.LiveMbps) : Fmt.Missing;

    public string DataUsed => _result is { } r ? Fmt.Bytes(r.DownloadBytes + r.UploadBytes)
        : _live is { Bytes: > 0 } p ? Fmt.Bytes(p.Bytes) : Fmt.Missing;

    public string Server => _result?.Server is { } s
        ? string.Join(" · ", new[] { s.Colo, s.City, s.Country }.Where(x => !string.IsNullOrWhiteSpace(x))) is { Length: > 0 } text
            ? L.Format("Speed_ServerFormat", text) : Fmt.Missing
        : Fmt.Missing;

    public string PublicIp => Fmt.Text(_result?.Server.PublicIp);
    public string Network => _result?.Server.Asn is { Length: > 0 } asn ? "AS" + asn : Fmt.Missing;

    public bool HasResult => _result is not null;

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task StartAsync()
    {
        _runCts = new CancellationTokenSource();
        var token = _runCts.Token;
        _result = null;
        _live = null;
        Error = null;
        Progress = 0;
        IsRunning = true;
        Refresh();
        try
        {
            using var client = SpeedTest.CreateClient($"aiodk/{AppServices.AppVersion}");
            var test = new SpeedTest(client);
            var progress = new Progress<SpeedTestProgress>(p =>
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                _live = p;
                Progress = 100 * p.Phase switch
                {
                    SpeedTestPhase.Latency => 0.1 * p.Fraction,
                    SpeedTestPhase.Download => 0.1 + 0.45 * p.Fraction,
                    _ => 0.55 + 0.45 * p.Fraction,
                };
                Refresh();
            });
            _result = await test.RunAsync(progress, token);
            Progress = 100;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            _live = null;
            Progress = 0;
        }
        catch (Exception ex) when (ex is SpeedTestException or HttpRequestException or IOException)
        {
            _live = null;
            Error = L.Format("Speed_Failed", ex.Message);
        }
        finally
        {
            IsRunning = false;
            _runCts?.Dispose();
            _runCts = null;
            Refresh();
        }
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Stop() => _runCts?.Cancel();

    protected override void Relocalize() => Refresh();

    protected override void DisposeCore() => _runCts?.Cancel();

    private void Refresh()
    {
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(Ping));
        OnPropertyChanged(nameof(Jitter));
        OnPropertyChanged(nameof(Download));
        OnPropertyChanged(nameof(Upload));
        OnPropertyChanged(nameof(DataUsed));
        OnPropertyChanged(nameof(Server));
        OnPropertyChanged(nameof(PublicIp));
        OnPropertyChanged(nameof(Network));
        OnPropertyChanged(nameof(HasResult));
    }
}
