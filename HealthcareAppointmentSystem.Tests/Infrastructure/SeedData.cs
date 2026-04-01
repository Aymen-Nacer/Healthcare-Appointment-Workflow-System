using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.Models;

namespace HealthcareAppointmentSystem.Tests.Infrastructure;

public static class SeedData
{
    public static TestUsers Seed(AppDbContext db)
    {
        var admin = new User { Id = 1, Name = "Admin", Email = "admin@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"), Role = UserRole.Admin };
        var doctor1 = new User { Id = 2, Name = "Doctor One", Email = "doctor1@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123"), Role = UserRole.Doctor };
        var doctor2 = new User { Id = 3, Name = "Doctor Two", Email = "doctor2@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123"), Role = UserRole.Doctor };
        var patient1 = new User { Id = 4, Name = "Patient One", Email = "patient1@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Patient@123"), Role = UserRole.Patient };
        var patient2 = new User { Id = 5, Name = "Patient Two", Email = "patient2@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Patient@123"), Role = UserRole.Patient };

        db.Users.AddRange(admin, doctor1, doctor2, patient1, patient2);
        db.SaveChanges();

        var doctorProfile1 = new DoctorProfile { Id = 1, UserId = 2, Specialty = "Cardiology" };
        var doctorProfile2 = new DoctorProfile { Id = 2, UserId = 3, Specialty = "General Practice" };
        db.DoctorProfiles.AddRange(doctorProfile1, doctorProfile2);

        var patientProfile1 = new PatientProfile { Id = 1, UserId = 4 };
        var patientProfile2 = new PatientProfile { Id = 2, UserId = 5 };
        db.PatientProfiles.AddRange(patientProfile1, patientProfile2);

        db.SaveChanges();

        db.Entry(doctorProfile1).Reference(d => d.User).Load();
        db.Entry(doctorProfile2).Reference(d => d.User).Load();
        db.Entry(patientProfile1).Reference(p => p.User).Load();
        db.Entry(patientProfile2).Reference(p => p.User).Load();

        return new TestUsers
        {
            Admin = admin,
            Doctor1 = doctor1,
            Doctor2 = doctor2,
            Patient1 = patient1,
            Patient2 = patient2,
            DoctorProfile1 = doctorProfile1,
            DoctorProfile2 = doctorProfile2,
            PatientProfile1 = patientProfile1,
            PatientProfile2 = patientProfile2
        };
    }

    public static Appointment SeedAppointment(AppDbContext db, int patientProfileId, int doctorProfileId,
        AppointmentStatus status = AppointmentStatus.Scheduled,
        DateTime? startTime = null, DateTime? endTime = null)
    {
        var start = startTime ?? DateTime.UtcNow.AddDays(1);
        var end = endTime ?? start.AddHours(1);

        var appointment = new Appointment
        {
            PatientId = patientProfileId,
            DoctorId = doctorProfileId,
            StartTime = start,
            EndTime = end,
            Status = status,
            RowVersion = Array.Empty<byte>()
        };

        db.Appointments.Add(appointment);
        db.SaveChanges();
        return appointment;
    }

    public static MedicalRecord SeedMedicalRecord(AppDbContext db, int appointmentId,
        string diagnosis = "Test Diagnosis", string notes = "Test Notes")
    {
        var record = new MedicalRecord
        {
            AppointmentId = appointmentId,
            Diagnosis = diagnosis,
            Notes = notes,
            CreatedAt = DateTime.UtcNow
        };

        db.MedicalRecords.Add(record);
        db.SaveChanges();
        return record;
    }
}

public class TestUsers
{
    public User Admin { get; set; } = null!;
    public User Doctor1 { get; set; } = null!;
    public User Doctor2 { get; set; } = null!;
    public User Patient1 { get; set; } = null!;
    public User Patient2 { get; set; } = null!;
    public DoctorProfile DoctorProfile1 { get; set; } = null!;
    public DoctorProfile DoctorProfile2 { get; set; } = null!;
    public PatientProfile PatientProfile1 { get; set; } = null!;
    public PatientProfile PatientProfile2 { get; set; } = null!;
}
