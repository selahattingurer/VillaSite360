using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using VillaSite360.Application.Common;

namespace VillaSite360.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (AppException ex)
        {
            await WriteProblemAsync(context, ex.StatusCode, ex.Message, ex.Errors);
        }
        catch (UnauthorizedAccessException)
        {
            await WriteProblemAsync(context, StatusCodes.Status403Forbidden, "Bu işlem için yetkiniz yok.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Beklenmeyen hata: {Path}", context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError,
                "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.");
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, int status, string detail,
        Dictionary<string, string[]>? errors = null)
    {
        if (context.Response.HasStarted) return;

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        var problem = new Dictionary<string, object?>
        {
            ["type"] = $"https://api.villasite360.local/problems/{status}",
            ["title"] = status switch
            {
                400 => "Validation failed",
                401 => "Unauthorized",
                403 => "Forbidden",
                404 => "Not found",
                409 => "Conflict",
                429 => "Too many requests",
                _ => "Server error"
            },
            ["status"] = status,
            ["detail"] = detail,
            ["traceId"] = context.TraceIdentifier
        };
        if (errors is { Count: > 0 }) problem["errors"] = errors;

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
