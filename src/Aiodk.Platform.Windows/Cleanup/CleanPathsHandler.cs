using System.Runtime.Versioning;
using System.Text.Json;
using Aiodk.Core.Helper;
using Aiodk.Core.Safety;

namespace Aiodk.Platform.Windows.Cleanup;

// OWNED BY THE CLEANUP FEATURE. Placeholder from the v0.3.0 foundation: runs inside the elevated helper.

/// <summary>Elevated handler for <see cref="HelperCommands.CleanPaths"/>. Validates its payload and repeats the safety checks itself.</summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed class CleanPathsHandler(AuditLog audit) : IHelperCommandHandler
{
    public string Command => HelperCommands.CleanPaths;

    public Task<JsonElement?> HandleAsync(HelperRequest request, IHelperReporter reporter, CancellationToken cancellationToken)
    {
        _ = audit;
        throw new HelperCommandException("Not implemented yet.");
    }
}
