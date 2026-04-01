namespace HealthcareAppointmentSystem.Models;

public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public PatientProfile Patient { get; set; } = null!;
    public DoctorProfile Doctor { get; set; } = null!;
    public MedicalRecord? MedicalRecord { get; set; }
}
