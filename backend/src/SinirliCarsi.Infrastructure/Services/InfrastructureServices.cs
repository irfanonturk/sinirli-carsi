using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Domain.Entities;

namespace SinirliCarsi.Infrastructure.Services;

public class PasswordHasher : IPasswordHasher
{
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<User> _hasher = new(
        Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
    private static readonly User HashSubject = new();

    public string Hash(string password) => _hasher.HashPassword(HashSubject, password);

    public bool Verify(string password, string hash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hash)) return false;
        try
        {
            return _hasher.VerifyHashedPassword(HashSubject, hash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException) { return false; }
        catch (ArgumentException) { return false; }
    }
}

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _config;
    public JwtTokenGenerator(IConfiguration config) => _config = config;

    public string GenerateToken(User user)
    {
        var secret = JwtConfiguration.GetSigningSecret(_config);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "SinirliCarsi.Api",
            audience: _config["Jwt:Audience"] ?? "SinirliCarsi.Client",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class MailpitEmailService : IEmailService
{
    private readonly IConfiguration _config;
    public MailpitEmailService(IConfiguration config) => _config = config;

    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        try
        {
            var host = _config["Smtp:Host"] ?? "mailpit";
            var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 1025;
            using var client = new SmtpClient(host, port);
            using var msg = new MailMessage("noreply@sinirlicarsi.com", toEmail, subject, body);
            await client.SendMailAsync(msg, ct);
        }
        catch
        {
            // Yerel test ortamında SMTP kapalıysa akışı bloklama
        }
    }
}
