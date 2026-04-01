using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.DTOs;
using HealthcareAppointmentSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthcareAppointmentSystem.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly ITokenService _tokenService;

    public AuthService(AppDbContext context, ITokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            throw new InvalidOperationException("Email is already registered.");

        var user = new User
        {
            Name = request.Name,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        if (request.Role == UserRole.Doctor)
        {
            _context.DoctorProfiles.Add(new DoctorProfile { UserId = user.Id, Specialty = "General" });
            await _context.SaveChangesAsync();
        }
        else if (request.Role == UserRole.Patient)
        {
            _context.PatientProfiles.Add(new PatientProfile { UserId = user.Id });
            await _context.SaveChangesAsync();
        }

        return new AuthResponse
        {
            Token = _tokenService.GenerateToken(user),
            Name = user.Name,
            Email = user.Email,
            Role = user.Role.ToString(),
            UserId = user.Id
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        return new AuthResponse
        {
            Token = _tokenService.GenerateToken(user),
            Name = user.Name,
            Email = user.Email,
            Role = user.Role.ToString(),
            UserId = user.Id
        };
    }
}
