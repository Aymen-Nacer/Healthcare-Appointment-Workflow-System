using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using HealthcareAppointmentSystem.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace HealthcareAppointmentSystem.Tests.Tests;

public class MedicalRecordTests : TestBase
{
    [Fact]
    public async Task Doctor_CanCreate_MedicalRecord_WhenInProgress()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        var response = await Client.PostAsJsonAsync("/api/medical-records", new CreateMedicalRecordRequest
        {
            AppointmentId = appointment.Id,
            Diagnosis = "Hypertension",
            Notes = "Monitor blood pressure daily"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MedicalRecordResponse>();
        Assert.NotNull(body);
        Assert.Equal("Hypertension", body!.Diagnosis);
        Assert.Equal(appointment.Id, body.AppointmentId);
    }

    [Fact]
    public async Task Doctor_CannotCreate_MedicalRecord_WhenScheduled()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Scheduled);

        var response = await Client.PostAsJsonAsync("/api/medical-records", new CreateMedicalRecordRequest
        {
            AppointmentId = appointment.Id,
            Diagnosis = "Some Diagnosis",
            Notes = "Notes"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Doctor_CannotCreate_MedicalRecord_WhenConfirmed()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.Confirmed);

        var response = await Client.PostAsJsonAsync("/api/medical-records", new CreateMedicalRecordRequest
        {
            AppointmentId = appointment.Id,
            Diagnosis = "Some Diagnosis",
            Notes = "Notes"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Doctor_CannotCreate_DuplicateMedicalRecord()
    {
        AuthorizeAs(Users.Doctor1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        SeedData.SeedMedicalRecord(Db, appointment.Id);

        var response = await Client.PostAsJsonAsync("/api/medical-records", new CreateMedicalRecordRequest
        {
            AppointmentId = appointment.Id,
            Diagnosis = "Another Diagnosis",
            Notes = "Notes"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Doctor_CannotCreate_MedicalRecord_ForOtherDoctorsAppointment()
    {
        AuthorizeAs(Users.Doctor2);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        var response = await Client.PostAsJsonAsync("/api/medical-records", new CreateMedicalRecordRequest
        {
            AppointmentId = appointment.Id,
            Diagnosis = "Unauthorized Diagnosis",
            Notes = "Notes"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Patient_CanRead_OwnMedicalRecord()
    {
        AuthorizeAs(Users.Patient1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        SeedData.SeedMedicalRecord(Db, appointment.Id, "Flu", "Rest");

        var response = await Client.GetAsync($"/api/medical-records/{appointment.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MedicalRecordResponse>();
        Assert.Equal("Flu", body!.Diagnosis);
    }

    [Fact]
    public async Task Patient_CannotRead_AnotherPatientsMedicalRecord()
    {
        AuthorizeAs(Users.Patient2);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        SeedData.SeedMedicalRecord(Db, appointment.Id, "Flu", "Rest");

        var response = await Client.GetAsync($"/api/medical-records/{appointment.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanRead_AnyMedicalRecord()
    {
        AuthorizeAs(Users.Admin);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        SeedData.SeedMedicalRecord(Db, appointment.Id, "Diabetes", "Low sugar diet");

        var response = await Client.GetAsync($"/api/medical-records/{appointment.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MedicalRecordResponse>();
        Assert.Equal("Diabetes", body!.Diagnosis);
    }

    [Fact]
    public async Task GetMedicalRecord_NonExistent_ReturnsNotFound()
    {
        AuthorizeAs(Users.Admin);
        var response = await Client.GetAsync("/api/medical-records/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Patient_CannotCreate_MedicalRecord()
    {
        AuthorizeAs(Users.Patient1);
        var appointment = SeedData.SeedAppointment(Db,
            Users.PatientProfile1.Id, Users.DoctorProfile1.Id,
            AppointmentStatus.InProgress);

        var response = await Client.PostAsJsonAsync("/api/medical-records", new CreateMedicalRecordRequest
        {
            AppointmentId = appointment.Id,
            Diagnosis = "Self Diagnosed",
            Notes = "Guessing"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
