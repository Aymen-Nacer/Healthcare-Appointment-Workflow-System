using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareAppointmentSystem.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private readonly AppDbContext _context;

    public AuditLogsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AuditLog>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int? entityId,
        [FromQuery] string? action,
        [FromQuery] DateTime? date)
    {
        var query = _context.AuditLogs.AsQueryable();

        if (entityId.HasValue)
            query = query.Where(l => l.EntityId == entityId.Value);

        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(l => l.Action.Contains(action));

        if (date.HasValue)
        {
            var day = date.Value.Date;
            query = query.Where(l => l.Timestamp.Date == day);
        }

        var logs = await query.OrderByDescending(l => l.Timestamp).ToListAsync();
        return Ok(logs);
    }
}
