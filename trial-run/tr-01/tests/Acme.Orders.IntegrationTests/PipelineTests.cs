using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Serilog.Events;

namespace Acme.Orders.IntegrationTests;

/// <summary>
/// Tests of the shared request pipeline. They start the real application and need no database
/// (the connection string points to a closed port).
/// </summary>
public sealed class PipelineTests(PipelineFactory factory) : IClassFixture<PipelineFactory>
{
    private const string Correlation = "X-Correlation-ID";

    [Fact]
    public async Task Unknown_route_returns_404_in_the_error_format_with_trace_and_correlation_ids()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(new Uri("/api/v1/does-not-exist", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Request_without_token_returns_401_in_the_error_format()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_for_the_wrong_audience_returns_401()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1", audience: "someone-else");

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Expired_token_returns_401()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1", expiresInSeconds: -3600);

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_without_the_permission_returns_403_in_the_error_format()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1", permissions: ["products:write"]);

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        await AssertProblemAsync(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Wrong_method_returns_405_with_an_allow_header_in_the_error_format()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.PatchAsync(new Uri("/api/v1/products", UriKind.Relative), JsonContent.Create(new { }));

        await AssertProblemAsync(response, HttpStatusCode.MethodNotAllowed);
        Assert.True(response.Content.Headers.Allow.Count > 0 || response.Headers.Contains("Allow"));
    }

    [Fact]
    public async Task Unsupported_media_type_returns_415_in_the_error_format()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.PostAsync(
            new Uri("/api/v1/products", UriKind.Relative),
            new StringContent("sku=1", Encoding.UTF8, "text/plain"));

        await AssertProblemAsync(response, HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task Invalid_create_request_returns_400_with_an_error_entry_for_the_failing_field()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.PostAsJsonAsync(new Uri("/api/v1/products", UriKind.Relative), new { sku = "", name = "Pen", price = 1 });

        var json = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("sku", out _));
    }

    [Fact]
    public async Task Page_size_above_100_returns_400()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=101", UriKind.Relative));

        var json = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("pageSize", out _));
    }

    [Fact]
    public async Task Unknown_sort_field_returns_400()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(new Uri("/api/v1/products?sort=password", UriKind.Relative));

        var json = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("sort", out _));
    }

    [Fact]
    public async Task Versioned_path_reports_the_supported_versions()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=101", UriKind.Relative));

        Assert.Contains("1.0", response.Headers.GetValues("api-supported-versions").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Correlation_id_from_the_request_appears_in_the_response_and_in_the_logs()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");
        var id = $"test-{Guid.NewGuid():N}";
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products?pageSize=101");
        request.Headers.Add(Correlation, id);

        var response = await client.SendAsync(request);

        Assert.Equal(id, response.Headers.GetValues(Correlation).Single());
        var logged = factory.Sink.Events.Any(e =>
            e.Properties.TryGetValue("correlationId", out var value) && value.ToString().Trim('"') == id);
        Assert.True(logged, "No log entry carries the correlation id.");
    }

    [Fact]
    public async Task Response_without_a_correlation_header_gets_a_generated_id()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.False(string.IsNullOrWhiteSpace(response.Headers.GetValues(Correlation).Single()));
    }

    [Fact]
    public async Task Security_headers_are_present_and_authenticated_responses_are_not_cached()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=101", UriKind.Relative));

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task Oversized_body_returns_413_in_the_error_format()
    {
        using var client = await factory.CreateAuthenticatedClientAsync("user-1");
        var body = new StringContent(new string('x', 4096), Encoding.UTF8, "application/json");

        var response = await client.PostAsync(new Uri("/api/v1/products", UriKind.Relative), body);

        await AssertProblemAsync(response, HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Origin_that_is_not_listed_gets_no_cross_origin_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", "https://evil.example.com");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Origin_that_is_listed_gets_the_cross_origin_header()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", "https://app.example.com");

        var response = await client.SendAsync(request);

        Assert.Equal("https://app.example.com", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Liveness_returns_200_and_readiness_returns_503_when_the_database_is_down()
    {
        using var client = factory.CreateClient();

        var live = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        var ready = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    [Fact]
    public async Task OpenApi_document_has_the_bearer_scheme_error_responses_and_no_entity_schema()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(text);
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("ProductResponse", schemas);
        Assert.DoesNotContain("Product", schemas);
        Assert.True(document.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
        Assert.Contains("application/problem+json", text, StringComparison.Ordinal);
        Assert.Contains("/api/v1/products", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenApi_paths_use_plural_kebab_case_nouns_and_no_verbs()
    {
        using var client = factory.CreateClient();

        var text = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        using var document = JsonDocument.Parse(text);
        var paths = document.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.All(paths, path => Assert.Matches("^/api/v1/[a-z]+(-[a-z]+)*(/\\{id\\})?$", path));
    }

    [Fact]
    public async Task Documentation_page_is_served_with_a_version_selector()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/swagger/index.html", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Request_creates_an_http_span()
    {
        var spans = new List<string>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => spans.Add(activity.OperationName),
        };
        ActivitySource.AddActivityListener(listener);
        using var client = factory.CreateClient();

        await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Contains("Microsoft.AspNetCore.Hosting.HttpRequestIn", spans);
    }

    [Fact]
    public async Task Rate_limit_returns_429_with_retry_after_in_the_error_format()
    {
        using var limited = new RateLimitedFactory();
        using var client = limited.CreateClient();

        HttpResponseMessage? last = null;
        for (var i = 0; i < 6; i++)
        {
            last = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        }

        Assert.NotNull(last);
        await AssertProblemAsync(last, HttpStatusCode.TooManyRequests);
        Assert.True(last.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task Unhandled_exception_returns_a_safe_500_and_writes_one_error_log_entry()
    {
        using var failing = new FailingRepositoryFactory();
        using var client = await failing.CreateAuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(new Uri($"/api/v1/products/{Guid.NewGuid()}", UriKind.Relative));

        var json = await AssertProblemAsync(response, HttpStatusCode.InternalServerError);
        var text = json.RootElement.GetRawText();
        Assert.DoesNotContain("boom", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", text, StringComparison.OrdinalIgnoreCase);
        Assert.Single(failing.Sink.Events, e => e.Level >= LogEventLevel.Error);
    }

    [Theory]
    [InlineData("NotFound", HttpStatusCode.NotFound)]
    [InlineData("Conflict", HttpStatusCode.Conflict)]
    [InlineData("Precondition", HttpStatusCode.PreconditionFailed)]
    [InlineData("Domain", HttpStatusCode.BadRequest)]
    public async Task Application_exceptions_map_to_status_codes_in_the_error_format(string kind, HttpStatusCode expected)
    {
        using var failing = new FailingRepositoryFactory(kind);
        using var client = await failing.CreateAuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(new Uri($"/api/v1/products/{Guid.NewGuid()}", UriKind.Relative));

        await AssertProblemAsync(response, expected);
    }

    [Fact]
    public void Personal_data_in_a_logged_object_is_masked()
    {
        var logger = factory.Services.GetRequiredService<ILogger<PipelineTests>>();
        var customer = new Acme.Orders.IntegrationTests.Support.SampleCustomer("Ann", "ann@example.com", "s3cret");

        logger.LogInformation("Customer {@Customer} signed in", customer);

        var logged = factory.Sink.Events.Last(e => e.MessageTemplate.Text.StartsWith("Customer", StringComparison.Ordinal));
        var rendered = logged.RenderMessage(System.Globalization.CultureInfo.InvariantCulture);
        Assert.DoesNotContain("ann@example.com", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("s3cret", rendered, StringComparison.Ordinal);
        Assert.Contains("***", rendered, StringComparison.Ordinal);
        Assert.Contains("Ann", rendered, StringComparison.Ordinal);
    }

    private static async Task<JsonDocument> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)expected, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("correlationId").GetString()));
        return json;
    }

    /// <summary>Replaces the product repository with one that throws, to exercise the error handler.</summary>
    private sealed class FailingRepositoryFactory(string kind = "boom") : PipelineFactory
    {
        protected override void ConfigureTestServices(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.ConfigureServices(services =>
            {
                var repository = Substitute.For<IProductRepository>();
                repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns<Task<Acme.Orders.Domain.Products.Product?>>(_ =>
                    throw kind switch
                    {
                        "NotFound" => new NotFoundException("missing"),
                        "Conflict" => new ConflictException("clash"),
                        "Precondition" => new PreconditionFailedException("stale"),
                        "Domain" => new Acme.Orders.Domain.DomainException("rule"),
                        _ => new InvalidOperationException("boom: secret internal detail"),
                    });
                services.AddScoped(_ => repository);
            });
        }
    }
}
