using LockerSystem.Application.Rentals;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LockerSystem.Api.Errors;

/// <summary>
/// Turns exceptions into standard ProblemDetails answers.
/// Business-rule errors get a clear status; anything else is a 500 that reveals no internals.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            NoLockerAvailableException => (StatusCodes.Status409Conflict, "No locker available"),
            NoActiveRentalException => (StatusCodes.Status404NotFound, "No active rental"),
            BalanceOwingException => (StatusCodes.Status409Conflict, "Balance owing"),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong"),
            
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception");
        }

        httpContext.Response.StatusCode = status;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                // Business errors explain themselves; a 500 never shows internal details.
                Detail = status == StatusCodes.Status500InternalServerError ? null : exception.Message
            }
        });
    }
}