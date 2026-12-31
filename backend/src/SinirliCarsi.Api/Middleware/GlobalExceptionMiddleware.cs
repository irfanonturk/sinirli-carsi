using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SinirliCarsi.Domain.Exceptions;

namespace SinirliCarsi.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DbUpdateConcurrencyException)
        {
            await WriteProblemAsync(context, HttpStatusCode.Conflict, "Kayıt değişti", "Stok veya sipariş başka bir işlemde güncellendi. Sayfayı yenileyip tekrar deneyin.");
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Domain hatası: {Message}", ex.Message);
            await WriteProblemAsync(context, HttpStatusCode.BadRequest, "İş Kuralı Hatası", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Beklenmeyen sunucu hatası");
            await WriteProblemAsync(context, HttpStatusCode.InternalServerError, "Sunucu Hatası", "Beklenmeyen bir hata oluştu.");
        }
    }

    private static async Task WriteProblemAsync(HttpContext ctx, HttpStatusCode status, string title, string detail)
    {
        ctx.Response.StatusCode = (int)status;
        ctx.Response.ContentType = "application/problem+json";
        var problem = new ProblemDetails
        {
            Status = (int)status,
            Title = title,
            Detail = detail,
            Instance = ctx.Request.Path
        };
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
