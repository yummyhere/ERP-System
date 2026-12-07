using BeamTextileERP.Domain.Administration;
using BeamTextileERP.Infrastructure.Persistence;

namespace BeamTextileERP.Infrastructure.Administration;

public static class ErpAuditLogger
{
    public static async Task LogAsync(
        BeamDbContext db,
        string username,
        string action,
        string module,
        string reference,
        string details)
    {
        db.AuditLogs.Add(new AuditLog
        {
            TimestampUtc = DateTime.UtcNow,
            Username = username,
            Action = action,
            Module = module,
            Reference = reference,
            Details = details
        });
        await db.SaveChangesAsync();
    }
}
