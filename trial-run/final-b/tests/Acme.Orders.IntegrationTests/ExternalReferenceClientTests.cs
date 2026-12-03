using System.Net;
using System.Text;
using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure;
using Acme.Orders.Infrastructure.ExternalReference;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests;

public sealed class ExternalReferenceClientTests
{
    private static ServiceProvider BuildProvider(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler, string timeoutSeconds = "1")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "PostgreSQL",
                ["Database:ConnectionString"] = "Host=127.0.0.1;Port=1;Database=none;Username=app;Password=<change-me>",
                ["Database:CommandTimeoutSeconds"] = "5",
                ["Worker:IntervalSeconds"] = "3600",
                ["Worker:MaxRetries"] = "1",
                ["ExternalReference:BaseUrl"] = "https://reference.test/",
                ["ExternalReference:TimeoutSeconds"] = timeoutSeconds,
                ["ExternalReference:RetryCount"] = "1",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<ICorrelationContext>(new FixedCorrelation("c-42"));
        services.AddScoped<ICurrentUser>(_ => new FixedUser());
        services.AddInfrastructure(configuration);
        services.AddHttpClient<IExternalReferenceClient, ExternalReferenceClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new FakeServer(handler));
        return services.BuildServiceProvider();
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task Success_returns_the_name_and_forwards_the_correlation_id()
    {
        string? seenCorrelation = null;
        await using var provider = BuildProvider((request, _) =>
        {
            seenCorrelation = request.Headers.GetValues(ICorrelationContext.HeaderName).Single();
            return Task.FromResult(Json(HttpStatusCode.OK, "{\"name\":\"Acme\"}"));
        });

        var name = await provider.GetRequiredService<IExternalReferenceClient>().GetReferenceNameAsync("abc", CancellationToken.None);

        Assert.Equal("Acme", name);
        Assert.Equal("c-42", seenCorrelation);
    }

    [Fact]
    public async Task Provider_error_is_mapped_to_an_external_service_exception()
    {
        await using var provider = BuildProvider((_, _) => Task.FromResult(Json(HttpStatusCode.NotFound, "{}")));

        await Assert.ThrowsAsync<ExternalServiceException>(() =>
            provider.GetRequiredService<IExternalReferenceClient>().GetReferenceNameAsync("abc", CancellationToken.None));
    }

    [Fact]
    public async Task Server_error_is_retried_once_and_then_mapped()
    {
        var calls = 0;
        await using var provider = BuildProvider((_, _) =>
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(Json(HttpStatusCode.InternalServerError, "{}"));
        });

        await Assert.ThrowsAsync<ExternalServiceException>(() =>
            provider.GetRequiredService<IExternalReferenceClient>().GetReferenceNameAsync("abc", CancellationToken.None));

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Slow_server_times_out_and_is_mapped()
    {
        await using var provider = BuildProvider(async (_, token) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), token);
            return Json(HttpStatusCode.OK, "{\"name\":\"late\"}");
        });

        await Assert.ThrowsAsync<ExternalServiceException>(() =>
            provider.GetRequiredService<IExternalReferenceClient>().GetReferenceNameAsync("abc", CancellationToken.None));
    }

    private sealed class FakeServer(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handler(request, cancellationToken);
    }

    private sealed class FixedCorrelation(string id) : ICorrelationContext
    {
        public string? CorrelationId => id;
    }

    private sealed class FixedUser : ICurrentUser
    {
        public string Id => "system";
    }
}
