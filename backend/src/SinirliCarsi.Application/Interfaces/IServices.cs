using SinirliCarsi.Domain.Entities;

namespace SinirliCarsi.Application.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IEmailService
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default);
}

public interface IStockLockService
{
    Task<IAsyncDisposable?> AcquireLockAsync(string resourceKey, TimeSpan expiry, CancellationToken ct = default);
}
