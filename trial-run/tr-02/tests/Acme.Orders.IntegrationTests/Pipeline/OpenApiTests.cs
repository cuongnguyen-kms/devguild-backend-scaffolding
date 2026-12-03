using System.Net;
using System.Text.Json;
using Acme.Orders.IntegrationTests.Infrastructure;

namespace Acme.Orders.IntegrationTests.Pipeline;

public sealed class OpenApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly string[] Verbs = ["get", "post", "put", "patch", "delete", "create", "update", "list", "find"];

    [Fact]
    public async Task Document_lists_every_sample_endpoint_declares_bearer_and_holds_no_entity_schema()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.ReadJsonAsync();
        var paths = document.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/products", out var collection), "collection path is missing");
        Assert.True(collection.TryGetProperty("get", out _));
        Assert.True(collection.TryGetProperty("post", out _));
        Assert.True(paths.TryGetProperty("/api/v1/products/{id}", out var item), "item path is missing");
        Assert.True(item.TryGetProperty("get", out _));
        Assert.True(item.TryGetProperty("put", out _));
        Assert.True(item.TryGetProperty("delete", out _));

        Assert.True(document.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
        var schemas = document.GetProperty("components").GetProperty("schemas");
        Assert.False(schemas.TryGetProperty("Product", out _), "the Product entity must not appear in the schemas");
        Assert.True(schemas.TryGetProperty("ProductResponse", out _));
    }

    [Fact]
    public async Task Paths_hold_plural_kebab_case_nouns_and_no_verbs()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        var document = await response.ReadJsonAsync();

        foreach (var path in document.GetProperty("paths").EnumerateObject())
        {
            var segments = path.Name.Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Where(s => !s.StartsWith('{') && s != "api" && s != "v1");
            foreach (var segment in segments)
            {
                Assert.Equal(segment, segment.ToLowerInvariant());
                Assert.DoesNotContain(segment, Verbs);
                Assert.EndsWith("s", segment, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public async Task Documentation_page_is_served_with_the_version_selector_entry()
    {
        var client = factory.CreateClient();

        var page = await client.GetAsync(new Uri("/swagger/index.html", UriKind.Relative));
        var script = await client.GetAsync(new Uri("/swagger/index.js", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Contains("/openapi/v1.json", await script.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Document_json_parses()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        using var parsed = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(JsonValueKind.Object, parsed.RootElement.ValueKind);
    }
}
