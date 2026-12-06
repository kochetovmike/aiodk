using System.Runtime.Versioning;
using System.Text.Json;
using Aiodk.Core.Helper;
using Aiodk.Core.Safety;

namespace Aiodk.Platform.Windows.Flash;

// OWNED BY THE FLASH FEATURE. Placeholder from the v0.3.0 foundation: runs inside the elevated helper.

/// <summary>Elevated handler for <see cref="HelperCommands.FlashImage"/>. Validates its payload and repeats the safety checks itself.</summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed class FlashImageHandler(AuditLog audit) : IHelperCommandHandler
{
    public string Command => HelperCommands.FlashImage;

    public Task<JsonElement?> HandleAsync(HelperRequest request, IHelperReporter reporter, CancellationToken cancellationToken)
    {
        _ = audit;
        throw new HelperCommandException("Not implemented yet.");
    }
}
