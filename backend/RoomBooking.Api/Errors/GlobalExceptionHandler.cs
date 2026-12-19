using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace RoomBooking.Api.Errors;

/// <summary>
/// The single place where exceptions become HTTP responses. Every error is returned as
/// ProblemDetails whose "detail" is a message the frontend can show as-is.
/// </summary>
public class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const string UnexpectedErrorMessage = "Something went wrong. Please try again.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            BookingValidationException => (StatusCodes.Status400BadRequest, "Invalid booking"),
            BookingConflictException => (StatusCodes.Status409Conflict, "Booking conflict"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error"),
        };

        var isUnexpected = status == StatusCodes.Status500InternalServerError;
        if (isUnexpected)
        {
            logger.LogError(exception, "Unhandled exception");
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = isUnexpected ? UnexpectedErrorMessage : exception.Message,
            },
        });
    }
}
