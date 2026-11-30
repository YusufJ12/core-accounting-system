using System.Collections.Concurrent;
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
        SystemRole systemRole,
        int tokenVersion = 1)
    {
        var secret = configuration["Jwt:Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret is missing in configuration.");
        var issuer = configuration["Jwt:Issuer"] ?? "CoreAccountingSystem";
        var audience = configuration["Jwt:Audience"] ?? "CoreAccountingSystemUsers";

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim("full_name", fullName),
            new Claim("origin_type", originType.ToString()),
            new Claim(ClaimTypes.Role, systemRole.ToString()),
            new Claim("token_ver", tokenVersion.ToString())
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
    private static readonly Lazy<string> DummyHashLazy = new(
        () => BCrypt.Net.BCrypt.HashPassword("CoreAcc#TimingGuard!2026", workFactor: 11));

    public string DummyHash => DummyHashLazy.Value;

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    public bool Verify(string password, string passwordHash) =>
        !string.IsNullOrEmpty(passwordHash) && BCrypt.Net.BCrypt.Verify(password, passwordHash);
}

public sealed class InMemoryUserSessionCache : IUserSessionCache
{
    private static readonly TimeSpan EntryTtl = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<Guid, (LiveUserSessionState State, DateTimeOffset ExpiresAt)> _entries = new();

    public bool TryGet(Guid userId, out LiveUserSessionState? state)
    {
        if (_entries.TryGetValue(userId, out var entry))
        {
            if (entry.ExpiresAt > DateTimeOffset.UtcNow)
            {
                state = entry.State;
                return true;
            }

            _entries.TryRemove(userId, out _);
        }

        state = null;
        return false;
    }

    public void Set(Guid userId, LiveUserSessionState state)
    {
        _entries[userId] = (state, DateTimeOffset.UtcNow.Add(EntryTtl));
    }

    public void Invalidate(Guid userId)
    {
        _entries.TryRemove(userId, out _);
    }
}
