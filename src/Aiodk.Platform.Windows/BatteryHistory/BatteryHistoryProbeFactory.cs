using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.BatteryHistory;

internal static class BatteryHistoryProbeFactory
{
    public static IProbe<BatteryHistoryReport> Create() =>
        OperatingSystem.IsWindows() ? new BatteryHistoryProbe() : UnsupportedProbe<BatteryHistoryReport>.Instance;
}
