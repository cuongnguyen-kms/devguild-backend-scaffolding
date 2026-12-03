using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Http;

public sealed partial class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogAborted(logger);
            return true;
        }

        var problem = Map(exception);
        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            LogServerError(logger, exception, problem.Status ?? 0);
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

    private static ProblemDetails Map(Exception exception) => exception switch
    {
        NotFoundException => Create(StatusCodes.Status404NotFound, "Not found", exception.Message),
        ConflictException => Create(StatusCodes.Status409Conflict, "Conflict", exception.Message),
        PreconditionFailedException => Create(StatusCodes.Status412PreconditionFailed, "Precondition failed", exception.Message),
        ExternalServiceException => Create(StatusCodes.Status502BadGateway, "Bad gateway", "An external service failed."),
        DomainException => Create(StatusCodes.Status400BadRequest, "Business rule violated", exception.Message),
        ValidationException validation => CreateValidation(validation),
        BadHttpRequestException bad => Create(bad.StatusCode, TitleFor(bad.StatusCode), bad.Message),
        _ => Create(StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred."),
    };

    private static string TitleFor(int status) => status switch
    {
        StatusCodes.Status413PayloadTooLarge => "Payload too large",
        StatusCodes.Status415UnsupportedMediaType => "Unsupported media type",
        _ => "Bad request",
    };

    private static ProblemDetails Create(int status, string title, string detail) => new()
    {
        Status = status,
        Title = title,
        Detail = detail,
    };

    private static ProblemDetails CreateValidation(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        var problem = Create(StatusCodes.Status400BadRequest, "Validation failed", "One or more validation errors occurred.");
        problem.Extensions["errors"] = errors;
        return problem;
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];

    [LoggerMessage(Level = LogLevel.Error, Message = "Request failed with status {Status}")]
    private static partial void LogServerError(ILogger logger, Exception exception, int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request rejected with status {Status} ({ExceptionType})")]
    private static partial void LogClientError(ILogger logger, int status, string exceptionType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Request aborted by the client")]
    private static partial void LogAborted(ILogger logger);
}
