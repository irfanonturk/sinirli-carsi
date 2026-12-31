using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SinirliCarsi.Api.Controllers;
using SinirliCarsi.Application.DTOs;
using SinirliCarsi.Domain.Exceptions;
using SinirliCarsi.Infrastructure.Persistence;
using SinirliCarsi.Infrastructure.Services;
using Testcontainers.PostgreSql;
using Xunit;

namespace SinirliCarsi.IntegrationTests;

public class AuthSecurityIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();
    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private async Task<AuthController> CreateControllerAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        var db = new AppDbContext(options);
        var hasher = new PasswordHasher();
        await DataSeeder.SeedAsync(db, hasher);

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Secret"] = new string('T', 80)
        }).Build();
        var jwt = new JwtTokenGenerator(config);
        return new AuthController(db, hasher, jwt);
    }

    [Theory]
    [InlineData("' OR '1'='1' --")]
    [InlineData("admin@sinirlicarsi.com' --")]
    [InlineData("'; DROP TABLE \"Users\"; --")]
    public async Task Login_WithSqlInjectionPayload_ShouldReturnUnauthorized(string maliciousEmail)
    {
        var controller = await CreateControllerAsync();

        var result = await controller.Login(new LoginRequest(maliciousEmail, "any-password"));

        result.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturnUnauthorized()
    {
        var controller = await CreateControllerAsync();

        var result = await controller.Login(new LoginRequest("admin@sinirlicarsi.com", "YanlisSifre123!"));

        result.Result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnJwtToken()
    {
        var controller = await CreateControllerAsync();

        var result = await controller.Login(new LoginRequest("admin@sinirlicarsi.com", "Demo123!"));

        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var auth = okResult.Value.Should().BeOfType<AuthResponse>().Subject;
        auth.Token.Should().NotBeNullOrWhiteSpace();
        auth.Role.Should().Be("Admin");
    }

    [Fact]
    public async Task Register_WithExistingEmail_ShouldThrowDomainException()
    {
        var controller = await CreateControllerAsync();

        var act = async () => await controller.Register(
            new RegisterRequest("Test Kullanıcı", "admin@sinirlicarsi.com", "Sifre123!"));

        await act.Should().ThrowAsync<DomainException>();
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("admin")]
    [InlineData("2")]
    [InlineData("99")]
    public async Task Register_CannotAssignAdministratorOrNumericRole(string role)
    {
        var controller = await CreateControllerAsync();
        var result = await controller.Register(new RegisterRequest(
            "Test User", "new-user@example.test", "Only-a-test-password!", role));
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }
}
