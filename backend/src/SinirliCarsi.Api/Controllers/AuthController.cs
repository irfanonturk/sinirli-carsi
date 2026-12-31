using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Application.DTOs;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Domain.Entities;
using SinirliCarsi.Domain.Enums;
using SinirliCarsi.Domain.Exceptions;

namespace SinirliCarsi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _jwt;

    public AuthController(IApplicationDbContext db, IPasswordHasher hasher, IJwtTokenGenerator jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var user = await _db.Users.Include(u => u.Store)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == req.Email.ToLower());

        if (user is null || !_hasher.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });

        var token = _jwt.GenerateToken(user);
        return Ok(new AuthResponse(token, user.Id, user.FullName, user.Email, user.Role.ToString(), user.Store?.Id));
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == req.Email.ToLower()))
            throw new DomainException("Bu e-posta adresi zaten kayıtlı.");

        var role = req.Role?.Trim().ToLowerInvariant() switch
        {
            "customer" => UserRole.Customer,
            "seller" => UserRole.Seller,
            _ => (UserRole?)null
        };
        if (role is null) return BadRequest(new { message = "Yalnızca müşteri veya satıcı kaydı yapılabilir." });
        var user = new User
        {
            FullName = req.FullName,
            Email = req.Email.Trim().ToLowerInvariant(),
            PasswordHash = _hasher.Hash(req.Password),
            Role = role.Value
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var token = _jwt.GenerateToken(user);
        return Ok(new AuthResponse(token, user.Id, user.FullName, user.Email, user.Role.ToString(), null));
    }
}


