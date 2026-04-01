using HealthcareAppointmentSystem.Models;
using System.ComponentModel.DataAnnotations;

namespace HealthcareAppointmentSystem.DTOs;

public class CreateAppointmentRequest
{
    [Required]
    public int DoctorId { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }
}

public class UpdateAppointmentStatusRequest
{
    [Required]
    public AppointmentStatus NewStatus { get; set; }

    public byte[]? RowVersion { get; set; }
}

public class AppointmentResponse
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string DoctorSpecialty { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class AppointmentFilterRequest
{
    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
}
