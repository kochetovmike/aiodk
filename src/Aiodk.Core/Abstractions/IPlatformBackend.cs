namespace Aiodk.Core.Abstractions;

/// <summary>One per OS. The UI only talks to this interface, never to OS APIs directly.</summary>
public interface IPlatformBackend
{
    /// <summary>"Windows", "macOS" or "Linux".</summary>
    string OsName { get; }
    string OsVersion { get; }

    IBatteryProbe Battery { get; }
    ICpuProbe Cpu { get; }
    IGpuProbe Gpu { get; }
    IMemoryProbe Memory { get; }
    IDiskProbe Disks { get; }
    ISmartProbe Smart { get; }
    IUsbProbe Usb { get; }
    INetPortProbe NetPorts { get; }
    ILiveMetricsProbe Live { get; }
    IElevation Elevation { get; }
}
