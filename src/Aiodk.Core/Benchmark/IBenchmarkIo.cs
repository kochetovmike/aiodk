namespace Aiodk.Core.Benchmark;

// OWNED BY THE BENCHMARK FEATURE. Placeholder from the v0.3.0 foundation: define the members the benchmark engine needs
// from the OS here (e.g. opening a test file with the OS's cache bypass), implement them in UnsupportedBenchmarkIo below and
// in Aiodk.Platform.Windows/Benchmark/WindowsBenchmarkIo.cs.

/// <summary>OS services for the disk benchmark (cache-bypassing file I/O). Windows: FILE_FLAG_NO_BUFFERING + write-through.</summary>
public interface IBenchmarkIo
{
    bool IsSupported { get; }
}

public sealed class UnsupportedBenchmarkIo : IBenchmarkIo
{
    public static UnsupportedBenchmarkIo Instance { get; } = new();

    public bool IsSupported => false;
}
