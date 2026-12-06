namespace Aiodk.Core.Cleanup;

// OWNED BY THE CLEANUP FEATURE. Placeholder from the v0.3.0 foundation: define the members the cleanup scanner/executor needs
// from the OS here (known folders, Recycle Bin, in-use checks, ...), implement them in UnsupportedCleanupPlatform below and
// in Aiodk.Platform.Windows/Cleanup/WindowsCleanupPlatform.cs.

/// <summary>OS services for cache cleanup (computer and portable drives).</summary>
public interface ICleanupPlatform
{
    bool IsSupported { get; }
}

public sealed class UnsupportedCleanupPlatform : ICleanupPlatform
{
    public static UnsupportedCleanupPlatform Instance { get; } = new();

    public bool IsSupported => false;
}
