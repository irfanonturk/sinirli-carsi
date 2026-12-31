using Microsoft.Extensions.Configuration;

namespace SinirliCarsi.Infrastructure.Services;

public static class JwtConfiguration
{
    public static string GetSigningSecret(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || System.Text.Encoding.UTF8.GetByteCount(secret) < 64)
            throw new InvalidOperationException("Configure Jwt:Secret with at least 64 bytes using a private environment variable.");
        return secret;
    }
}
