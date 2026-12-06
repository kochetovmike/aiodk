using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.BatteryHistory;

// OWNED BY THE BATTERY-HISTORY/CRASHES FEATURE (v0.3.1). Placeholder from the foundation: return the real Windows probe here.
internal static class BatteryHistoryProbeFactory
{
    public static IProbe<BatteryHistoryReport> Create() => UnsupportedProbe<BatteryHistoryReport>.Instance;
}
