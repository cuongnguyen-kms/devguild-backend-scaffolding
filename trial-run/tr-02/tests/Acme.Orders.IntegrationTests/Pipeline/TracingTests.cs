using System.Collections.Concurrent;
using System.Diagnostics;
using Acme.Orders.IntegrationTests.Infrastructure;
using Acme.Orders.IntegrationTests.Security;

namespace Acme.Orders.IntegrationTests.Pipeline;

/// <summary>OBS-05: one request shows a trace with an HTTP span (always) and a database span (needs the database).</summary>
public sealed class TracingTests
{
    [Fact]
    public async Task Request_produces_an_incoming_http_span()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var started = new ConcurrentBag<string>();
        using var listener = Listen(activity => started.Add(activity.OperationName));

        await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Contains(started, name => name.Contains("HttpRequestIn", StringComparison.Ordinal));
    }

    [DockerFact]
    public async Task Request_that_reads_the_database_produces_a_database_span()
    {
        await using var factory = new PostgresApiFactory();
        await factory.InitializeAsync();
        try
        {
            var client = await factory.AuthenticatedClientAsync("trace-user", PermissionNames.Read);
            var sources = new ConcurrentBag<string>();
            using var listener = Listen(activity => sources.Add(activity.Source.Name));

            await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

            Assert.Contains(sources, name => name.Contains("EntityFrameworkCore", StringComparison.Ordinal));
        }
        finally
        {
            await factory.DisposeAsync();
        }
    }

    private static ActivityListener Listen(Action<Activity> onStart)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStarted = onStart,
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }
}
