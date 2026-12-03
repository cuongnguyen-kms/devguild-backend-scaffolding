using Acme.Orders.Application.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Acme.Orders.IntegrationTests.Support;

namespace Acme.Orders.IntegrationTests;

public sealed class ExternalReferenceClientTests : IAsyncLifetime
{
    private WebApplication? _server;
    private string _baseUrl = string.Empty;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        _server = builder.Build();
        _server.MapGet("/reference/ok", () => "reference-value");
        _server.MapGet("/reference/fail", () => Results.StatusCode(503));
        _server.MapGet("/reference/slow", async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(8));
            return "late";
        });
        await _server.StartAsync();
        _baseUrl = _server.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
    }

    public async Task DisposeAsync()
    {
        if (_server is not null)
        {
            await _server.DisposeAsync();
        }
    }

    private ApiFactory ClientFactory()
    {
        var factory = new ApiFactory();
        factory.ExtraSettings["ExternalReference:BaseUrl"] = _baseUrl;
        factory.ExtraSettings["ExternalReference:TimeoutSeconds"] = "1";
        factory.ExtraSettings["ExternalReference:RetryCount"] = "1";
        return factory;
    }

    [Fact]
    public async Task Success_returns_the_body()
    {
        await using var factory = ClientFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>();

        var value = await client.GetReferenceAsync("ok", CancellationToken.None);

        Assert.Equal("reference-value", value);
    }

    [Fact]
    public async Task Provider_error_is_mapped_to_an_application_error()
    {
        await using var factory = ClientFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>();

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferenceAsync("fail", CancellationToken.None));
    }

    [Fact]
    public async Task Timeout_is_mapped_to_an_application_error()
    {
        await using var factory = ClientFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IExternalReferenceClient>();

        await Assert.ThrowsAsync<ExternalServiceException>(() => client.GetReferenceAsync("slow", CancellationToken.None));
    }
}
