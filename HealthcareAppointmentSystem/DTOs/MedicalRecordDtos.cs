using System.ComponentModel.DataAnnotations;

namespace HealthcareAppointmentSystem.DTOs;

public class CreateMedicalRecordRequest
{
    [Required]
    public int AppointmentId { get; set; }

    [Required]
    public string Diagnosis { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
}

public class MedicalRecordResponse
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
