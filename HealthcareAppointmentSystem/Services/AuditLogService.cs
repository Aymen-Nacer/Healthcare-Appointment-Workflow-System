using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.Models;

namespace HealthcareAppointmentSystem.Services;

public interface IAuditLogService
{
    Task LogAsync(string action, int performedByUserId, string entityName, int entityId, string? metadata = null);
}

public class AuditLogService : IAuditLogService
{
    private readonly AppDbContext _context;

    public AuditLogService(AppDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(string action, int performedByUserId, string entityName, int entityId, string? metadata = null)
    {
        var log = new AuditLog
        {
            Action = action,
            PerformedByUserId = performedByUserId,
            EntityName = entityName,
            EntityId = entityId,
            Metadata = metadata,
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}
