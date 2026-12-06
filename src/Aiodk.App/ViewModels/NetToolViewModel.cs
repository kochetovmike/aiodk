using System.Collections.ObjectModel;
using System.Net.Sockets;
using Aiodk.App.Localization;
using Aiodk.App.Services;
using Aiodk.Core.Network;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aiodk.App.ViewModels;

/// <summary>One result row; up to four columns, matching the page's column headers (H1–H4).</summary>
public sealed record NetRow(string C1, string C2, string C3, string C4, Tone Tone = Tone.Normal)
{
    public bool IsSuccess => Tone == Tone.Success;
    public bool IsWarning => Tone == Tone.Warning;
    public bool IsDanger => Tone == Tone.Danger;
    public bool IsMuted => Tone == Tone.Muted;
}

/// <summary>
/// Ping, Traceroute, DNS lookup and Port check share one page layout: a host field (plus a port for Port check),
/// Start/Stop, a result table and a summary line. No admin rights needed; traffic goes only to the host entered,
/// and only after Start.
/// </summary>
public sealed partial class NetToolViewModel : PageViewModel
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);
    private CancellationTokenSource? _runCts;
    private Func<string>? _summary;

    public NetToolViewModel(AppServices services, PageKind kind) : base(services, kind)
    {
        Host = kind is PageKind.DnsLookup or PageKind.PortCheck ? "github.com" : "1.1.1.1";
    }

    protected override string TitleKey => Kind switch
    {
        PageKind.Ping => "Net_PingTitle",
        PageKind.Traceroute => "Net_TraceTitle",
        PageKind.DnsLookup => "Net_DnsTitle",
        _ => "Net_PortTitle",
    };

    public override string? Subtitle => L[TitleKey.Replace("Title", "Text", StringComparison.Ordinal)];

    public override bool CanRefresh => false;

    public bool HasPort => Kind == PageKind.PortCheck;

    [ObservableProperty]
    public partial string Host { get; set; }

    [ObservableProperty]
    public partial decimal? Port { get; set; } = 443;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand), nameof(StopCommand))]
    public partial bool IsRunning { get; set; }

    public bool IsIdle => !IsRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; set; }

    public bool HasError => !string.IsNullOrEmpty(Error);

    public ObservableCollection<NetRow> Rows { get; } = [];

    public bool HasRows => Rows.Count > 0;

    public string Summary => _summary?.Invoke() ?? string.Empty;

    public bool HasSummary => _summary is not null;

    public string H1 => Headers[0];
    public string H2 => Headers[1];
    public string H3 => Headers[2];
    public string H4 => Headers[3];

    private IReadOnlyList<string> Headers => Kind switch
    {
        PageKind.Ping => [L["Net_ColSeq"], L["Net_ColReplyFrom"], L["Net_ColTime"], L["Net_ColTtl"]],
        PageKind.Traceroute => [L["Net_ColHop"], L["Net_ColAddress"], L["Net_ColTime"], string.Empty],
        PageKind.DnsLookup => [L["Net_ColType"], L["Net_ColValue"], string.Empty, string.Empty],
        _ => [L["Net_ColAddress"], L["Net_ColPort"], L["Net_ColState"], L["Net_ColTime"]],
    };

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task StartAsync()
    {
        Error = null;
        Rows.Clear();
        SetSummary(null);
        if (!NetDiagnostics.TryNormalizeHost(Host, out var host))
        {
            Error = L["Net_BadHost"];
            return;
        }

        Host = host;
        _runCts = new CancellationTokenSource();
        var ct = _runCts.Token;
        IsRunning = true;
        try
        {
            switch (Kind)
            {
                case PageKind.Ping:
                    await RunPingAsync(host, ct);
                    break;
                case PageKind.Traceroute:
                    await RunTraceAsync(host, ct);
                    break;
                case PageKind.DnsLookup:
                    await RunDnsAsync(host, ct);
                    break;
                default:
                    await RunPortAsync(host, ct);
                    break;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            SetSummary(() => L["Net_Stopped"]);
        }
        catch (SocketException ex)
        {
            Error = ex.SocketErrorCode is SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain
                ? L.Format("Net_NotFound", host)
                : L.Format("Net_Failed", ex.Message);
        }
        catch (Exception ex) when (ex is System.Net.NetworkInformation.PingException or InvalidOperationException or IOException)
        {
            Error = L.Format("Net_Failed", (ex.InnerException ?? ex).Message);
        }
        finally
        {
            IsRunning = false;
            _runCts?.Dispose();
            _runCts = null;
            OnPropertyChanged(nameof(HasRows));
        }
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Stop() => _runCts?.Cancel();

    private async Task RunPingAsync(string host, CancellationToken ct)
    {
        var target = await NetDiagnostics.ResolveAsync(host, ct);
        var replies = new List<PingReply>();
        await foreach (var r in NetDiagnostics.PingAsync(target, 4, Timeout, TimeSpan.FromSeconds(1), ct))
        {
            replies.Add(r);
            AddRow(new NetRow(
                r.Sequence.ToString(L.Culture),
                r.Outcome switch
                {
                    PingOutcome.Reply => r.Address ?? Fmt.Missing,
                    PingOutcome.TimedOut => L["Net_TimedOut"],
                    PingOutcome.Unreachable => r.Address is { } a ? L.Format("Net_UnreachableFrom", a) : L["Net_Unreachable"],
                    _ => r.Detail ?? L["Net_Unreachable"],
                },
                r.RoundTripMs is { } ms ? Fmt.Ms(ms) : Fmt.Missing,
                r.Ttl is { } ttl ? ttl.ToString(L.Culture) : Fmt.Missing,
                r.Outcome == PingOutcome.Reply ? Tone.Normal : Tone.Warning));
        }

        var s = NetDiagnostics.Summarize(replies);
        SetSummary(() => s.Received == 0
            ? L.Format("Net_PingSummaryNone", s.Sent, target)
            : L.Format("Net_PingSummary", s.Sent, s.Received, s.LossPercent, Fmt.Ms(s.MinMs), Fmt.Ms(s.AvgMs), Fmt.Ms(s.MaxMs), target));
    }

    private async Task RunTraceAsync(string host, CancellationToken ct)
    {
        var target = await NetDiagnostics.ResolveAsync(host, ct);
        var reached = false;
        var hops = 0;
        await foreach (var hop in NetDiagnostics.TraceRouteAsync(target, 30, Timeout, ct))
        {
            hops = hop.Hop;
            reached = hop.ReachedTarget;
            AddRow(new NetRow(
                hop.Hop.ToString(L.Culture),
                hop.Address ?? L["Net_NoAnswer"],
                hop.RoundTripMs is { } ms ? Fmt.Ms(ms) : Fmt.Missing,
                string.Empty,
                hop.Address is null ? Tone.Muted : Tone.Normal));
        }

        SetSummary(() => reached ? L.Format("Net_TraceReached", target, hops) : L.Format("Net_TraceNotReached", target, hops));
    }

    private async Task RunDnsAsync(string host, CancellationToken ct)
    {
        var answers = await NetDiagnostics.LookupAsync(host, ct);
        foreach (var a in answers)
        {
            AddRow(new NetRow(a.Type, a.Value, string.Empty, string.Empty));
        }

        var servers = NetworkAdapterReader.Read().Where(n => n.IsUp).SelectMany(n => n.DnsServers).Distinct().ToList();
        SetSummary(() => L.Format("Net_DnsSummary", answers.Count, servers.Count == 0 ? Fmt.Missing : string.Join(", ", servers)));
    }

    private async Task RunPortAsync(string host, CancellationToken ct)
    {
        if (Port is not { } p || p < 1 || p > 65535 || p != decimal.Truncate(p))
        {
            Error = L["Net_BadPort"];
            return;
        }

        var port = (int)p;
        var target = await NetDiagnostics.ResolveAsync(host, ct);
        var r = await NetDiagnostics.CheckPortAsync(target, port, TimeSpan.FromSeconds(4), ct);
        var (stateKey, tone) = r.State switch
        {
            PortState.Open => ("Net_PortOpen", Tone.Success),
            PortState.Closed => ("Net_PortClosed", Tone.Warning),
            PortState.TimedOut => ("Net_PortTimedOut", Tone.Warning),
            _ => ("Net_PortUnreachable", Tone.Danger),
        };
        AddRow(new NetRow(r.Address, port.ToString(L.Culture), L[stateKey], Fmt.Ms(r.ElapsedMs), tone));
        SetSummary(() => L.Format(stateKey + "Summary", host, port));
    }

    private void AddRow(NetRow row)
    {
        Rows.Add(row);
        OnPropertyChanged(nameof(HasRows));
    }

    private void SetSummary(Func<string>? summary)
    {
        _summary = summary;
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HasSummary));
    }

    protected override void Relocalize()
    {
        OnPropertyChanged(nameof(H1));
        OnPropertyChanged(nameof(H2));
        OnPropertyChanged(nameof(H3));
        OnPropertyChanged(nameof(H4));
        OnPropertyChanged(nameof(Summary));
    }

    protected override void DisposeCore() => _runCts?.Cancel();
}
