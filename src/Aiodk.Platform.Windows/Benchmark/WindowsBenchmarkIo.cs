using System.Runtime.Versioning;
using Aiodk.Core.Benchmark;

namespace Aiodk.Platform.Windows.Benchmark;

// OWNED BY THE BENCHMARK FEATURE. Placeholder from the v0.3.0 foundation.

/// <summary>Cache-bypassing file I/O for the benchmark (FILE_FLAG_NO_BUFFERING | FILE_FLAG_WRITE_THROUGH).</summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed class WindowsBenchmarkIo : IBenchmarkIo
{
    public bool IsSupported => true;
}
