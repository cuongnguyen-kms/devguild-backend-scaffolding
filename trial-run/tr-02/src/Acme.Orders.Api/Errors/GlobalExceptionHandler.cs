using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Errors;

public sealed partial class GlobalExceptionHandler(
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
            LogAborted(logger);
            return true;
        }

        var problem = Map(exception);
        problem.Status ??= StatusCodes.Status500InternalServerError;
        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            LogServerError(logger, exception);
        }
        else
        {
            LogClientError(logger, problem.Status.Value, exception.GetType().Name);
        }

        if (environment.IsDevelopment() && problem.Status == StatusCodes.Status500InternalServerError)
        {
            problem.Detail = exception.Message;
        }

        httpContext.Response.StatusCode = problem.Status.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = environment.IsDevelopment() ? exception : null,
        });
    }

    private static ProblemDetails Map(Exception exception) => exception switch
    {
        NotFoundException => Problem(StatusCodes.Status404NotFound, "Not found"),
        ConflictException => Problem(StatusCodes.Status409Conflict, "Conflict"),
        PreconditionFailedException => Problem(StatusCodes.Status412PreconditionFailed, "Precondition failed"),
        ExternalServiceException => Problem(StatusCodes.Status502BadGateway, "Bad gateway"),
        DomainException domain => Problem(StatusCodes.Status400BadRequest, "Business rule violated", domain.Message),
        ValidationException validation => new ValidationProblemDetails(ToErrors(validation))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
        },
        BadHttpRequestException bad => Problem(bad.StatusCode, bad.StatusCode switch
        {
            StatusCodes.Status413PayloadTooLarge => "Payload too large",
            StatusCodes.Status415UnsupportedMediaType => "Unsupported media type",
            _ => "Bad request",
        }),
        _ => Problem(StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred."),
    };

    private static ProblemDetails Problem(int status, string title, string? detail = null) =>
        new() { Status = status, Title = title, Detail = detail };

    private static Dictionary<string, string[]> ToErrors(ValidationException exception) =>
        exception.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled error while processing the request")]
    private static partial void LogServerError(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request failed with status {Status} ({ExceptionType})")]
    private static partial void LogClientError(ILogger logger, int status, string exceptionType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "The client closed the request")]
    private static partial void LogAborted(ILogger logger);
}
