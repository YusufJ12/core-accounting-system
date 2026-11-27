using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CoreAccounting.Application.Common.Interfaces;
using CoreAccounting.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace CoreAccounting.Infrastructure.Auth;

public sealed class JwtTokenGenerator(IConfiguration configuration) : IJwtTokenGenerator
{
    public string GenerateToken(
        Guid userId,
        string email,
        string fullName,
        UserOriginType originType,
        SystemRole systemRole)
    {
        var secret = configuration["Jwt:Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret is missing in configuration.");
        var issuer = configuration["Jwt:Issuer"] ?? "CoreAccountingSystem";
        var audience = configuration["Jwt:Audience"] ?? "CoreAccountingSystemUsers";

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim("full_name", fullName),
            new Claim("origin_type", originType.ToString()),
            new Claim(ClaimTypes.Role, systemRole.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);
    public bool Verify(string password, string passwordHash) => BCrypt.Net.BCrypt.Verify(password, passwordHash);
}
