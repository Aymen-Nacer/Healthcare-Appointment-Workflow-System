using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthcareAppointmentSystem.Services;

public interface IMedicalRecordService
{
    Task<MedicalRecordResponse> CreateAsync(CreateMedicalRecordRequest request, int doctorUserId);
    Task<MedicalRecordResponse> GetByAppointmentIdAsync(int appointmentId, int requestingUserId, string requestingRole);
}

public class MedicalRecordService : IMedicalRecordService
{
    private readonly AppDbContext _context;
    private readonly IAuditLogService _auditLog;

    public MedicalRecordService(AppDbContext context, IAuditLogService auditLog)
    {
        _context = context;
        _auditLog = auditLog;
    }

    public async Task<MedicalRecordResponse> CreateAsync(CreateMedicalRecordRequest request, int doctorUserId)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.MedicalRecord)
            .FirstOrDefaultAsync(a => a.Id == request.AppointmentId)
            ?? throw new KeyNotFoundException($"Appointment with ID {request.AppointmentId} not found.");

        if (appointment.Status != AppointmentStatus.InProgress)
            throw new InvalidOperationException("Medical records can only be created when the appointment is InProgress.");

        if (appointment.MedicalRecord != null)
            throw new InvalidOperationException("A medical record already exists for this appointment.");

        var doctorProfile = await _context.DoctorProfiles.FirstOrDefaultAsync(d => d.UserId == doctorUserId)
            ?? throw new InvalidOperationException("Doctor profile not found.");

        if (appointment.DoctorId != doctorProfile.Id)
            throw new UnauthorizedAccessException("You can only create medical records for your own appointments.");

        var record = new MedicalRecord
        {
            AppointmentId = request.AppointmentId,
            Diagnosis = request.Diagnosis,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };

        _context.MedicalRecords.Add(record);
        await _context.SaveChangesAsync();

        await _auditLog.LogAsync(
            "MedicalRecordCreated",
            doctorUserId,
            "MedicalRecord",
            record.Id,
            $"AppointmentId={request.AppointmentId}, Diagnosis={request.Diagnosis}");

        return MapToResponse(record, appointment);
    }

    public async Task<MedicalRecordResponse> GetByAppointmentIdAsync(int appointmentId, int requestingUserId, string requestingRole)
    {
        var record = await _context.MedicalRecords
            .Include(m => m.Appointment)
                .ThenInclude(a => a.Patient)
                .ThenInclude(p => p.User)
            .Include(m => m.Appointment)
                .ThenInclude(a => a.Doctor)
                .ThenInclude(d => d.User)
            .FirstOrDefaultAsync(m => m.AppointmentId == appointmentId)
            ?? throw new KeyNotFoundException($"Medical record for appointment ID {appointmentId} not found.");

        if (requestingRole == "Patient")
        {
            var patientProfile = await _context.PatientProfiles.FirstOrDefaultAsync(p => p.UserId == requestingUserId);
            if (patientProfile == null || record.Appointment.PatientId != patientProfile.Id)
                throw new UnauthorizedAccessException("Access denied to this medical record.");
        }
        else if (requestingRole == "Doctor")
        {
            var doctorProfile = await _context.DoctorProfiles.FirstOrDefaultAsync(d => d.UserId == requestingUserId);
            if (doctorProfile == null || record.Appointment.DoctorId != doctorProfile.Id)
                throw new UnauthorizedAccessException("Access denied to this medical record.");
        }

        return MapToResponse(record, record.Appointment);
    }

    private static MedicalRecordResponse MapToResponse(MedicalRecord record, Appointment appointment)
    {
        return new MedicalRecordResponse
        {
            Id = record.Id,
            AppointmentId = record.AppointmentId,
            PatientName = appointment.Patient?.User?.Name ?? string.Empty,
            DoctorName = appointment.Doctor?.User?.Name ?? string.Empty,
            Diagnosis = record.Diagnosis,
            Notes = record.Notes,
            CreatedAt = record.CreatedAt
        };
    }
}
