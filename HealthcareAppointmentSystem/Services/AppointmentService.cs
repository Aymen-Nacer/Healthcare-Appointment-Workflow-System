using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthcareAppointmentSystem.Services;

public interface IAppointmentService
{
    Task<AppointmentResponse> CreateAppointmentAsync(CreateAppointmentRequest request, int patientUserId);
    Task<IEnumerable<AppointmentResponse>> GetAppointmentsAsync(int? doctorId, int? patientId, int requestingUserId, string requestingRole);
    Task<AppointmentResponse> UpdateStatusAsync(int appointmentId, UpdateAppointmentStatusRequest request, int performingUserId, string performingRole);
}

public class AppointmentService : IAppointmentService
{
    private readonly AppDbContext _context;
    private readonly IAuditLogService _auditLog;

    public AppointmentService(AppDbContext context, IAuditLogService auditLog)
    {
        _context = context;
        _auditLog = auditLog;
    }

    public async Task<AppointmentResponse> CreateAppointmentAsync(CreateAppointmentRequest request, int patientUserId)
    {
        if (request.StartTime <= DateTime.UtcNow)
            throw new ArgumentException("Cannot book an appointment in the past.");

        if (request.EndTime <= request.StartTime)
            throw new ArgumentException("EndTime must be after StartTime.");

        var patientProfile = await _context.PatientProfiles.Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == patientUserId)
            ?? throw new InvalidOperationException("Patient profile not found for the current user.");

        var doctorProfile = await _context.DoctorProfiles.Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == request.DoctorId)
            ?? throw new KeyNotFoundException($"Doctor with ID {request.DoctorId} not found.");

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var hasOverlap = await _context.Appointments
                .AnyAsync(a =>
                    a.DoctorId == request.DoctorId &&
                    a.Status != AppointmentStatus.Cancelled &&
                    a.StartTime < request.EndTime &&
                    a.EndTime > request.StartTime);

            if (hasOverlap)
                throw new InvalidOperationException("The doctor already has an appointment during this time slot.");

            var appointment = new Appointment
            {
                PatientId = patientProfile.Id,
                DoctorId = request.DoctorId,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Status = AppointmentStatus.Scheduled
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _auditLog.LogAsync(
                "AppointmentCreated",
                patientUserId,
                "Appointment",
                appointment.Id,
                $"PatientId={patientProfile.Id}, DoctorId={request.DoctorId}, StartTime={request.StartTime:u}");

            return MapToResponse(appointment, patientProfile.User, doctorProfile);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<IEnumerable<AppointmentResponse>> GetAppointmentsAsync(
        int? doctorId, int? patientId, int requestingUserId, string requestingRole)
    {
        var query = _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .AsQueryable();

        if (requestingRole == "Patient")
        {
            var patientProfile = await _context.PatientProfiles.FirstOrDefaultAsync(p => p.UserId == requestingUserId);
            if (patientProfile != null)
                query = query.Where(a => a.PatientId == patientProfile.Id);
        }
        else if (requestingRole == "Doctor")
        {
            var doctorProfile = await _context.DoctorProfiles.FirstOrDefaultAsync(d => d.UserId == requestingUserId);
            if (doctorProfile != null)
                query = query.Where(a => a.DoctorId == doctorProfile.Id);
        }
        else
        {
            if (doctorId.HasValue)
                query = query.Where(a => a.DoctorId == doctorId.Value);

            if (patientId.HasValue)
                query = query.Where(a => a.PatientId == patientId.Value);
        }

        var appointments = await query.OrderByDescending(a => a.StartTime).ToListAsync();

        return appointments.Select(a => MapToResponse(a, a.Patient.User, a.Doctor));
    }

    public async Task<AppointmentResponse> UpdateStatusAsync(
        int appointmentId, UpdateAppointmentStatusRequest request, int performingUserId, string performingRole)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.MedicalRecord)
            .FirstOrDefaultAsync(a => a.Id == appointmentId)
            ?? throw new KeyNotFoundException($"Appointment with ID {appointmentId} not found.");

        if (appointment.Status == AppointmentStatus.Completed)
            throw new InvalidOperationException("Cannot modify a completed appointment.");

        ValidateStatusTransition(appointment.Status, request.NewStatus, performingRole);

        if (request.NewStatus == AppointmentStatus.Completed && appointment.MedicalRecord == null)
            throw new InvalidOperationException("Cannot complete appointment without a medical record.");

        if (performingRole == "Doctor")
        {
            var doctorProfile = await _context.DoctorProfiles.FirstOrDefaultAsync(d => d.UserId == performingUserId);
            if (doctorProfile == null || doctorProfile.Id != appointment.DoctorId)
                throw new UnauthorizedAccessException("You can only update appointments assigned to you.");
        }

        if (request.RowVersion != null && request.RowVersion.Length > 0)
        {
            _context.Entry(appointment).OriginalValues["RowVersion"] = request.RowVersion;
        }

        var previousStatus = appointment.Status;
        appointment.Status = request.NewStatus;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DbUpdateConcurrencyException(
                "The appointment was modified by another user. Please refresh and try again.");
        }

        await _auditLog.LogAsync(
            "AppointmentStatusChanged",
            performingUserId,
            "Appointment",
            appointment.Id,
            $"From={previousStatus}, To={request.NewStatus}");

        return MapToResponse(appointment, appointment.Patient.User, appointment.Doctor);
    }

    private static void ValidateStatusTransition(AppointmentStatus current, AppointmentStatus next, string role)
    {
        var allowed = (current, next, role) switch
        {
            (AppointmentStatus.Scheduled, AppointmentStatus.Confirmed, "Admin") => true,
            (AppointmentStatus.Scheduled, AppointmentStatus.Cancelled, "Admin") => true,
            (AppointmentStatus.Confirmed, AppointmentStatus.Cancelled, "Admin") => true,
            (AppointmentStatus.Confirmed, AppointmentStatus.InProgress, "Doctor") => true,
            (AppointmentStatus.InProgress, AppointmentStatus.Completed, "Doctor") => true,
            _ => false
        };

        if (!allowed)
            throw new InvalidOperationException(
                $"Transition from '{current}' to '{next}' is not allowed for role '{role}'.");
    }

    private static AppointmentResponse MapToResponse(Appointment a, User patientUser, DoctorProfile doctor)
    {
        return new AppointmentResponse
        {
            Id = a.Id,
            PatientId = a.PatientId,
            PatientName = patientUser.Name,
            DoctorId = a.DoctorId,
            DoctorName = doctor.User?.Name ?? string.Empty,
            DoctorSpecialty = doctor.Specialty,
            StartTime = a.StartTime,
            EndTime = a.EndTime,
            Status = a.Status.ToString(),
            RowVersion = a.RowVersion
        };
    }
}
