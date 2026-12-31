using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using SinirliCarsi.Api.Middleware;
using SinirliCarsi.Application.Interfaces;
using SinirliCarsi.Application.Services;
using SinirliCarsi.Infrastructure.Persistence;
using SinirliCarsi.Infrastructure.Services;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

var logging = new LoggerConfiguration().WriteTo.Console();
if (!string.IsNullOrWhiteSpace(builder.Configuration["Seq:ServerUrl"]))
    logging.WriteTo.Seq(builder.Configuration["Seq:ServerUrl"]!);
Log.Logger = logging.CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var redisConn = builder.Configuration.GetConnectionString("Redis") ?? "redis:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect($"{redisConn},abortConnect=false"));
builder.Services.AddScoped<IStockLockService, RedisStockLockService>();

builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IEmailService, MailpitEmailService>();
builder.Services.AddSingleton<ICustomizationPricingStrategy, EngravingPricingStrategy>();
builder.Services.AddSingleton<ICustomizationPricingStrategy, MaterialPricingStrategy>();
builder.Services.AddSingleton<ICustomizationPricingStrategy, GiftWrapPricingStrategy>();
builder.Services.AddSingleton<PricingEngine>();
builder.Services.AddScoped<OrderService>();

// Brute-force koruması: Auth endpoint'leri için dakikada en fazla 5 istek
builder.Services.AddRateLimiter(opt =>
{
    opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opt.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

var jwtSecret = JwtConfiguration.GetSigningSecret(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "SinirliCarsi.Api",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "SinirliCarsi.Client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SınırlıÇarşı API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddCors(opt =>
{
    var origins = (builder.Configuration["Cors:AllowedOrigins"] ?? "http://localhost:4100;http://127.0.0.1:4100")
        .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    opt.AddDefaultPolicy(policy => policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseCors();
Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products"));
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(app.Environment.ContentRootPath, "wwwroot"))
});
app.UseRateLimiter();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await db.Database.EnsureCreatedAsync();
    if (builder.Configuration.GetValue<bool>("SeedDemoData"))
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Demo data is restricted to the Development environment.");
        var demoPassword = builder.Configuration["Demo:Password"];
        if (string.IsNullOrWhiteSpace(demoPassword) || demoPassword.Length < 12)
            throw new InvalidOperationException("Configure a private Demo:Password with at least 12 characters.");
        await DataSeeder.SeedAsync(db, hasher, demoPassword);
        await ReviewSeeder.SeedAsync(db);
    }
}

app.Run();



