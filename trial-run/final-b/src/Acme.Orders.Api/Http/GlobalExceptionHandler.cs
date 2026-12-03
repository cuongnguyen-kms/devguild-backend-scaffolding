using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Http;

internal sealed partial class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            RequestAborted(logger);
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var problem = Map(exception);
        var status = problem.Status ?? StatusCodes.Status500InternalServerError;
        if (status >= StatusCodes.Status500InternalServerError)
        {
            ServerError(logger, exception, status);
        }
        else
        {
            ClientError(logger, status, exception.GetType().Name);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
        });
    }

    private static ProblemDetails Map(Exception exception) => exception switch
    {
        NotFoundException => Problem(StatusCodes.Status404NotFound, "Not found", exception.Message),
        ConflictException => Problem(StatusCodes.Status409Conflict, "Conflict", exception.Message),
        PreconditionFailedException => Problem(StatusCodes.Status412PreconditionFailed, "Precondition failed", exception.Message),
        ExternalServiceException => Problem(StatusCodes.Status502BadGateway, "Bad gateway", "An external system failed."),
        DomainException => Problem(StatusCodes.Status400BadRequest, "Business rule violated", exception.Message),
        ValidationException validation => ValidationProblem(validation),
        BadHttpRequestException bad => Problem(bad.StatusCode, TitleFor(bad.StatusCode), bad.Message),
        _ => Problem(StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred."),
    };

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static ProblemDetails ValidationProblem(ValidationException exception)
    {
        var problem = Problem(StatusCodes.Status400BadRequest, "Validation failed", "One or more fields are not valid.");
        problem.Extensions["errors"] = exception.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return problem;
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];

    private static string TitleFor(int status) => status switch
    {
        StatusCodes.Status413PayloadTooLarge => "Payload too large",
        StatusCodes.Status415UnsupportedMediaType => "Unsupported media type",
        _ => "Bad request",
    };

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception, responding with status {Status}")]
    private static partial void ServerError(ILogger logger, Exception exception, int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request failed with status {Status} ({ExceptionType})")]
    private static partial void ClientError(ILogger logger, int status, string exceptionType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "The client aborted the request")]
    private static partial void RequestAborted(ILogger logger);
}
