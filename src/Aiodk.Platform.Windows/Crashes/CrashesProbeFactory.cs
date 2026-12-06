using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Crashes;

// OWNED BY THE BATTERY-HISTORY/CRASHES FEATURE (v0.3.1). Placeholder from the foundation: return the real Windows probe here.
internal static class CrashesProbeFactory
{
    public static IProbe<CrashReport> Create() => UnsupportedProbe<CrashReport>.Instance;
}
