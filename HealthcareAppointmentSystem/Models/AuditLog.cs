namespace HealthcareAppointmentSystem.Models;

public class AuditLog
{
    public int Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public int PerformedByUserId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string? Metadata { get; set; }
}
