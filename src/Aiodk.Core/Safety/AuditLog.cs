using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aiodk.Core.Safety;

/// <summary>One line of the local audit log: what destructive step ran, on what, with what result.</summary>
/// <param name="Action">e.g. "format", "flash", "clean".</param>
/// <param name="Disk">The disk written to, if any.</param>
/// <param name="Target">Human-readable target (volume, path count, image name).</param>
/// <param name="Result">"started", "ok", "failed", "cancelled", "refused".</param>
public sealed record AuditEntry(
    DateTimeOffset Time,
    string Action,
    DiskIdentity? Disk,
    string Target,
    string Result,
    bool DryRun,
    string? Detail = null);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = false)]
[JsonSerializable(typeof(AuditEntry))]
internal sealed partial class AuditJsonContext : JsonSerializerContext;

/// <summary>
/// Appends JSON lines to a local file (Windows: <c>%LOCALAPPDATA%\aiodk\audit.log</c>). Never sent anywhere.
/// Writing the log must never break the operation it records, so failures are swallowed and reported as false.
/// </summary>
public sealed class AuditLog(string path)
{
    private static readonly Lock Gate = new();

    public string Path { get; } = path;

    public static string DefaultPath() =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "aiodk", "audit.log");

    public bool Append(AuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        try
        {
            var line = JsonSerializer.Serialize(entry, AuditJsonContext.Default.AuditEntry) + "\n";
            lock (Gate)
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
                File.AppendAllText(Path, line, new UTF8Encoding(false));
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }
}
