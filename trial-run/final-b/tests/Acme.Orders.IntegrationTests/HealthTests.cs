using System.Net;
using System.Text.Json;
using Acme.Orders.Api.Health;
using Acme.Orders.IntegrationTests.Support;

namespace Acme.Orders.IntegrationTests;

public sealed class HealthTests(ApiFactory factory, PostgresApiFactory postgres) : IClassFixture<ApiFactory>, IClassFixture<PostgresApiFactory>
{
    [Fact]
    public async Task Liveness_returns_200_without_a_token()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Readiness_returns_503_when_the_database_is_down_and_liveness_stays_200()
    {
        using var client = factory.CreateClient();

        var ready = await client.GetAsync("/health/ready");
        var live = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        using var body = JsonDocument.Parse(await ready.Content.ReadAsStringAsync());
        Assert.Equal("Unhealthy", body.RootElement.GetProperty("status").GetString());
    }

    [DockerFact]
    public async Task Readiness_returns_200_when_the_database_is_up()
    {
        using var client = postgres.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.16.5.5", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("192.168.1.20", true)]
    [InlineData("::ffff:192.168.1.20", true)]
    [InlineData("8.8.8.8", false)]
    [InlineData("2001:db8::1", false)]
    public void Only_loopback_and_private_addresses_are_internal(string address, bool expected)
    {
        Assert.Equal(expected, ReadinessWriter.IsInternal(IPAddress.Parse(address)));
    }

    [Fact]
    public void A_missing_address_is_internal()
    {
        Assert.True(ReadinessWriter.IsInternal(null));
    }
}
