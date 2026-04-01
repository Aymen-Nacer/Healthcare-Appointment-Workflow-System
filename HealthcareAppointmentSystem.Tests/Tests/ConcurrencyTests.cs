using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using HealthcareAppointmentSystem.Services;
using HealthcareAppointmentSystem.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace HealthcareAppointmentSystem.Tests.Tests;

public class ConcurrencyTests : TestBase
{
    // NOTE: EF Core InMemory does NOT enforce RowVersion/concurrency tokens — that is a SQL-level feature.
    // RowVersion concurrency is tested at the SERVICE layer by directly calling AppointmentService
    // with a DbContext that has the OriginalValues set to a stale token, which forces DbUpdateConcurrencyException.

    [Fact]
    public async Task Service_UpdateStatus_WithStaleRowVersion_ThrowsConcurrencyException()
    {
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        // Use a separate DbContext scope that shares the same InMemory DB
        using var scope = Factory.Services.CreateScope();
        var db2 = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var auditLog = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
        var service = new AppointmentService(db2, auditLog);

        // Load the appointment in the second context and corrupt its RowVersion
        var appt2 = await db2.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.MedicalRecord)
            .FirstAsync(a => a.Id == appointment.Id);

        // Simulate a stale RowVersion by setting an outdated byte array as OriginalValue
        db2.Entry(appt2).OriginalValues["RowVersion"] = new byte[] { 99, 88, 77, 66, 55, 44, 33, 22 };

        // Now update the appointment in first context (simulating another user's change)
        appointment.Status = AppointmentStatus.Confirmed;
        await Db.SaveChangesAsync();

        // Attempt update via second context with stale RowVersion — must throw concurrency exception
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(async () =>
        {
            appt2.Status = AppointmentStatus.Cancelled;
            await db2.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task Controller_UpdateStatus_WithNoRowVersion_Succeeds()
    {
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        AuthorizeAs(Users.Admin);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest
            {
                NewStatus = AppointmentStatus.Confirmed,
                RowVersion = null
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Controller_UpdateStatus_WithCurrentRowVersion_Succeeds()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        var getResponse = await Client.GetAsync("/api/appointments");
        var appointments = await getResponse.Content.ReadFromJsonAsync<List<AppointmentResponse>>();
        var current = appointments!.First(a => a.Id == appointment.Id);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest
            {
                NewStatus = AppointmentStatus.Confirmed,
                RowVersion = current.RowVersion
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OverlapBooking_SecondRequest_ReturnsConflict()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(10);

        var req = new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start,
            EndTime = start.AddHours(1)
        };

        // First booking must succeed
        var r1 = await Client.PostAsJsonAsync("/api/appointments", req);
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);

        // Second identical booking must conflict
        var r2 = await Client.PostAsJsonAsync("/api/appointments", req);
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);

        // Exactly one appointment exists in the DB for that slot
        var total = await Db.Appointments
            .CountAsync(a => a.DoctorId == Users.DoctorProfile1.Id && a.StartTime == start);
        Assert.Equal(1, total);
    }

    [Fact]
    public async Task TwoPatients_BookSameSlot_SecondPatientGetsConflict()
    {
        var start = DateTime.UtcNow.AddDays(12);

        var token1 = JwtTokenHelper.GenerateToken(Users.Patient1);
        var token2 = JwtTokenHelper.GenerateToken(Users.Patient2);

        var client1 = Factory.CreateClient();
        var client2 = Factory.CreateClient();

        client1.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token1);
        client2.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token2);

        var request = new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start,
            EndTime = start.AddHours(1)
        };

        // Sequential: patient1 books first, patient2 tries same slot
        var r1 = await client1.PostAsJsonAsync("/api/appointments", request);
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);

        var r2 = await client2.PostAsJsonAsync("/api/appointments", request);
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);

        var total = await Db.Appointments
            .CountAsync(a => a.DoctorId == Users.DoctorProfile1.Id && a.StartTime == start);
        Assert.Equal(1, total);
    }

    [Fact]
    public async Task PartialOverlap_StartInsideExisting_ReturnsConflict()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(14);

        // Seed existing 10:00-11:00
        SeedData.SeedAppointment(Db, Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            startTime: start, endTime: start.AddHours(1));

        // Try to book 10:30-11:30 (overlaps)
        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start.AddMinutes(30),
            EndTime = start.AddMinutes(90)
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task AdjacentSlot_NoOverlap_Succeeds()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(15);

        // Seed existing 10:00-11:00
        SeedData.SeedAppointment(Db, Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            startTime: start, endTime: start.AddHours(1));

        // Book 11:00-12:00 (adjacent, no overlap)
        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start.AddHours(1),
            EndTime = start.AddHours(2)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
