using System.Net;
using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.Integrations;

namespace Acme.Orders.IntegrationTests.Integrations;

/// <summary>INT-03: a fake server (a message handler) covers success, error and timeout of the sample client.</summary>
public sealed class ExternalReferenceClientTests
{
    private static readonly Uri BaseAddress = new("https://reference.example.com/");

    [Fact]
    public async Task Returns_the_body_when_the_server_answers_200()
    {
        var client = Create(new FakeServer(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ready") }));

        Assert.Equal("ready", await client.GetStatusAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Maps_a_server_error_to_an_external_service_exception()
    {
        var client = Create(new FakeServer(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetStatusAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Maps_a_timeout_to_an_external_service_exception()
    {
        var client = Create(new FakeServer(_ => throw new TaskCanceledException("timeout")));

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetStatusAsync(CancellationToken.None));
    }

    private static ExternalReferenceClient Create(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = BaseAddress });

    private sealed class FakeServer(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
