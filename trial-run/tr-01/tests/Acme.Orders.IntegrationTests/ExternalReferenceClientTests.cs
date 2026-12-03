using System.Net;
using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Integrations;
using NSubstitute;

namespace Acme.Orders.IntegrationTests;

/// <summary>Tests of the sample external integration (INT-03) against a fake server (a stub HTTP handler).</summary>
public sealed class ExternalReferenceClientTests
{
    [Fact]
    public async Task Returns_the_price_when_the_external_system_answers()
    {
        using var client = Client(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"price\":4.5}", System.Text.Encoding.UTF8, "application/json") });

        Assert.Equal(4.5m, await client.GetReferencePriceAsync("SKU-1", CancellationToken.None));
    }

    [Fact]
    public async Task Returns_null_when_the_sku_is_unknown()
    {
        using var client = Client(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        Assert.Null(await client.GetReferencePriceAsync("SKU-1", CancellationToken.None));
    }

    [Fact]
    public async Task Maps_a_server_error_to_an_application_error()
    {
        using var client = Client(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferencePriceAsync("SKU-1", CancellationToken.None));
    }

    [Fact]
    public async Task Maps_a_timeout_to_an_application_error()
    {
        using var client = Client(_ => throw new TaskCanceledException("timeout"));

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferencePriceAsync("SKU-1", CancellationToken.None));
    }

    [Fact]
    public async Task Forwards_the_correlation_id_on_outbound_calls()
    {
        string? seen = null;
        var correlation = Substitute.For<ICorrelationContext>();
        correlation.CorrelationId.Returns("corr-42");
        var handler = new StubHandler(request =>
        {
            seen = request.Headers.TryGetValues("X-Correlation-ID", out var values) ? values.Single() : null;
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });
        using var http = new HttpClient(new CorrelationDelegatingHandler(correlation) { InnerHandler = handler })
        {
            BaseAddress = new Uri("https://reference.example.invalid/"),
        };
        var client = new TestableClient(http);

        await client.Inner.GetReferencePriceAsync("SKU-1", CancellationToken.None);

        Assert.Equal("corr-42", seen);
    }

    private static TestableClient Client(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("https://reference.example.invalid/") });

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class TestableClient : IDisposable
    {
        private readonly HttpClient _http;

        public TestableClient(HttpClient http)
        {
            _http = http;
            Inner = new ExternalReferenceClient(http);
        }

        public ExternalReferenceClient Inner { get; }

        public Task<decimal?> GetReferencePriceAsync(string sku, CancellationToken cancellationToken) =>
            Inner.GetReferencePriceAsync(sku, cancellationToken);

        public void Dispose() => _http.Dispose();
    }
}
