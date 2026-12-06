using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;

namespace Aiodk.Platform.Windows.Displays;

// OWNED BY THE SENSORS/DISPLAYS FEATURE (v0.3.1). Placeholder from the foundation: return the real Windows probe here.
internal static class DisplaysProbeFactory
{
    public static IProbe<DisplayReport> Create() => UnsupportedProbe<DisplayReport>.Instance;
}
