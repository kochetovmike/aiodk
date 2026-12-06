using System.Runtime.Versioning;
using Aiodk.Core.Abstractions;
using Aiodk.Core.Models;
using Aiodk.Platform.Windows.Cim;

namespace Aiodk.Platform.Windows.Displays;

/// <summary>Active monitors: mode and HDR from the display configuration API, EDID name/size/connection from <c>root\wmi</c>.</summary>
[SupportedOSPlatform("windows8.1")]
internal sealed class DisplaysProbe : IProbe<DisplayReport>
{
    public Task<ProbeResult<DisplayReport>> GetAsync(CancellationToken cancellationToken = default) =>
        ProbeRunner.RunAsync("Displays", ct =>
        {
            var paths = DisplayConfigReader.Read();
            using var cim = new CimQuery(ct);
            var ids = cim.TryQuery(CimQuery.Wmi, "SELECT InstanceName, Active, UserFriendlyName, ManufacturerName, ProductCodeID, YearOfManufacture FROM WmiMonitorID");
            var basic = cim.TryQuery(CimQuery.Wmi, "SELECT InstanceName, MaxHorizontalImageSize, MaxVerticalImageSize FROM WmiMonitorBasicDisplayParams");
            var conn = cim.TryQuery(CimQuery.Wmi, "SELECT InstanceName, VideoOutputTechnology FROM WmiMonitorConnectionParams");

            var displays = DisplayMapper.Map(paths, ids, basic, conn);
            return displays.Count == 0
                ? ProbeResult<DisplayReport>.Unavailable("Windows reported no active displays.")
                : ProbeResult<DisplayReport>.Ok(new DisplayReport(displays));
        }, cancellationToken);
}
