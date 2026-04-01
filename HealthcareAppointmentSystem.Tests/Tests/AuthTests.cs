using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using HealthcareAppointmentSystem.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace HealthcareAppointmentSystem.Tests.Tests;

public class AuthTests : TestBase
{
    [Fact]
    public async Task Login_ValidCredentials_ReturnsJwtToken()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = Users.Patient1.Email,
            Password = "Patient@123"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(body);
        Assert.NotEmpty(body!.Token);
        Assert.Equal("Patient", body.Role);
        Assert.Equal(Users.Patient1.Email, body.Email);
    }

    [Fact]
    public async Task Login_InvalidPassword_ReturnsUnauthorized()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = Users.Patient1.Email,
            Password = "WrongPassword"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsUnauthorized()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "nobody@test.com",
            Password = "Patient@123"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_NewPatient_ReturnsCreatedWithToken()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Name = "New Patient",
            Email = "newpatient@test.com",
            Password = "Test@1234",
            Role = UserRole.Patient
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(body);
        Assert.NotEmpty(body!.Token);
        Assert.Equal("Patient", body.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsBadRequest()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Name = "Duplicate",
            Email = Users.Patient1.Email,
            Password = "Test@1234",
            Role = UserRole.Patient
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnauthenticatedRequest_ProtectedEndpoint_ReturnsUnauthorized()
    {
        ClearAuth();
        var response = await Client.GetAsync("/api/appointments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PatientCannotAccess_AdminOnlyAuditLogs_ReturnsForbidden()
    {
        AuthorizeAs(Users.Patient1);
        var response = await Client.GetAsync("/api/audit-logs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DoctorCannotAccess_AdminOnlyAuditLogs_ReturnsForbidden()
    {
        AuthorizeAs(Users.Doctor1);
        var response = await Client.GetAsync("/api/audit-logs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminCanAccess_AuditLogs_ReturnsOk()
    {
        AuthorizeAs(Users.Admin);
        var response = await Client.GetAsync("/api/audit-logs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task DoctorCannotBook_Appointment_ReturnsForbidden()
    {
        AuthorizeAs(Users.Doctor1);
        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = DateTime.UtcNow.AddDays(2),
            EndTime = DateTime.UtcNow.AddDays(2).AddHours(1)
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminCannotBook_Appointment_ReturnsForbidden()
    {
        AuthorizeAs(Users.Admin);
        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = DateTime.UtcNow.AddDays(2),
            EndTime = DateTime.UtcNow.AddDays(2).AddHours(1)
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PatientCannotUpdateStatus_ReturnsForbidden()
    {
        AuthorizeAs(Users.Patient1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Confirmed });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
