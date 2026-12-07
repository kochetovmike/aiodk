using System.Runtime.InteropServices;
using Aiodk.Core.Abstractions;
using Aiodk.Core.Benchmark;
using Aiodk.Core.Cleanup;
using Aiodk.Platform.Windows.Benchmark;
using Aiodk.Platform.Windows.Cleanup;
using Aiodk.Platform.Windows.Elevation;
using Aiodk.Platform.Windows.Helper;
using Aiodk.Platform.Windows.Native;
using Aiodk.Platform.Windows.Probes;

namespace Aiodk.Platform.Windows;

/// <summary>
/// Windows implementation of every Core probe: CIM through Microsoft.Management.Infrastructure (in-process, no PowerShell),
/// plus a few CsWin32 P/Invokes for USB link speed, battery IOCTLs, the NVMe health log and the dashboard metrics.
/// Construct only on Windows 10 or later; elsewhere the constructor throws <see cref="PlatformNotSupportedException"/>.
/// </summary>
public sealed class WindowsPlatformBackend : IPlatformBackend
{
    public WindowsPlatformBackend()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10))
        {
            throw new PlatformNotSupportedException("WindowsPlatformBackend requires Windows 10 or later.");
        }

        var elevation = new WindowsElevation();
        Elevation = elevation;
        Battery = new BatteryProbe();
        Cpu = new CpuProbe();
        Gpu = new GpuProbe();
        Memory = new MemoryProbe();
        Disks = new DiskProbe();
        Smart = new SmartProbe(elevation);
        Usb = new UsbProbe();
        NetPorts = new NetPortProbe(elevation);
        Live = new LiveMetricsProbe();
        Helper = new WindowsHelperLauncher();
        BenchmarkIo = new WindowsBenchmarkIo();
        Cleanup = new WindowsCleanupPlatform();
        Sensors = Aiodk.Platform.Windows.Sensors.SensorsProbeFactory.Create();
        Displays = Aiodk.Platform.Windows.Displays.DisplaysProbeFactory.Create();
        Startup = Aiodk.Platform.Windows.Startup.StartupProbeFactory.Create();
        Wifi = Aiodk.Platform.Windows.Wifi.WifiProbeFactory.Create();
        Crashes = Aiodk.Platform.Windows.Crashes.CrashesProbeFactory.Create();
        BatteryHistory = Aiodk.Platform.Windows.BatteryHistory.BatteryHistoryProbeFactory.Create();
        SystemIdentity = OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000)
            ? new Aiodk.Platform.Windows.DeviceCheck.SystemIdentityProbe()
            : UnsupportedProbe<Aiodk.Core.Models.SystemIdentityReport>.Instance;
        Security = OperatingSystem.IsWindowsVersionAtLeast(8)
            ? new Aiodk.Platform.Windows.DeviceCheck.SecurityProbe()
            : UnsupportedProbe<Aiodk.Core.Models.SecurityReport>.Instance;
        Sound = new Aiodk.Platform.Windows.DeviceCheck.WindowsSoundOutput();
    }

    public string OsName => "Windows";

    /// <summary>e.g. "10.0.26100" (build number; Windows 11 is 10.0.22000+).</summary>
    public string OsVersion => Environment.OSVersion.Version.ToString(3) is var v && !string.IsNullOrEmpty(v) ? v : RuntimeInformation.OSDescription;

    public IBatteryProbe Battery { get; }
    public ICpuProbe Cpu { get; }
    public IGpuProbe Gpu { get; }
    public IMemoryProbe Memory { get; }
    public IDiskProbe Disks { get; }
    public ISmartProbe Smart { get; }
    public IUsbProbe Usb { get; }
    public INetPortProbe NetPorts { get; }
    public ILiveMetricsProbe Live { get; }
    public IElevation Elevation { get; }
    public IHelperLauncher Helper { get; }
    public IBenchmarkIo BenchmarkIo { get; }
    public ICleanupPlatform Cleanup { get; }
    public IProbe<Aiodk.Core.Models.SensorReport> Sensors { get; }
    public IProbe<Aiodk.Core.Models.DisplayReport> Displays { get; }
    public IProbe<Aiodk.Core.Models.StartupReport> Startup { get; }
    public IProbe<Aiodk.Core.Models.WifiReport> Wifi { get; }
    public IProbe<Aiodk.Core.Models.CrashReport> Crashes { get; }
    public IProbe<Aiodk.Core.Models.BatteryHistoryReport> BatteryHistory { get; }
    public IProbe<Aiodk.Core.Models.SystemIdentityReport> SystemIdentity { get; }
    public IProbe<Aiodk.Core.Models.SecurityReport> Security { get; }
    public ISoundOutput Sound { get; }
}
