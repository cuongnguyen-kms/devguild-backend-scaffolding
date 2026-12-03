using Acme.Orders.Api.Errors;
using Acme.Orders.Application.Common;
using Acme.Orders.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Acme.Orders.IntegrationTests.Pipeline;

public sealed class ErrorHandlerTests
{
    [Fact]
    public async Task Unexpected_exception_returns_500_with_a_generic_body_and_logs_one_error_outside_development()
    {
        var logger = new CapturingLogger<GlobalExceptionHandler>();
        var service = new CapturingProblemDetailsService();
        var handler = new GlobalExceptionHandler(service, new FakeEnvironment("Production"), logger);
        var context = new DefaultHttpContext();

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("secret SQL: select * from users"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("An unexpected error occurred.", service.Written!.ProblemDetails.Detail);
        Assert.Null(service.Written.Exception);
        Assert.Single(logger.Entries, e => e.Level == LogLevel.Error);
    }

    [Theory]
    [InlineData(typeof(NotFoundException), 404)]
    [InlineData(typeof(ConflictException), 409)]
    [InlineData(typeof(PreconditionFailedException), 412)]
    [InlineData(typeof(ExternalServiceException), 502)]
    public async Task Application_exceptions_map_to_their_status_code(Type exceptionType, int expectedStatus)
    {
        var service = new CapturingProblemDetailsService();
        var handler = new GlobalExceptionHandler(service, new FakeEnvironment("Production"), new CapturingLogger<GlobalExceptionHandler>());
        var context = new DefaultHttpContext();

        await handler.TryHandleAsync(context, (Exception)Activator.CreateInstance(exceptionType, "x")!, CancellationToken.None);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
    }

    [Fact]
    public async Task Request_aborted_by_the_client_writes_no_body()
    {
        var service = new CapturingProblemDetailsService();
        var handler = new GlobalExceptionHandler(service, new FakeEnvironment("Production"), new CapturingLogger<GlobalExceptionHandler>());
        using var cancellation = new CancellationTokenSource();
        var context = new DefaultHttpContext { RequestAborted = cancellation.Token };
        await cancellation.CancelAsync();

        var handled = await handler.TryHandleAsync(context, new OperationCanceledException(), CancellationToken.None);

        Assert.True(handled);
        Assert.Null(service.Written);
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetailsContext? Written { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            Written = context;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            Written = context;
            return ValueTask.FromResult(true);
        }
    }

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "test";

        public string ContentRootPath { get; set; } = ".";

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
