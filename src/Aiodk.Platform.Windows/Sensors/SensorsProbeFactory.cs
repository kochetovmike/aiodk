using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Sensors;

// OWNED BY THE SENSORS/DISPLAYS FEATURE (v0.3.1). Placeholder from the foundation: return the real Windows probe here.
internal static class SensorsProbeFactory
{
    public static IProbe<SensorReport> Create() => UnsupportedProbe<SensorReport>.Instance;
}
