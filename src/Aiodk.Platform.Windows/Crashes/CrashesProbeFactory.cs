using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Crashes;

internal static class CrashesProbeFactory
{
    public static IProbe<CrashReport> Create() =>
        OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000) ? new CrashesProbe() : UnsupportedProbe<CrashReport>.Instance;
}
