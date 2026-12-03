using System.Net;
using Acme.Orders.Application.Common;
using Acme.Orders.Infrastructure.ExternalReference;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests;

public class ExternalReferenceClientTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Client_returns_the_body_when_the_server_answers_200()
    {
        using var host = WithServer((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ABC") }));
        await using var scope = host.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>().GetReferenceAsync("x1", CancellationToken.None);

        Assert.Equal("ABC", result);
    }

    [Fact]
    public async Task Client_returns_null_when_the_server_answers_404()
    {
        using var host = WithServer((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        await using var scope = host.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>().GetReferenceAsync("x1", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Client_maps_a_server_error_to_an_application_error()
    {
        using var host = WithServer((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        await using var scope = host.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>();

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferenceAsync("x1", CancellationToken.None));
    }

    [Fact]
    public async Task Client_maps_a_timeout_to_an_application_error()
    {
        using var host = WithServer(async (_, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        await using var scope = host.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>();

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferenceAsync("x1", CancellationToken.None));
    }

    [Fact]
    public async Task Handler_forwards_the_correlation_id_on_outbound_calls()
    {
        var capture = new CaptureHandler();
        using var handler = new CorrelationForwardingHandler(new FixedCorrelation("corr-out-1")) { InnerHandler = capture };
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("https://reference.example.com/references/x"));

        using var response = await invoker.SendAsync(request, CancellationToken.None);

        Assert.Equal("corr-out-1", Assert.Single(capture.Request!.Headers.GetValues("X-Correlation-ID")));
    }

    [Fact]
    public async Task Fake_client_can_replace_the_real_one_in_tests()
    {
        var fake = new FakeExternalReferenceClient();
        fake.Add("x1", "from the fake");
        using var host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IExternalReferenceClient>(fake)));
        await using var scope = host.Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>().GetReferenceAsync("x1", CancellationToken.None);

        Assert.Equal("from the fake", result);
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> WithServer(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) =>
        factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("ExternalReference:TimeoutSeconds", "1");
            b.ConfigureTestServices(s => s
                .AddHttpClient<IExternalReferenceClient, ExternalReferenceClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(responder)));
        });

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            responder(request, cancellationToken);
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private sealed class FixedCorrelation(string id) : ICorrelationContext
    {
        public string? CorrelationId => id;
    }
}
