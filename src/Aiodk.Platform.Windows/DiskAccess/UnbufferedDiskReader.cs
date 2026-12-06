using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Aiodk.Core.Helper;
using Aiodk.Platform.Windows.Native;
using Microsoft.Win32.SafeHandles;

namespace Aiodk.Platform.Windows.DiskAccess;

/// <summary>
/// A read-only stream over <c>\.\PhysicalDriveN</c> opened with FILE_FLAG_NO_BUFFERING, so a verify pass reads what is on
/// the drive rather than anything Windows still holds in memory. Reads go through an internal page-aligned buffer (the flag
/// requires aligned memory), so callers can pass ordinary arrays; offsets and lengths must be multiples of the sector size.
/// </summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed unsafe class UnbufferedDiskReader : Stream
{
    private const uint FileFlagNoBuffering = 0x20000000;
    private const int Alignment = 4096;
    private const int ChunkBytes = 4 * 1024 * 1024;

    private readonly SafeFileHandle _handle;
    private readonly int _sectorSize;
    private byte* _aligned;
    private long _position;

    private UnbufferedDiskReader(SafeFileHandle handle, long length, int sectorSize)
    {
        _handle = handle;
        Length = length;
        _sectorSize = sectorSize;
        _aligned = (byte*)NativeMemory.AlignedAlloc(ChunkBytes, Alignment);
    }

    /// <exception cref="HelperCommandException">The disk couldn't be opened for unbuffered reading.</exception>
    public static UnbufferedDiskReader Open(int number, long length, int sectorSize)
    {
        var path = string.Create(CultureInfo.InvariantCulture, $@"\.\PhysicalDrive{number}");
        var handle = NativeIo.OpenDevice(path, NativeIo.GenericRead, FileFlagNoBuffering)
            ?? throw new HelperCommandException($"Could not open disk {number} to verify it (error {Marshal.GetLastPInvokeError()}).");
        return new UnbufferedDiskReader(handle, length, sectorSize);
    }

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override long Length { get; }

    public override long Position
    {
        get => _position;
        set => _position = value % _sectorSize == 0 ? value : throw new ArgumentException("Position must be sector-aligned.", nameof(value));
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        ObjectDisposedException.ThrowIf(_aligned is null, this);
        var total = 0;
        while (total < buffer.Length && _position < Length)
        {
            var want = (int)Math.Min(Math.Min(buffer.Length - total, ChunkBytes), Length - _position);
            var aligned = (want + _sectorSize - 1) / _sectorSize * _sectorSize;
            var got = RandomAccess.Read(_handle, new Span<byte>(_aligned, aligned), _position);
            if (got <= 0)
            {
                break;
            }

            var copy = Math.Min(got, want);
            new ReadOnlySpan<byte>(_aligned, copy).CopyTo(buffer[total..]);
            total += copy;
            _position += copy;
            if (got < aligned)
            {
                break;
            }
        }

        return total;
    }

    public override long Seek(long offset, SeekOrigin origin) => Position = origin switch
    {
        SeekOrigin.Begin => offset,
        SeekOrigin.Current => _position + offset,
        _ => Length + offset,
    };

    public override void Flush()
    {
    }

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (_aligned is not null)
        {
            NativeMemory.AlignedFree(_aligned);
            _aligned = null;
        }

        if (disposing)
        {
            _handle.Dispose();
        }

        base.Dispose(disposing);
    }
}
