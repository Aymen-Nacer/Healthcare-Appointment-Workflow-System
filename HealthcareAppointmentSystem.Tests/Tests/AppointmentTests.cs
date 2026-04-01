using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using HealthcareAppointmentSystem.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace HealthcareAppointmentSystem.Tests.Tests;

public class AppointmentTests : TestBase
{
    [Fact]
    public async Task Patient_CanBook_ValidAppointment()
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
        var body = await response.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.NotNull(body);
        Assert.Equal("Scheduled", body!.Status);
        Assert.Equal(Users.DoctorProfile1.Id, body.DoctorId);
    }

    [Fact]
    public async Task Patient_CannotBook_AppointmentInThePast()
    {
        AuthorizeAs(Users.Patient1);

        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = DateTime.UtcNow.AddDays(-1),
            EndTime = DateTime.UtcNow.AddDays(-1).AddHours(1)
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patient_CannotBook_OverlappingAppointment()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(4);

        SeedData.SeedAppointment(Db, Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            startTime: start, endTime: start.AddHours(1));

        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start.AddMinutes(30),
            EndTime = start.AddMinutes(90)
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Patient_CanBook_NonOverlappingAdjacentAppointment()
    {
        AuthorizeAs(Users.Patient1);
        var start = DateTime.UtcNow.AddDays(5);

        SeedData.SeedAppointment(Db, Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            startTime: start, endTime: start.AddHours(1));

        var response = await Client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest
        {
            DoctorId = Users.DoctorProfile1.Id,
            StartTime = start.AddHours(1),
            EndTime = start.AddHours(2)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanConfirm_ScheduledAppointment()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Confirmed });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.Equal("Confirmed", body!.Status);
    }

    [Fact]
    public async Task Admin_CanCancel_ScheduledAppointment()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Cancelled });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.Equal("Cancelled", body!.Status);
    }

    [Fact]
    public async Task Admin_CanCancel_ConfirmedAppointment()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Confirmed);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Cancelled });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.Equal("Cancelled", body!.Status);
    }

    [Fact]
    public async Task Admin_CannotCancel_InProgressAppointment()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Cancelled });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Doctor_CanMarkConfirmed_AsInProgress()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Confirmed);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.InProgress });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.Equal("InProgress", body!.Status);
    }

    [Fact]
    public async Task Doctor_CanMarkInProgress_AsCompleted_WithMedicalRecord()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        SeedData.SeedMedicalRecord(Db, appointment.Id);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Completed });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AppointmentResponse>();
        Assert.Equal("Completed", body!.Status);
    }

    [Fact]
    public async Task Doctor_CannotComplete_Without_MedicalRecord()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Completed });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Doctor_CannotUpdate_OtherDoctorsAppointment()
    {
        AuthorizeAs(Users.Doctor2);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Confirmed);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.InProgress });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task StatusTransition_CannotSkip_ScheduledToInProgress()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.InProgress });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StatusTransition_CannotSkip_ScheduledToCompleted()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Completed });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StatusTransition_CannotModify_CompletedAppointment()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Completed);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Cancelled });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotConfirm_AlreadyConfirmedAppointment()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Confirmed);

        var response = await Client.PatchAsJsonAsync($"/api/appointments/{appointment.Id}/status",
            new UpdateAppointmentStatusRequest { NewStatus = AppointmentStatus.Confirmed });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patient_CanSeeOnly_OwnAppointments()
    {
        AuthorizeAs(Users.Patient1);

        SeedData.SeedAppointment(Db, Users.PatientProfile1.Id, Users.DoctorProfile1.Id);
        SeedData.SeedAppointment(Db, Users.PatientProfile2.Id, Users.DoctorProfile1.Id);

        var response = await Client.GetAsync("/api/appointments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<AppointmentResponse>>();
        Assert.NotNull(body);
        Assert.All(body!, a => Assert.Equal(Users.PatientProfile1.Id, a.PatientId));
    }

    [Fact]
    public async Task Doctor_CanSeeOnly_OwnAppointments()
    {
        AuthorizeAs(Users.Doctor1);

        SeedData.SeedAppointment(Db, Users.PatientProfile1.Id, Users.DoctorProfile1.Id);
        SeedData.SeedAppointment(Db, Users.PatientProfile1.Id, Users.DoctorProfile2.Id);

        var response = await Client.GetAsync("/api/appointments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<AppointmentResponse>>();
        Assert.NotNull(body);
        Assert.All(body!, a => Assert.Equal(Users.DoctorProfile1.Id, a.DoctorId));
    }
}
