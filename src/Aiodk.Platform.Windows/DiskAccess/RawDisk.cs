using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.Versioning;
using Aiodk.Core.Helper;
using Aiodk.Platform.Windows.Cim;
using Aiodk.Platform.Windows.Native;
using Microsoft.Win32.SafeHandles;

namespace Aiodk.Platform.Windows.DiskAccess;

/// <summary>
/// Exclusive raw access to one physical disk, for Format and Flash (inside the elevated helper only).
/// <see cref="Open"/> locks and dismounts every volume on the disk first and aborts if any lock fails; the locks are held
/// until <see cref="Dispose"/>, which also asks Windows to re-read the partition table.
/// Reads and writes on <see cref="Stream"/> must start and end on <see cref="SectorSize"/> boundaries.
/// </summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed class RawDisk : IDisposable
{
    private const uint FsctlLockVolume = 0x00090018;
    private const uint FsctlUnlockVolume = 0x0009001C;
    private const uint FsctlDismountVolume = 0x00090020;
    private const uint IoctlDiskGetDriveGeometryEx = 0x000700A0;
    private const uint IoctlDiskUpdateProperties = 0x00070140;

    private readonly List<SafeFileHandle> _volumeLocks;
    private readonly SafeFileHandle _disk;

    private RawDisk(int number, SafeFileHandle disk, List<SafeFileHandle> volumeLocks, long length, int sectorSize)
    {
        Number = number;
        _disk = disk;
        _volumeLocks = volumeLocks;
        Length = length;
        SectorSize = sectorSize;
        Stream = new FileStream(disk, FileAccess.ReadWrite, bufferSize: 0);
    }

    public int Number { get; }

    /// <summary>Disk size in bytes, as the driver reports it.</summary>
    public long Length { get; }

    /// <summary>Logical sector size (512 or 4096).</summary>
    public int SectorSize { get; }

    /// <summary>The whole disk. Unbuffered by .NET; call <see cref="Flush"/> before reporting success.</summary>
    public FileStream Stream { get; }

    /// <param name="number">Disk number, already checked with <see cref="TargetGuard.Verify(Core.Safety.DiskIdentity, bool, CancellationToken)"/>.</param>
    /// <param name="dryRun">Locks nothing and opens the disk read-only; writes will fail, so dry-run callers must not write.</param>
    /// <exception cref="HelperCommandException">A volume couldn't be locked (in use) or the disk couldn't be opened.</exception>
    public static RawDisk Open(int number, bool dryRun, IHelperReporter? reporter, CancellationToken cancellationToken)
    {
        var locks = new List<SafeFileHandle>();
        try
        {
            if (!dryRun)
            {
                foreach (var volume in VolumePaths(number, cancellationToken))
                {
                    locks.Add(LockAndDismount(volume, cancellationToken));
                    reporter?.Log($"Locked and dismounted {volume}.");
                }
            }

            var access = dryRun ? NativeIo.GenericRead : NativeIo.GenericRead | NativeIo.GenericWrite;
            var path = string.Create(CultureInfo.InvariantCulture, $@"\\.\PhysicalDrive{number}");
            var disk = NativeIo.OpenDevice(path, access)
                ?? throw new HelperCommandException($"Could not open disk {number} for {(dryRun ? "reading" : "writing")} (error {System.Runtime.InteropServices.Marshal.GetLastPInvokeError()}).");

            Span<byte> geometry = stackalloc byte[256];
            var n = NativeIo.Ioctl(disk, IoctlDiskGetDriveGeometryEx, default, geometry);
            if (n < 32)
            {
                disk.Dispose();
                throw new HelperCommandException($"Could not read the geometry of disk {number}.");
            }

            // DISK_GEOMETRY_EX: DISK_GEOMETRY { Cylinders i64, MediaType i32, TracksPerCylinder u32, SectorsPerTrack u32, BytesPerSector u32 } then DiskSize i64.
            var sector = (int)BinaryPrimitives.ReadUInt32LittleEndian(geometry[20..]);
            var size = BinaryPrimitives.ReadInt64LittleEndian(geometry[24..]);
            return new RawDisk(number, disk, locks, size, sector is 512 or 4096 ? sector : 512);
        }
        catch
        {
            foreach (var h in locks)
            {
                h.Dispose();
            }

            throw;
        }
    }

    /// <summary>Flushes the disk's write cache (FlushFileBuffers).</summary>
    public void Flush() => Stream.Flush(flushToDisk: true);

    /// <summary>Asks Windows to re-read the partition table after it was rewritten.</summary>
    public void UpdateProperties() => NativeIo.Ioctl(_disk, IoctlDiskUpdateProperties, default, default);

    public void Dispose()
    {
        UpdateProperties();
        Stream.Dispose();
        _disk.Dispose();
        foreach (var h in _volumeLocks)
        {
            NativeIo.Ioctl(h, FsctlUnlockVolume, default, default);
            h.Dispose();
        }
    }

    /// <summary><c>\\.\Volume{guid}</c> for every partition of the disk that has a volume.</summary>
    internal static IReadOnlyList<string> VolumePaths(int number, CancellationToken cancellationToken)
    {
        using var cim = new CimQuery(cancellationToken);
        return
        [
            .. cim.Query(CimQuery.Storage, string.Create(CultureInfo.InvariantCulture, $"SELECT AccessPaths FROM MSFT_Partition WHERE DiskNumber = {number}"))
                .SelectMany(r => r.Strings("AccessPaths"))
                .Where(p => p.StartsWith(@"\\?\Volume{", StringComparison.OrdinalIgnoreCase))
                .Select(p => @"\\.\" + p[4..].TrimEnd('\\'))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static SafeFileHandle LockAndDismount(string volume, CancellationToken cancellationToken)
    {
        var h = NativeIo.OpenDevice(volume, NativeIo.GenericRead | NativeIo.GenericWrite)
            ?? throw new HelperCommandException($"Could not open {volume} to lock it. Nothing was written.");
        for (var attempt = 0; ; attempt++)
        {
            if (NativeIo.Ioctl(h, FsctlLockVolume, default, default) >= 0)
            {
                break;
            }

            if (attempt >= 9)
            {
                h.Dispose();
                throw new HelperCommandException("A volume on this disk is in use (an open file or Explorer window?). Close it and try again. Nothing was written.");
            }

            cancellationToken.WaitHandle.WaitOne(300);
            cancellationToken.ThrowIfCancellationRequested();
        }

        if (NativeIo.Ioctl(h, FsctlDismountVolume, default, default) < 0)
        {
            NativeIo.Ioctl(h, FsctlUnlockVolume, default, default);
            h.Dispose();
            throw new HelperCommandException($"Could not dismount {volume}. Nothing was written.");
        }

        return h;
    }
}
