using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Startup;

internal static class StartupProbeFactory
{
    public static IProbe<StartupReport> Create() =>
        OperatingSystem.IsWindows() ? new StartupProbe() : UnsupportedProbe<StartupReport>.Instance;
}
