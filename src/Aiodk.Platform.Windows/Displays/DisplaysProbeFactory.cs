using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Displays;

internal static class DisplaysProbeFactory
{
    public static IProbe<DisplayReport> Create() =>
        OperatingSystem.IsWindowsVersionAtLeast(10) ? new DisplaysProbe() : UnsupportedProbe<DisplayReport>.Instance;
}
