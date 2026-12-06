using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using Aiodk.App.Localization;
using Aiodk.App.Services;
using Aiodk.Core.Flash;
using Aiodk.Core.Helper;
using Aiodk.Core.Models;
using Aiodk.Core.Safety;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aiodk.App.ViewModels.Storage;

/// <summary>State of the optional "compare with the published SHA-256" check.</summary>
public enum HashCheckState { None, Running, Match, Mismatch, Invalid, Failed }

/// <summary>
/// Flash image: writes a disk image byte for byte to a removable drive through the elevated helper, which then reads it
/// back and compares SHA-256. The image is inspected here first (size, hybrid ISO, partition table); the helper repeats
/// every check (target identity, size, image not on the target) itself.
/// </summary>
public sealed partial class FlashViewModel : PageViewModel
{
    private const int MaxLogLines = 300;

    private CancellationTokenSource? _runCts;
    private CancellationTokenSource? _hashCts;
    private FlashProgress? _live;
    private FlashResult? _result;
    private ImageException? _imageException;
    private string? _imageReadError;
    private string? _actualHash;
    private bool _preparing;

    public FlashViewModel(AppServices services) : base(services, PageKind.Flash)
    {
        Picker = new DiskTargetPickerViewModel(services);
        Picker.SelectionChanged += OnPickerChanged;
        Confirm = new DestructiveConfirmViewModel();
        Confirm.PropertyChanged += OnConfirmChanged;
    }

    protected override string TitleKey => "Tools_FlashTitle";

    public override string? Subtitle => L["Flash_Subtitle"];

    public override bool CanRefresh => false;

    public DiskTargetPickerViewModel Picker { get; }

    public DestructiveConfirmViewModel Confirm { get; }

    /// <summary>Lines the helper logged during the current run.</summary>
    public ObservableCollection<string> Log { get; } = [];

    // ---- Image -------------------------------------------------------------------------------------------------------

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FlashCommand), nameof(CheckHashCommand))]
    public partial FlashImageInfo? Image { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FlashCommand))]
    public partial bool IsInspecting { get; private set; }

    public bool HasImage => Image is not null;

    public string? ImageError => _imageException is { } ex
        ? ex.Code == Aiodk.Core.Flash.ImageError.ZipSeveralImages ? L.Format("Flash_ErrZipSeveralImages", ex.Count) : L["Flash_Err" + ex.Code]
        : _imageReadError;

    public bool HasImageError => !string.IsNullOrEmpty(ImageError);

    public bool ShowNoImage => !HasImage && !HasImageError && !IsInspecting;

    public string ImageName => Image is { } i ? i.ZipEntry is { } e ? $"{i.FileName} / {e}" : i.FileName : Fmt.Missing;

    public string ImageSize => Image switch
    {
        null => Fmt.Missing,
        { ImageSize: null } i => L.Format("Flash_SizeUnknown", Fmt.Bytes(i.FileSize)),
        { Format: ImageFormat.Raw } i => Fmt.Bytes(i.ImageSize),
        var i => L.Format("Flash_SizeCompressed", Fmt.Bytes(i.ImageSize), Fmt.Bytes(i.FileSize)),
    };

    public string ImageType
    {
        get
        {
            if (Image is not { } i)
            {
                return Fmt.Missing;
            }

            var c = i.Content;
            var kind = L[c.IsHybridIso ? "Flash_TypeHybridIso"
                : c.IsPlainIso ? "Flash_TypeIso"
                : c.HasGpt ? "Flash_TypeGpt"
                : c.HasMbr ? "Flash_TypeMbr"
                : "Flash_TypeUnknown"];
            return i.Format switch
            {
                ImageFormat.Gzip => L.Format("Flash_InGzip", kind),
                ImageFormat.Zip => L.Format("Flash_InZip", kind),
                _ => kind,
            };
        }
    }

    /// <summary>Warnings about the image (plain ISO, no partition table, unknown size). They don't block writing.</summary>
    public IReadOnlyList<string> ImageWarnings => Image?.Warnings.Select(w => L["Flash_Warn" + w]).ToList() ?? [];

    public bool HasImageWarnings => ImageWarnings.Count > 0;

    /// <summary>Called by the view with the file the user picked.</summary>
    public async Task SetImageAsync(string path)
    {
        if (IsRunning || _preparing)
        {
            return;
        }

        _hashCts?.Cancel();
        Image = null;
        _imageException = null;
        _imageReadError = null;
        _result = null;
        Error = null;
        HashState = HashCheckState.None;
        IsInspecting = true;
        RaiseImage();
        RaiseRun();
        try
        {
            Image = await Task.Run(() => ImageInspector.Inspect(path));
        }
        catch (ImageException ex)
        {
            _imageException = ex;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _imageReadError = L.Format("Flash_ErrRead", ex.Message);
        }
        finally
        {
            IsInspecting = false;
            RaiseImage();
            RaiseState();
        }
    }

    /// <summary>The picker returned something that isn't a local file.</summary>
    public void SetImageNotLocal()
    {
        Image = null;
        _imageException = null;
        _imageReadError = L["Flash_ErrNotLocal"];
        RaiseImage();
        RaiseState();
    }

    // ---- Optional checksum -------------------------------------------------------------------------------------------

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckHashCommand))]
    public partial string? ExpectedHash { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HashStatus), nameof(HasHashStatus), nameof(IsHashing), nameof(HashMatched), nameof(HashFailed))]
    [NotifyCanExecuteChangedFor(nameof(CheckHashCommand), nameof(CancelHashCommand), nameof(FlashCommand))]
    public partial HashCheckState HashState { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HashStatus))]
    public partial double HashProgress { get; private set; }

    public bool IsHashing => HashState == HashCheckState.Running;
    public bool HashMatched => HashState == HashCheckState.Match;
    public bool HashFailed => HashState is HashCheckState.Mismatch or HashCheckState.Invalid or HashCheckState.Failed;

    public string? HashStatus => HashState switch
    {
        HashCheckState.Running => L.Format("Flash_HashRunning", Fmt.Percent(HashProgress * 100)),
        HashCheckState.Match => L["Flash_HashMatch"],
        HashCheckState.Mismatch => L.Format("Flash_HashMismatch", _actualHash),
        HashCheckState.Invalid => L["Flash_HashInvalid"],
        HashCheckState.Failed => L.Format("Flash_ErrRead", _actualHash),
        _ => null,
    };

    public bool HasHashStatus => HashStatus is not null;

    private bool CanCheckHash => Image is not null && !IsHashing && !IsRunning && !string.IsNullOrWhiteSpace(ExpectedHash);

    [RelayCommand(CanExecute = nameof(CanCheckHash))]
    private async Task CheckHashAsync()
    {
        if (Image is not { } image)
        {
            return;
        }

        if (FileHash.NormalizeSha256(ExpectedHash) is not { } expected)
        {
            HashState = HashCheckState.Invalid;
            return;
        }

        _hashCts?.Dispose();
        _hashCts = new CancellationTokenSource();
        var token = _hashCts.Token;
        HashProgress = 0;
        HashState = HashCheckState.Running;
        try
        {
            var progress = new Progress<double>(f => HashProgress = f);
            _actualHash = await FileHash.Sha256Async(image.Path, progress, token);
            HashState = string.Equals(_actualHash, expected, StringComparison.Ordinal) ? HashCheckState.Match : HashCheckState.Mismatch;
        }
        catch (OperationCanceledException)
        {
            HashState = HashCheckState.None;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _actualHash = ex.Message;
            HashState = HashCheckState.Failed;
        }
    }

    [RelayCommand(CanExecute = nameof(IsHashing))]
    private void CancelHash() => _hashCts?.Cancel();

    partial void OnExpectedHashChanged(string? value)
    {
        if (!IsHashing)
        {
            HashState = HashCheckState.None;
        }
    }

    // ---- Target and summary ------------------------------------------------------------------------------------------

    /// <summary>Why the selected image can't go to the selected drive (too large, lives on it); null if it can.</summary>
    public string? Blocker => Image is { } image && Picker.SelectedAllowed is { } choice ? BlockerFor(image, choice.Disk) : null;

    public bool HasBlocker => Blocker is not null;

    public string Summary => Image is { } image && Picker.SelectedAllowed is { } choice
        ? L.Format("Flash_Summary", ImageName, image.ImageSize is { } s ? Fmt.Bytes(s) : L["Flash_SizeUnknownShort"], choice.Title, choice.Size)
        : L["Flash_ChooseBoth"];

    private static string? BlockerFor(FlashImageInfo image, DiskInfo disk)
    {
        if (FlashChecks.IsOnDisk(image.Path, disk))
        {
            return L["Flash_BlockOnTarget"];
        }

        return FlashChecks.Fits(image.ImageSize, disk.SizeBytes)
            ? null
            : L.Format("Flash_BlockTooLarge", Fmt.Bytes(image.ImageSize), Fmt.Bytes(disk.SizeBytes));
    }

    // ---- Run ---------------------------------------------------------------------------------------------------------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle), nameof(ShowProgress))]
    [NotifyCanExecuteChangedFor(nameof(FlashCommand), nameof(CancelCommand), nameof(CheckHashCommand))]
    public partial bool IsRunning { get; private set; }

    public bool IsIdle => !IsRunning;

    /// <summary>0–100: writing is the first half, verifying the second.</summary>
    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; private set; }

    public bool HasError => !string.IsNullOrEmpty(Error);

    public bool ShowProgress => IsRunning || Log.Count > 0;

    public string Status => _live is { } p ? Describe(p) : IsRunning ? L["Flash_Starting"] : _result is not null ? ResultTitle : "";

    public bool HasResult => _result is not null;
    public bool ResultVerified => _result is { Match: true, DryRun: false };
    public bool ResultIsDryRun => _result is { DryRun: true };
    public string ResultTitle => _result is { DryRun: true } ? L["Flash_DryRunDone"] : L["Flash_Verified"];
    public string ResultBytes => _result is { } r ? $"{Fmt.Bytes(r.DryRun ? r.ImageBytes : r.BytesWritten)} ({Fmt.Number(r.DryRun ? r.ImageBytes : r.BytesWritten)} B)" : Fmt.Missing;
    public string ResultDuration => _result is { } r ? TimeSpan.FromSeconds(Math.Round(r.DurationSeconds)).ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture) : Fmt.Missing;
    public string ResultSource => Fmt.Text(_result?.SourceSha256);
    public string ResultReadBack => Fmt.Text(_result?.ReadBackSha256);

    private bool CanFlash => Image is not null && !IsInspecting && !IsRunning && !_preparing && !IsHashing && !Confirm.IsOpen
        && Picker.SelectedAllowed is not null && !HasBlocker;

    [RelayCommand(CanExecute = nameof(CanFlash))]
    private async Task FlashAsync()
    {
        if (Image is not { } image || Picker.SelectedAllowed is not { } choice)
        {
            return;
        }

        _preparing = true;
        FlashCommand.NotifyCanExecuteChanged();
        Error = null;
        _result = null;
        _live = null;
        RaiseRun();
        _runCts?.Dispose();
        _runCts = new CancellationTokenSource();
        var token = _runCts.Token;
        try
        {
            // Re-read the disk before asking, so the confirmation describes the drive as it is now.
            if (await RecheckAsync(choice, image, token) is not { } disk)
            {
                return;
            }

            var ok = await Confirm.AskAsync(
                L.Format("Flash_ConfirmSummary", choice.Title, choice.Size, ImageName),
                Confirmation.SizeText(disk.SizeBytes),
                L["Flash_ConfirmAction"],
                t => Confirmation.Matches(t, disk));
            if (!ok || token.IsCancellationRequested)
            {
                return;
            }

            // And once more right before handing over to the helper (which checks again itself).
            if (await RecheckAsync(choice, image, token) is null)
            {
                return;
            }

            var payload = new FlashPayload(choice.Identity, Picker.Advanced, image.Path, image.Format, image.ZipEntry, image.ImageSize);
            if (FlashChecks.Validate(payload) is { } invalid)
            {
                Error = invalid;
                return;
            }

            Log.Clear();
            Progress = 0;
            IsRunning = true;
            RaiseRun();
            var progress = new Progress<HelperProgress>(OnHelperProgress);
            var json = await HelperRunner.RunAsync(Services, HelperCommands.FlashImage,
                JsonSerializer.SerializeToElement(payload, FlashJsonContext.Default.FlashPayload), progress, token);
            _result = json?.Deserialize(FlashJsonContext.Default.FlashResult);
            if (_result is null)
            {
                Error = L.Format("Helper_Failed", "no result");
            }
            else
            {
                Progress = 100;
            }
        }
        catch (OperationCanceledException)
        {
            Error = IsRunning ? L["Flash_CancelledNote"] : null;
        }
        catch (Exception ex)
        {
            Error = HelperRunner.Describe(ex);
        }
        finally
        {
            _preparing = false;
            _live = null;
            IsRunning = false;
            RaiseRun();
            FlashCommand.NotifyCanExecuteChanged();
        }

        // Volumes changed (or vanished); show the drive as it is now.
        try
        {
            await Picker.RefreshAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // The list shows its own error; the flash result stays.
        }
    }

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Cancel() => _runCts?.Cancel();

    /// <summary>Reads the disk list again; null (with <see cref="Error"/> set) if the drive changed or no longer fits.</summary>
    private async Task<DiskInfo?> RecheckAsync(DiskChoice choice, FlashImageInfo image, CancellationToken token)
    {
        var current = await Picker.RereadSelectedAsync(token);
        if (IdentityCheck.Compare(choice.Identity, current).Count > 0 || current is null)
        {
            Error = L["Flash_DiskChanged"];
            await Picker.RefreshAsync(token);
            return null;
        }

        if (BlockerFor(image, current) is { } blocked)
        {
            Error = blocked;
            return null;
        }

        return current;
    }

    private void OnHelperProgress(HelperProgress p)
    {
        // Log lines may arrive just after the result; keep them. Progress only matters while running.
        if (p.IsLog)
        {
            if (!string.IsNullOrWhiteSpace(p.Text))
            {
                if (Log.Count >= MaxLogLines)
                {
                    Log.RemoveAt(0);
                }

                Log.Add(p.Text);
                OnPropertyChanged(nameof(ShowProgress));
            }

            return;
        }

        if (!IsRunning)
        {
            return;
        }

        if (p.Fraction is { } f)
        {
            Progress = Math.Clamp(f, 0, 1) * 100;
        }

        _live = FlashProgress.FromWire(p.Text) ?? _live;
        OnPropertyChanged(nameof(Status));
    }

    private static string Describe(FlashProgress p)
    {
        var speed = L.Format("Flash_Speed", (p.BytesPerSecond / 1e6).ToString("0.0", L.Culture));
        return p.Phase switch
        {
            FlashPhase.Wipe => L["Flash_PhaseWipe"],
            FlashPhase.Write when p.Total is { } t => L.Format("Flash_PhaseWrite", Fmt.Bytes(p.Bytes), Fmt.Bytes(t), speed),
            FlashPhase.Write => L.Format("Flash_PhaseWriteNoTotal", Fmt.Bytes(p.Bytes), speed),
            FlashPhase.Verify => L.Format("Flash_PhaseVerify", Fmt.Bytes(p.Bytes), Fmt.Bytes(p.Total), speed),
            _ => L.Format("Flash_PhaseHash", Fmt.Bytes(p.Bytes), speed),
        };
    }

    // ---- Page lifecycle ------------------------------------------------------------------------------------------------

    protected override Task LoadAsync(CancellationToken cancellationToken) => Picker.RefreshAsync(cancellationToken);

    protected override void Relocalize()
    {
        RaiseImage();
        RaiseState();
        RaiseRun();
        OnPropertyChanged(nameof(HashStatus));
    }

    protected override void DisposeCore()
    {
        Picker.SelectionChanged -= OnPickerChanged;
        Confirm.PropertyChanged -= OnConfirmChanged;
        Confirm.Cancel();
        _runCts?.Cancel();
        _hashCts?.Cancel();
    }

    private void OnPickerChanged(object? sender, EventArgs e) => RaiseState();

    private void OnConfirmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DestructiveConfirmViewModel.IsOpen))
        {
            FlashCommand.NotifyCanExecuteChanged();
        }
    }

    private void RaiseImage()
    {
        OnPropertyChanged(nameof(HasImage));
        OnPropertyChanged(nameof(ImageError));
        OnPropertyChanged(nameof(HasImageError));
        OnPropertyChanged(nameof(ShowNoImage));
        OnPropertyChanged(nameof(ImageName));
        OnPropertyChanged(nameof(ImageSize));
        OnPropertyChanged(nameof(ImageType));
        OnPropertyChanged(nameof(ImageWarnings));
        OnPropertyChanged(nameof(HasImageWarnings));
    }

    private void RaiseState()
    {
        OnPropertyChanged(nameof(Blocker));
        OnPropertyChanged(nameof(HasBlocker));
        OnPropertyChanged(nameof(Summary));
        FlashCommand.NotifyCanExecuteChanged();
    }

    private void RaiseRun()
    {
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(ShowProgress));
        OnPropertyChanged(nameof(HasResult));
        OnPropertyChanged(nameof(ResultVerified));
        OnPropertyChanged(nameof(ResultIsDryRun));
        OnPropertyChanged(nameof(ResultTitle));
        OnPropertyChanged(nameof(ResultBytes));
        OnPropertyChanged(nameof(ResultDuration));
        OnPropertyChanged(nameof(ResultSource));
        OnPropertyChanged(nameof(ResultReadBack));
    }
}
