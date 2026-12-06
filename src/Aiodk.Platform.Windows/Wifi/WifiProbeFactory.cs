using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Wifi;

// OWNED BY THE STARTUP/WIFI FEATURE (v0.3.1). Placeholder from the foundation: return the real Windows probe here.
internal static class WifiProbeFactory
{
    public static IProbe<WifiReport> Create() => UnsupportedProbe<WifiReport>.Instance;
}
