using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareAppointmentSystem.Controllers;

[ApiController]
[Route("api/doctors")]
[Authorize]
public class DoctorsController : ControllerBase
{
    private readonly AppDbContext _context;

    public DoctorsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DoctorResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDoctors()
    {
        var doctors = await _context.DoctorProfiles
            .Include(d => d.User)
            .Select(d => new DoctorResponse
            {
                DoctorProfileId = d.Id,
                UserId = d.UserId,
                Name = d.User.Name,
                Email = d.User.Email,
                Specialty = d.Specialty
            })
            .ToListAsync();

        return Ok(doctors);
    }
}
