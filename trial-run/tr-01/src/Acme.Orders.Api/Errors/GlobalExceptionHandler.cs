using Acme.Orders.Application.Common;
using Acme.Orders.Domain;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Errors;

/// <summary>Maps exceptions to status codes and writes one ProblemDetails (RFC 9457) body.</summary>
internal sealed partial class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogAborted(logger);
            return true;
        }

        var problem = exception switch
        {
            NotFoundException => Create(StatusCodes.Status404NotFound, "Not found", exception.Message),
            ConflictException => Create(StatusCodes.Status409Conflict, "Conflict", exception.Message),
            PreconditionFailedException => Create(StatusCodes.Status412PreconditionFailed, "Precondition failed", exception.Message),
            DomainException => Create(StatusCodes.Status400BadRequest, "Business rule violated", exception.Message),
            ValidationException validation => CreateValidation(validation),
            BadHttpRequestException bad => Create(bad.StatusCode, StatusTitle(bad.StatusCode), null),
            ExternalServiceException => Create(StatusCodes.Status502BadGateway, "Bad gateway", "An external service failed."),
            _ => Create(StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred."),
        };

        if (problem.Status >= 500)
        {
            LogServerError(logger, exception);
        }
        else
        {
            LogClientError(logger, problem.Status ?? 0, exception.GetType().Name);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails Create(int status, string title, string? detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static string StatusTitle(int status) => status switch
    {
        StatusCodes.Status413PayloadTooLarge => "Payload too large",
        StatusCodes.Status415UnsupportedMediaType => "Unsupported media type",
        _ => "Bad request",
    };

    private static HttpValidationProblemDetails CreateValidation(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray(), StringComparer.Ordinal);
        return new HttpValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
        };
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception")]
    private static partial void LogServerError(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request failed with status {Status} ({ExceptionType})")]
    private static partial void LogClientError(ILogger logger, int status, string exceptionType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Request aborted by the client")]
    private static partial void LogAborted(ILogger logger);
}
