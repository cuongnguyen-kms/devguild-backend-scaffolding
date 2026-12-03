using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Acme.Orders.IntegrationTests.Support;

namespace Acme.Orders.IntegrationTests;

public partial class OpenApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Document_lists_the_five_sample_operations_and_the_bearer_scheme()
    {
        using var document = await GetDocumentAsync();

        var paths = document.RootElement.GetProperty("paths");
        var list = paths.GetProperty("/api/v1/products");
        var item = paths.GetProperty("/api/v1/products/{id}");
        Assert.True(list.TryGetProperty("get", out _));
        Assert.True(list.TryGetProperty("post", out _));
        Assert.True(item.TryGetProperty("get", out _));
        Assert.True(item.TryGetProperty("put", out _));
        Assert.True(item.TryGetProperty("delete", out _));
        Assert.True(document.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }

    [Fact]
    public async Task Document_declares_the_error_responses_with_problem_details()
    {
        using var document = await GetDocumentAsync();

        var responses = document.RootElement.GetProperty("paths").GetProperty("/api/v1/products/{id}").GetProperty("get").GetProperty("responses");
        Assert.True(responses.TryGetProperty("404", out _));
        Assert.True(responses.TryGetProperty("401", out _));
    }

    [Fact]
    public async Task Document_holds_no_entity_schema()
    {
        using var document = await GetDocumentAsync();

        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(p => p.Name).ToList();
        Assert.DoesNotContain("Product", schemas);
        Assert.Contains("ProductResponse", schemas);
    }

    [Fact]
    public async Task Document_paths_hold_plural_kebab_case_nouns_and_no_verbs()
    {
        using var document = await GetDocumentAsync();

        foreach (var path in document.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name))
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            Assert.All(segments, s => Assert.Matches(SegmentPattern(), s));
            Assert.DoesNotContain(segments, s => Regex.IsMatch(s, "^(get|create|update|delete|list)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)));
        }
    }

    [Fact]
    public async Task Swagger_ui_is_served_with_the_document_of_each_version()
    {
        using var client = factory.CreateClient();

        using var page = await client.GetAsync(new Uri("/swagger/index.html", UriKind.Relative));
        using var script = await client.GetAsync(new Uri("/swagger/index.js", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Contains("/openapi/v1.json", await script.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Documentation_is_not_served_when_it_is_switched_off()
    {
        using var disabled = factory.WithWebHostBuilder(b => b.UseSetting("Documentation:Enabled", "false"));
        using var client = disabled.CreateClient();

        using var document = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        using var page = await client.GetAsync(new Uri("/swagger/index.html", UriKind.Relative));

        Assert.NotEqual(HttpStatusCode.OK, document.StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, page.StatusCode);
    }

    [GeneratedRegex("^([a-z0-9]+(-[a-z0-9]+)*|\\{[a-zA-Z]+\\})$", RegexOptions.None, 1000)]
    private static partial Regex SegmentPattern();

    private async Task<JsonDocument> GetDocumentAsync()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        response.EnsureSuccessStatusCode();
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
    }
}
