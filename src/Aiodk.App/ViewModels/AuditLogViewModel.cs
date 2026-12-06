using Aiodk.App.Services;

namespace Aiodk.App.ViewModels;

// OWNED BY THE BENCH-EXPORT/AUDIT FEATURE (v0.3.1). Stub page from the foundation; replace freely (keep name and constructor).
public sealed partial class AuditLogViewModel : PageViewModel
{
    public AuditLogViewModel(AppServices services) : base(services, PageKind.AuditLog)
    {
    }

    protected override string TitleKey => "Nav_AuditLog";

    protected override Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
