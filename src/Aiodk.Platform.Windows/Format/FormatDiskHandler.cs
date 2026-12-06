using System.Runtime.Versioning;
using System.Text.Json;
using Aiodk.Core.Helper;
using Aiodk.Core.Safety;

namespace Aiodk.Platform.Windows.Format;

// OWNED BY THE FORMAT FEATURE. Placeholder from the v0.3.0 foundation: runs inside the elevated helper.

/// <summary>Elevated handler for <see cref="HelperCommands.FormatDisk"/>. Validates its payload and repeats the safety checks itself.</summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed class FormatDiskHandler(AuditLog audit) : IHelperCommandHandler
{
    public string Command => HelperCommands.FormatDisk;

    public Task<JsonElement?> HandleAsync(HelperRequest request, IHelperReporter reporter, CancellationToken cancellationToken)
    {
        _ = audit;
        throw new HelperCommandException("Not implemented yet.");
    }
}
