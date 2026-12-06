using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Sensors;

internal static class SensorsProbeFactory
{
    public static IProbe<SensorReport> Create() =>
        OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000) ? new SensorsProbe() : UnsupportedProbe<SensorReport>.Instance;
}
