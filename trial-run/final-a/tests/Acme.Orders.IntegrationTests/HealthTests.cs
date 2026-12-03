using System.Net;
using System.Text.Json;
using Acme.Orders.Api.Health;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Acme.Orders.IntegrationTests;

public class HealthTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly Uri LivenessUrl = new("/health/live", UriKind.Relative);
    private static readonly Uri ReadinessUrl = new("/health/ready", UriKind.Relative);

    [Fact]
    public async Task Liveness_returns_200_whatever_the_state_of_the_database()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(LivenessUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Readiness_returns_503_when_the_database_is_down()
    {
        using var down = new ApiFactory();
        using var client = down.CreateClient();

        using var readiness = await client.GetAsync(ReadinessUrl);
        using var liveness = await client.GetAsync(LivenessUrl);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, readiness.StatusCode);
        Assert.Equal(HttpStatusCode.OK, liveness.StatusCode);
        using var json = await JsonDocument.ParseAsync(await readiness.Content.ReadAsStreamAsync());
        Assert.Equal("Unhealthy", json.RootElement.GetProperty("status").GetString());
    }

    [DockerFact]
    public async Task Readiness_returns_200_when_the_database_is_up()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(ReadinessUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.31.255.255", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("192.168.1.1", true)]
    [InlineData("8.8.8.8", false)]
    [InlineData("::1", true)]
    [InlineData("::ffff:10.0.0.1", true)]
    [InlineData("::ffff:8.8.8.8", false)]
    public void IsInternal_recognizes_loopback_and_private_addresses(string address, bool expected)
    {
        Assert.Equal(expected, ReadinessWriter.IsInternal(IPAddress.Parse(address)));
    }

    [Fact]
    public void IsInternal_treats_a_missing_address_as_internal()
    {
        Assert.True(ReadinessWriter.IsInternal(null));
    }

    [Theory]
    [InlineData("10.0.0.5", true)]
    [InlineData("8.8.8.8", false)]
    public async Task Readiness_details_are_written_only_for_internal_callers(string address, bool detailed)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(address);
        await using var body = new MemoryStream();
        context.Response.Body = body;
        var report = new HealthReport(
            new Dictionary<string, HealthReportEntry>
            {
                ["database"] = new(HealthStatus.Healthy, "ok", TimeSpan.Zero, null, null),
            },
            TimeSpan.Zero);

        await ReadinessWriter.WriteReadinessAsync(context, report);

        body.Position = 0;
        using var json = await JsonDocument.ParseAsync(body);
        Assert.Equal("Healthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal(detailed, json.RootElement.TryGetProperty("checks", out _));
    }
}
