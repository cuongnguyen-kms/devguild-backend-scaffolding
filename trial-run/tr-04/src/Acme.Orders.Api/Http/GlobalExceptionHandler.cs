using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Http;

internal sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogClientDisconnected(logger);
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var problem = Map(exception);
        LogException(exception, problem.Status ?? StatusCodes.Status500InternalServerError);
        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = environment.IsDevelopment() ? exception : null,
        });
    }

    private static ProblemDetails Map(Exception exception) => exception switch
    {
        NotFoundException e => Create(StatusCodes.Status404NotFound, "Not found", e.Message),
        ConflictException => Create(StatusCodes.Status409Conflict, "Conflict", "The request conflicts with the current state."),
        PreconditionFailedException => Create(StatusCodes.Status412PreconditionFailed, "Precondition failed", "The If-Match value does not match the current version."),
        ExternalServiceException => Create(StatusCodes.Status502BadGateway, "Bad gateway", "An external service failed."),
        DomainException e => Create(StatusCodes.Status400BadRequest, "Business rule violated", e.Message),
        ValidationException e => CreateValidation(e),
        BadHttpRequestException e => Create(e.StatusCode, e.StatusCode == StatusCodes.Status413PayloadTooLarge ? "Payload too large" : "Bad request", "The request was rejected."),
        _ => Create(StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred."),
    };

    private static ProblemDetails Create(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static ProblemDetails CreateValidation(ValidationException exception)
    {
        var problem = Create(StatusCodes.Status400BadRequest, "Validation failed", "One or more validation errors occurred.");
        problem.Extensions["errors"] = exception.Errors
            .GroupBy(e => char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName[1..])
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return problem;
    }

    private void LogException(Exception exception, int status)
    {
        if (status >= StatusCodes.Status500InternalServerError)
        {
            LogServerError(logger, exception, status);
        }
        else
        {
            LogClientError(logger, status, exception.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Request failed with status {Status}")]
    private static partial void LogServerError(ILogger logger, Exception exception, int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request rejected with status {Status} ({ExceptionType})")]
    private static partial void LogClientError(ILogger logger, int status, string exceptionType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Client disconnected before the response completed")]
    private static partial void LogClientDisconnected(ILogger logger);
}
