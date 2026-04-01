namespace HealthcareAppointmentSystem.DTOs;

public class DoctorResponse
{
    public int DoctorProfileId { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
}
