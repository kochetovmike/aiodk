using Aiodk.App.Localization;
using Aiodk.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aiodk.App.ViewModels;

/// <summary>A top-bar tab.</summary>
public sealed partial class NavItem : ObservableObject
{
    public NavItem(PageKind kind, string titleKey, string iconKey)
    {
        Kind = kind;
        TitleKey = titleKey;
        IconKey = iconKey;
        Title = Localizer.Instance[titleKey];
    }

    public PageKind Kind { get; }
    public string TitleKey { get; }

    /// <summary>Key of a geometry in <c>Assets/Icons.axaml</c>.</summary>
    public string IconKey { get; }

    [ObservableProperty]
    public partial string Title { get; set; }

    public void Relocalize() => Title = Localizer.Instance[TitleKey];
}

/// <summary>
/// Shell state: tabs, the current page (created lazily, disposed on leave), theme and language switches.
/// </summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly AppServices _services;
    private bool _windowVisible = true;

    public MainViewModel(AppServices services)
    {
        _services = services;
        Tabs =
        [
            new(PageKind.Dashboard, "Nav_Dashboard", "Icon.Dashboard"),
            new(PageKind.Battery, "Nav_Battery", "Icon.Battery"),
            new(PageKind.Cpu, "Nav_Cpu", "Icon.Cpu"),
            new(PageKind.Gpu, "Nav_Gpu", "Icon.Gpu"),
            new(PageKind.Memory, "Nav_Memory", "Icon.Memory"),
            new(PageKind.Storage, "Nav_Storage", "Icon.Storage"),
            new(PageKind.Ports, "Nav_Ports", "Icon.Ports"),
            new(PageKind.Tools, "Nav_Tools", "Icon.Tools"),
        ];

        Localizer.Instance.LanguageChanged += OnLanguageChanged;
        SelectedTab = Tabs[0];
    }

    public IReadOnlyList<NavItem> Tabs { get; }

    [ObservableProperty]
    public partial NavItem? SelectedTab { get; set; }

    [ObservableProperty]
    public partial PageViewModel? CurrentPage { get; private set; }

    public string WindowTitle => Localizer.Instance["App_WindowTitle"];

    // ---- Theme switch -------------------------------------------------------------------------

    public bool IsDarkTheme => _services.IsDarkTheme;

    /// <summary>Tooltip says what the click does.</summary>
    public string ThemeToggleTip => Localizer.Instance[IsDarkTheme ? "Theme_SwitchToLight" : "Theme_SwitchToDark"];

    [RelayCommand]
    private void ToggleTheme()
    {
        _services.SetTheme(!IsDarkTheme);
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ThemeToggleTip));
    }

    // ---- Language switch ----------------------------------------------------------------------

    public string LanguageCode => Localizer.Instance.Language.ToUpperInvariant();
    public bool IsEnglish => Localizer.Instance.Language == "en";
    public bool IsGerman => Localizer.Instance.Language == "de";
    public bool IsRussian => Localizer.Instance.Language == "ru";

    [RelayCommand]
    private void SetLanguage(string language) => _services.SetLanguage(language);

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        foreach (var tab in Tabs)
        {
            tab.Relocalize();
        }

        OnPropertyChanged(nameof(LanguageCode));
        OnPropertyChanged(nameof(IsEnglish));
        OnPropertyChanged(nameof(IsGerman));
        OnPropertyChanged(nameof(IsRussian));
        OnPropertyChanged(nameof(ThemeToggleTip));
        OnPropertyChanged(nameof(WindowTitle));
    }

    // ---- Navigation ---------------------------------------------------------------------------

    partial void OnSelectedTabChanged(NavItem? value)
    {
        if (value is not null)
        {
            Navigate(value.Kind);
        }
    }

    public void Navigate(PageKind kind)
    {
        if (CurrentPage?.Kind == kind)
        {
            return;
        }

        // Release the page we leave: stops its polling and pending loads, and lets the GC reclaim it.
        var old = CurrentPage;
        var page = CreatePage(kind);
        CurrentPage = page;
        old?.Dispose();
        page.SetActive(_windowVisible);

        if (SelectedTab?.Kind != kind)
        {
            SelectedTab = Tabs.First(t => t.Kind == kind);
        }
    }

    private PageViewModel CreatePage(PageKind kind) => kind switch
    {
        PageKind.Dashboard => new DashboardViewModel(_services),
        PageKind.Battery => new BatteryViewModel(_services),
        PageKind.Cpu => new CpuViewModel(_services),
        PageKind.Gpu => new GpuViewModel(_services),
        PageKind.Memory => new MemoryViewModel(_services),
        PageKind.Storage => new StorageViewModel(_services),
        PageKind.Ports => new PortsViewModel(_services),
        PageKind.Tools => new ToolsViewModel(_services),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>Called by the window when it is minimized or restored; only a visible page may poll.</summary>
    public void SetWindowVisible(bool visible)
    {
        if (_windowVisible == visible)
        {
            return;
        }

        _windowVisible = visible;
        CurrentPage?.SetActive(visible);
    }

    public void Dispose()
    {
        Localizer.Instance.LanguageChanged -= OnLanguageChanged;
        CurrentPage?.Dispose();
        CurrentPage = null;
    }
}
