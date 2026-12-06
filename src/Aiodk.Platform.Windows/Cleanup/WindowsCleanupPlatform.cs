using System.Runtime.Versioning;
using Aiodk.Core.Cleanup;

namespace Aiodk.Platform.Windows.Cleanup;

// OWNED BY THE CLEANUP FEATURE. Placeholder from the v0.3.0 foundation.

/// <summary>Known folders, Recycle Bin and in-use checks for cache cleanup.</summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed class WindowsCleanupPlatform : ICleanupPlatform
{
    public bool IsSupported => true;
}
