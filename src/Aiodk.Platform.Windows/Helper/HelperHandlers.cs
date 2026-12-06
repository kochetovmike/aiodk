using System.Runtime.Versioning;
using Aiodk.Core.Helper;
using Aiodk.Core.Safety;
using Aiodk.Platform.Windows.Cleanup;
using Aiodk.Platform.Windows.Flash;
using Aiodk.Platform.Windows.Format;

namespace Aiodk.Platform.Windows.Helper;

/// <summary>The helper's command handlers. Adding a command means adding it to <see cref="HelperCommands"/> and here.</summary>
[SupportedOSPlatform("windows6.0.6000")]
internal static class HelperHandlers
{
    public static IReadOnlyList<IHelperCommandHandler> Create(AuditLog audit) =>
    [
        new FormatDiskHandler(audit),
        new FlashImageHandler(audit),
        new CleanPathsHandler(audit),
    ];
}
