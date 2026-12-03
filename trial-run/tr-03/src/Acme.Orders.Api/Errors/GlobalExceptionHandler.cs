using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Errors;

internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogAborted(logger);
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var (status, title, detail, errors) = Map(exception);

        if (status >= 500)
        {
            LogServerError(logger, exception, httpContext.Items[Middleware.CorrelationMiddleware.Header] as string);
        }
        else
        {
            LogClientError(logger, status, exception.GetType().Name, httpContext.Items[Middleware.CorrelationMiddleware.Header] as string);
        }

        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static (int Status, string Title, string? Detail, IDictionary<string, string[]>? Errors) Map(Exception exception) =>
        exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, "Not found", e.Message, null),
            ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.Message, null),
            PreconditionFailedException e => (StatusCodes.Status412PreconditionFailed, "Precondition failed", e.Message, null),
            ExternalServiceException => (StatusCodes.Status502BadGateway, "Bad gateway", "An external service failed.", null),
            DomainException e => (StatusCodes.Status400BadRequest, "Business rule violated", e.Message, null),
            ValidationException e => (StatusCodes.Status400BadRequest, "Validation failed", null, GroupErrors(e)),
            BadHttpRequestException e => (e.StatusCode, e.StatusCode == 413 ? "Payload too large" : "Bad request", e.Message, null),
            _ => (StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred.", null),
        };

    private static Dictionary<string, string[]> GroupErrors(ValidationException exception) =>
        exception.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception (correlation {CorrelationId})")]
    private static partial void LogServerError(ILogger logger, Exception exception, string? correlationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request failed with {Status} ({ExceptionType}, correlation {CorrelationId})")]
    private static partial void LogClientError(ILogger logger, int status, string exceptionType, string? correlationId);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Request was aborted by the client")]
    private static partial void LogAborted(ILogger logger);
}
