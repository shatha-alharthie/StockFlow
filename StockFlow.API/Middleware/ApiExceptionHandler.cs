using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
namespace StockFlow.API.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, message, code) = exception switch
        {
            ValidationException v => (400, v.Message, "validation"),
            UnauthorizedAccessException => (401, "Invalid credentials or session.", "unauthorized"),
            SqlException s => s.Number switch
            {
                50001 => (403, "Access denied.", "forbidden"),
                50002 => (400, "Invalid request.", "validation"),
                50003 or 1205 or -2 => (503, "Operation temporarily unavailable; retry with the same idempotency key for business writes.", "retry"),
                50004 => (409, "Idempotency key already used with a different request.", "idempotency_conflict"),
                50005 => (409, "Product or warehouse is inactive or missing.", "inactive_resource"),
                50006 => (404, "Resource not found.", "not_found"),
                50007 => (409, "Insufficient stock or invalid receipt quantity.", "quantity_conflict"),
                50008 => (409, "Operation conflicts with the current state.", "state_conflict"),
                2601 or 2627 => (409, "A unique value already exists.", "duplicate"),
                547 => (409, "Operation violates a data constraint.", "constraint"),
                8115 => (409, "Quantity exceeds supported limits.", "overflow"),
                _ => (500, "An unexpected database error occurred.", "internal")
            },
            _ => (500, "An unexpected error occurred.", "internal")
        };
        // Do not log SQL text, parameter values, request bodies or exception messages.
        if (status >= 500) logger.LogError("Request failed: {ErrorType}; SQL number {SqlNumber}; trace {TraceId}", exception.GetType().Name, (exception as SqlException)?.Number, context.TraceIdentifier);
        context.Response.StatusCode = status;
        if (status == 503) context.Response.Headers["Retry-After"] = "2";
        var problem = new ProblemDetails { Status = status, Title = message, Instance = context.Request.Path.Value };
        problem.Extensions["code"] = code; problem.Extensions["traceId"] = context.TraceIdentifier;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}
