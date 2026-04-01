using HealthcareAppointmentSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthcareAppointmentSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Users.AnyAsync())
            return;

        var adminUser = new User
        {
            Name = "Admin User",
            Email = "admin@healthcare.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Role = UserRole.Admin
        };

        var doctor1User = new User
        {
            Name = "Dr. Alice Smith",
            Email = "alice.smith@healthcare.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123"),
            Role = UserRole.Doctor
        };

        var doctor2User = new User
        {
            Name = "Dr. Bob Johnson",
            Email = "bob.johnson@healthcare.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor@123"),
            Role = UserRole.Doctor
        };

        var patient1User = new User
        {
            Name = "Carol White",
            Email = "carol.white@email.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Patient@123"),
            Role = UserRole.Patient
        };

        var patient2User = new User
        {
            Name = "David Brown",
            Email = "david.brown@email.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Patient@123"),
            Role = UserRole.Patient
        };

        await context.Users.AddRangeAsync(adminUser, doctor1User, doctor2User, patient1User, patient2User);
        await context.SaveChangesAsync();

        var doctor1Profile = new DoctorProfile
        {
            UserId = doctor1User.Id,
            Specialty = "Cardiology"
        };

        var doctor2Profile = new DoctorProfile
        {
            UserId = doctor2User.Id,
            Specialty = "General Practice"
        };

        var patient1Profile = new PatientProfile { UserId = patient1User.Id };
        var patient2Profile = new PatientProfile { UserId = patient2User.Id };

        await context.DoctorProfiles.AddRangeAsync(doctor1Profile, doctor2Profile);
        await context.PatientProfiles.AddRangeAsync(patient1Profile, patient2Profile);
        await context.SaveChangesAsync();
    }
}
