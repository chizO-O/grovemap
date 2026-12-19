using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Services;

/// <summary>One sanitized error contract for unexpected MVC/API failures.
/// Full diagnostics stay in server logs; the desktop receives an actionable message.
/// Never retry a mutation automatically when its outcome might be uncertain.</summary>
public sealed class ApiExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiExceptionHandlingMiddleware> _logger;

    public ApiExceptionHandlingMiddleware(RequestDelegate next, ILogger<ApiExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected. No response can be delivered; do not retry the operation.
            _logger.LogInformation("Client disconnected from {Method} {Path}; trace {TraceId}.",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted) throw;
            _logger.LogError(ex, "API failure on {Method} {Path}; trace {TraceId}.",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            var (status, message) = Describe(ex);
            context.Response.Clear();
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { message, traceId = context.TraceIdentifier }, context.RequestAborted);
        }
    }

    internal static (int Status, string Message) Describe(Exception ex)
    {
        if (ex is AuditWriteException)
            return (503, "The operation may already have been saved, but its audit entry could not be confirmed. Refresh the record and contact your administrator before retrying.");
        if (ex is DbUpdateConcurrencyException)
            return (409, "The record was changed or removed by another user. Refresh the list before attempting the change again.");

        SqlException? sql = null;
        for (Exception? cause = ex; cause != null; cause = cause.InnerException)
            if (cause is SqlException error) { sql = error; break; }
        if (sql != null)
        {
            // SQL Server constraint/precision errors, including races that pass an initial existence check.
            if (sql.Number is 2601 or 2627) return (409, "A record with that unique identifier already exists. Refresh the list or choose a different identifier.");
            if (sql.Number == 547) return (409, "The action conflicts with linked records or database constraints. Refresh the list and check related records.");
            if (sql.Number is 8152 or 2628 or 8115) return (400, "A field is too long or a numeric amount exceeds the supported database range.");
            if (sql.Number is -2 or 1205 or 53 or 4060 or 258 or 40197 or 40501 or 40613)
                return (503, "Database temporarily unavailable or busy. Reconnect and check whether the change was saved before retrying.");
        }
        if (ex is TimeoutException)
            return (503, "The operation timed out. Refresh and check whether a change was saved before retrying.");
        return (500, "The server could not finish the operation. Check whether your change was saved, and give your administrator the error reference if the issue persists.");
    }
}

/// <summary>Tenant and platform databases are separate stores. An audit write failure does
/// not prove that the preceding business transaction failed or rolled back.</summary>
internal sealed class AuditWriteException : Exception
{
    internal AuditWriteException(Exception inner) : base("Audit entry could not be persisted.", inner) { }
}
