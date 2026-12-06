using Aiodk.Core.Safety;

namespace Aiodk.Platform.Windows.Tests.Sandbox;

/// <summary>The sandbox itself works, and the real disk probe sees a VHDX as a writable non-system disk behind Advanced.</summary>
public sealed class VirtualDiskTests
{
    [Fact]
    public async Task Vhdx_is_listed_as_an_internal_disk_that_needs_advanced()
    {
        VirtualDisk.RequireSandbox();
        using var vhd = VirtualDisk.Create(64, "fat32", "AIODKTEST");
        var report = await new WindowsPlatformBackend().Disks.GetAsync(TestContext.Current.CancellationToken);
        var disk = Assert.Single(report.Data!.Disks, d => d.Number == vhd.Number);
        Assert.Equal(vhd.SizeBytes, disk.SizeBytes);

        var verdict = TargetPolicy.Evaluate(disk, new TargetPolicyOptions(), Environment.GetEnvironmentVariable("SystemDrive"));
        Assert.False(verdict.IsHidden);
        Assert.False(verdict.IsAllowed);
        Assert.True(TargetPolicy.Evaluate(disk, new TargetPolicyOptions(Advanced: true), "C:").IsAllowed);
        Assert.Contains(disk.Volumes, v => v.Label == "AIODKTEST");
    }
}
