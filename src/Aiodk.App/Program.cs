using Avalonia;

namespace Aiodk.App;

internal static class Program
{
    /// <summary>Exit code used when the app is started with <c>--helper</c>, which v0.1 does not implement.</summary>
    internal const int HelperNotAvailableExitCode = 0;

    // Avalonia configuration; don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called.
    [STAThread]
    public static int Main(string[] args)
    {
        // v0.1 has no elevated helper. If something launches us as one, exit cleanly without showing UI.
        if (args.Any(a => string.Equals(a, "--helper", StringComparison.OrdinalIgnoreCase)))
        {
            return HelperNotAvailableExitCode;
        }

        // aiodk.exe --self-test <report-file>: run every probe headless (used by CI on the published exe).
        var selfTest = Array.FindIndex(args, a => string.Equals(a, SelfTest.Flag, StringComparison.OrdinalIgnoreCase));
        if (selfTest >= 0)
        {
            return SelfTest.Run(selfTest + 1 < args.Length ? args[selfTest + 1] : "aiodk-self-test.txt");
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Also used by the visual designer.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            // Software rendering keeps the GPU driver's per-process memory out of the app (RAM budget: < 120 MB).
            .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] })
            .LogToTrace();
}
