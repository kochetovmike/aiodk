using Aiodk.Core.Safety;
using Aiodk.Platform.Windows.DiskAccess;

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

    [Fact]
    public void RawDisk_locks_mounted_volumes_and_writes_sectors()
    {
        VirtualDisk.RequireSandbox();
        using var vhd = VirtualDisk.Create(64, "ntfs", "AIODKRAW");
        Assert.NotEmpty(RawDisk.VolumePaths(vhd.Number, TestContext.Current.CancellationToken));
        var pattern = new byte[4096];
        Random.Shared.NextBytes(pattern);
        using (var raw = RawDisk.Open(vhd.Number, dryRun: false, null, TestContext.Current.CancellationToken))
        {
            Assert.Equal(vhd.SizeBytes, raw.Length);
            raw.Stream.Position = 0;
            raw.Stream.Write(pattern);
            raw.Flush();
        }

        Assert.Equal(pattern, vhd.ReadStart(pattern.Length));
    }
}
