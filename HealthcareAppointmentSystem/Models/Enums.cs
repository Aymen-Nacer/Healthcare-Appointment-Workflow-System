namespace HealthcareAppointmentSystem.Models;

public enum UserRole
{
    Admin,
    Doctor,
    Patient
}

public enum AppointmentStatus
{
    Scheduled,
    Confirmed,
    InProgress,
    Completed,
    Cancelled
}
