using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.ExternalReference;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;

namespace Acme.Orders.IntegrationTests;

public sealed class FastWorkerApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.ConfigureWebHost(builder);
        builder.UseSetting("Worker:IntervalSeconds", "1");
    }
}

public sealed class WorkerTests(FastWorkerApiFactory factory) : IClassFixture<FastWorkerApiFactory>
{
    [Fact]
    public async Task Worker_runs_the_sample_job_and_logs_a_run()
    {
        using var client = factory.CreateClient();

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline
            && !factory.Sink.Events.Any(e => e.MessageTemplate.Text == "Sample background job ran"))
        {
            await Task.Delay(200);
        }

        Assert.Contains(factory.Sink.Events, e => e.MessageTemplate.Text == "Sample background job ran");
    }
}

public sealed class ExternalReferenceClientTests
{
    private static readonly Uri BaseAddress = new("https://reference.example.invalid/");

    [Fact]
    public async Task GetReferenceAsync_returns_the_body_on_success()
    {
        using var handler = new StubHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent("ref-1") });
        using var http = new HttpClient(handler) { BaseAddress = BaseAddress };
        var client = new ExternalReferenceClient(http);

        var result = await client.GetReferenceAsync("A1", CancellationToken.None);

        Assert.Equal("ref-1", result);
    }

    [Fact]
    public async Task GetReferenceAsync_maps_a_provider_error_to_an_application_error()
    {
        using var handler = new StubHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError));
        using var http = new HttpClient(handler) { BaseAddress = BaseAddress };
        var client = new ExternalReferenceClient(http);

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferenceAsync("A1", CancellationToken.None));
    }

    [Fact]
    public async Task GetReferenceAsync_maps_a_timeout_to_an_application_error()
    {
        using var handler = new StubHandler(_ => throw new TaskCanceledException("timeout"));
        using var http = new HttpClient(handler) { BaseAddress = BaseAddress };
        var client = new ExternalReferenceClient(http);

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferenceAsync("A1", CancellationToken.None));
    }

    [Fact]
    public async Task Correlation_id_is_forwarded_on_outbound_calls()
    {
        HttpRequestMessage? seen = null;
        using var stub = new StubHandler(request =>
        {
            seen = request;
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent("ok") };
        });
        using var forwarding = new CorrelationForwardingHandler(new FixedCorrelation("corr-9")) { InnerHandler = stub };
        using var http = new HttpClient(forwarding) { BaseAddress = BaseAddress };

        await new ExternalReferenceClient(http).GetReferenceAsync("A1", CancellationToken.None);

        Assert.Equal("corr-9", seen!.Headers.GetValues("X-Correlation-ID").Single());
    }

    private sealed class FixedCorrelation(string id) : ICorrelationContext
    {
        public string? CorrelationId => id;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
