using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Acme.Orders.IntegrationTests;

public class PipelineTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Uri LivenessUrl = new("/health/live", UriKind.Relative);

    [Fact]
    public async Task Response_carries_the_correlation_id_sent_by_the_caller()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, LivenessUrl);
        request.Headers.Add("X-Correlation-ID", "corr-123");

        using var response = await client.SendAsync(request);

        Assert.Equal("corr-123", Assert.Single(response.Headers.GetValues("X-Correlation-ID")));
    }

    [Fact]
    public async Task Response_carries_a_generated_correlation_id_when_the_caller_sends_none()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(LivenessUrl);

        Assert.False(string.IsNullOrWhiteSpace(Assert.Single(response.Headers.GetValues("X-Correlation-ID"))));
    }

    [Fact]
    public async Task Unknown_route_with_a_token_returns_404_in_the_error_format()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Unknown_route_without_a_token_returns_401_in_the_error_format()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Wrong_method_returns_405_with_an_allow_header_in_the_error_format()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri("/dev/token", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.MethodNotAllowed);
        Assert.Contains("POST", response.Content.Headers.Allow.Concat(response.Headers.TryGetValues("Allow", out var allow) ? allow : []));
    }

    [Fact]
    public async Task Unsupported_media_type_returns_415_in_the_error_format()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();
        using var content = new StringContent("subject=x", new MediaTypeHeaderValue("text/plain"));

        using var response = await client.PostAsync(new Uri("/dev/token", UriKind.Relative), content);

        await AssertProblemAsync(response, HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task Oversized_body_returns_413_in_the_error_format()
    {
        using var client = factory.CreateClient();
        using var content = new ByteArrayContent(new byte[1_048_577]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        using var response = await client.PostAsync(new Uri("/dev/token", UriKind.Relative), content);

        await AssertProblemAsync(response, HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Responses_carry_the_nosniff_header_and_authenticated_responses_are_not_cached()
    {
        using var anonymous = factory.CreateClient();
        using var anonymousResponse = await anonymous.GetAsync(LivenessUrl);
        using var authenticated = await factory.CreateAuthenticatedClientAsync();
        using var authenticatedResponse = await authenticated.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));

        Assert.Equal("nosniff", Assert.Single(anonymousResponse.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("nosniff", Assert.Single(authenticatedResponse.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-store", authenticatedResponse.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Request_from_an_unlisted_origin_gets_no_cors_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, LivenessUrl);
        request.Headers.Add("Origin", "https://evil.example");

        using var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Request_from_a_listed_origin_gets_cors_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, LivenessUrl);
        request.Headers.Add("Origin", "http://localhost:3000");

        using var response = await client.SendAsync(request);

        Assert.Equal("http://localhost:3000", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Request_over_the_rate_limit_returns_429_with_retry_after_in_the_error_format()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimit:Permits", "3"));
        using var client = limited.CreateClient();
        var statuses = new List<HttpStatusCode>();
        HttpResponseMessage? last = null;

        for (var i = 0; i < 4; i++)
        {
            last?.Dispose();
            last = await client.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));
            statuses.Add(last.StatusCode);
        }

        using (last)
        {
            Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
            Assert.True(last!.Headers.Contains("Retry-After"));
            await AssertProblemAsync(last, HttpStatusCode.TooManyRequests);
        }
    }

    [Fact]
    public async Task Health_endpoints_are_never_rate_limited()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimit:Permits", "3"));
        using var client = limited.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            using var response = await client.GetAsync(LivenessUrl);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Outside_development_http_redirects_to_https_and_https_responses_carry_hsts()
    {
        using var staging = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Staging");
            b.UseSetting("Authentication:Authority", "https://issuer.example/");
            b.UseSetting("https_port", "443");
        });
        using var http = staging.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://api.example.com"),
        });
        using var https = staging.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://api.example.com"),
        });

        using var redirect = await http.GetAsync(LivenessUrl);
        using var secure = await https.GetAsync(LivenessUrl);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, redirect.StatusCode);
        Assert.Equal("https://api.example.com/health/live", redirect.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.OK, secure.StatusCode);
        Assert.True(secure.Headers.Contains("Strict-Transport-Security"));
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal((int)status, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("correlationId").GetString()));
    }
}
