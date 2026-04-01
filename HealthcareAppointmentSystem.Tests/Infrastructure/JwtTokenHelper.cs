using HealthcareAppointmentSystem.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace HealthcareAppointmentSystem.Tests.Infrastructure;

public static class JwtTokenHelper
{
    private const string Key = "SuperSecretKeyForHealthcareAppointmentSystem2024!MustBe32CharsMin";
    private const string Issuer = "HealthcareAppointmentSystem";
    private const string Audience = "HealthcareAppointmentSystem";

    public static string GenerateToken(int userId, string email, string name, UserRole role)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, role.ToString()),
            new Claim("userId", userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static string GenerateToken(User user) =>
        GenerateToken(user.Id, user.Email, user.Name, user.Role);
}
