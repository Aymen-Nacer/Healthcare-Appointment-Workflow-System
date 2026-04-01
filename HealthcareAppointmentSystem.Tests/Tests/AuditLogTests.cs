using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using HealthcareAppointmentSystem.Services;
using HealthcareAppointmentSystem.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace HealthcareAppointmentSystem.Tests.Tests;

public class AuditLogTests : TestBase
{
    [Fact]
    public async Task BookingAppointment_LogsAppointmentCreated()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(3);

        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start,
            EndTime = start.AddHours(1)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var appointment = await response.Content.ReadFromJsonAsync<AppointmentResponse>();

        var logs = await Db.AuditLogs
            .Where(l => l.Action == "AppointmentCreated" && l.EntityId == appointment!.Id)
            .ToListAsync();

        Assert.Single(logs);
        Assert.Equal("Appointment", logs[0].EntityName);
        Assert.Equal(Users.Patient1.Id, logs[0].PerformedByUserId);
        Assert.True(logs[0].Timestamp > DateTime.UtcNow.AddMinutes(-1));
        Assert.Contains($"PatientId={Users.PatientProfile1.Id}", logs[0].Metadata);
        Assert.Contains($"DoctorId={Users.DoctorProfile1.Id}", logs[0].Metadata);
    }

    [Fact]
    public async Task StatusChange_LogsAppointmentStatusChanged()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Confirmed });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var logs = await Db.AuditLogs
            .Where(l => l.Action == "AppointmentStatusChanged" && l.EntityId == appointment.Id)
            .ToListAsync();

        Assert.Single(logs);
        Assert.Equal("Appointment", logs[0].EntityName);
        Assert.Equal(Users.Admin.Id, logs[0].PerformedByUserId);
        Assert.Contains("From=Scheduled", logs[0].Metadata);
        Assert.Contains("To=Confirmed", logs[0].Metadata);
    }

    [Fact]
    public async Task CreatingMedicalRecord_LogsMedicalRecordCreated()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        var response = await Client.PostAsJsonAsync("/api/medical-records", new CreateMedicalRecordRequest
        {
            AppointmentId = appointment.Id,
            Diagnosis = "Cardiac Arrest Risk",
            Notes = "Refer to specialist"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var record = await response.Content.ReadFromJsonAsync<MedicalRecordResponse>();

        var logs = await Db.AuditLogs
            .Where(l => l.Action == "MedicalRecordCreated" && l.EntityId == record!.Id)
            .ToListAsync();

        Assert.Single(logs);
        Assert.Equal("MedicalRecord", logs[0].EntityName);
        Assert.Equal(Users.Doctor1.Id, logs[0].PerformedByUserId);
        Assert.Contains($"AppointmentId={appointment.Id}", logs[0].Metadata);
        Assert.Contains("Cardiac Arrest Risk", logs[0].Metadata);
    }

    [Fact]
    public async Task MultipleStatusChanges_EachLogged_Separately()
    {
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        AuthorizeAs(Users.Admin);
        await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Confirmed });

        AuthorizeAs(Users.Doctor1);
        await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.InProgress });

        var logs = await Db.AuditLogs
            .Where(l => l.Action == "AppointmentStatusChanged" && l.EntityId == appointment.Id)
            .OrderBy(l => l.Timestamp)
            .ToListAsync();

        Assert.Equal(2, logs.Count);
        Assert.Contains("From=Scheduled", logs[0].Metadata);
        Assert.Contains("To=Confirmed", logs[0].Metadata);
        Assert.Contains("From=Confirmed", logs[1].Metadata);
        Assert.Contains("To=InProgress", logs[1].Metadata);
    }

    [Fact]
    public async Task AuditLogTimestamp_IsApproximatelyNow()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(6);

        var before = DateTime.UtcNow;
        await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start,
            EndTime = start.AddHours(1)
        });
        var after = DateTime.UtcNow;

        var log = await Db.AuditLogs
            .Where(l => l.Action == "AppointmentCreated")
            .OrderByDescending(l => l.Timestamp)
            .FirstOrDefaultAsync();

        Assert.NotNull(log);
        Assert.True(log!.Timestamp >= before.AddSeconds(-1));
        Assert.True(log.Timestamp <= after.AddSeconds(1));
    }

    [Fact]
    public async Task Admin_CanFilter_AuditLogsByAction()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(7);
        await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start,
            EndTime = start.AddHours(1)
        });

        AuthorizeAs(Users.Admin);
        var response = await Client.GetAsync("/api/audit-logs?action=AppointmentCreated");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var logs = await response.Content.ReadFromJsonAsync<List<AuditLog>>();
        Assert.NotNull(logs);
        Assert.All(logs!, l => Assert.Contains("AppointmentCreated", l.Action));
    }

    [Fact]
    public async Task Admin_CanFilter_AuditLogsByEntityId()
    {
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        AuthorizeAs(Users.Admin);
        await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Confirmed });

        var response = await Client.GetAsync($"/api/audit-logs?entityId={appointment.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var logs = await response.Content.ReadFromJsonAsync<List<AuditLog>>();
        Assert.NotNull(logs);
        Assert.All(logs!, l => Assert.Equal(appointment.Id, l.EntityId));
    }
}
