using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Wifi;

internal static class WifiProbeFactory
{
    public static IProbe<WifiReport> Create() =>
        OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000) ? new WifiProbe() : UnsupportedProbe<WifiReport>.Instance;
}
