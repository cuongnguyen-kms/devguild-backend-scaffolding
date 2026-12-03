using System.Net;
using System.Text.Json;
using Acme.Orders.IntegrationTests.Support;

namespace Acme.Orders.IntegrationTests;

public sealed class OpenApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<JsonElement> GetDocumentAsync()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    [Fact]
    public async Task Document_is_served_without_a_token_and_declares_the_bearer_scheme()
    {
        var document = await GetDocumentAsync();

        Assert.Equal("bearer", document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString());
    }

    [Fact]
    public async Task Document_lists_the_five_product_operations_under_the_v1_path()
    {
        var document = await GetDocumentAsync();
        var paths = document.GetProperty("paths");

        var list = paths.GetProperty("/api/v1/products");
        Assert.True(list.TryGetProperty("get", out _));
        Assert.True(list.TryGetProperty("post", out _));
        var item = paths.GetProperty("/api/v1/products/{id}");
        Assert.True(item.TryGetProperty("get", out _));
        Assert.True(item.TryGetProperty("put", out _));
        Assert.True(item.TryGetProperty("delete", out _));
    }

    [Fact]
    public async Task Document_holds_no_entity_schema()
    {
        var document = await GetDocumentAsync();

        var schemas = document.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(p => p.Name).ToList();

        Assert.DoesNotContain("Product", schemas);
        Assert.Contains("ProductResponse", schemas);
    }

    [Fact]
    public async Task Paths_are_plural_kebab_case_nouns_without_verbs()
    {
        var document = await GetDocumentAsync();
        var verbs = new[] { "get", "create", "update", "delete", "add", "remove", "list" };

        foreach (var path in document.GetProperty("paths").EnumerateObject().Select(p => p.Name))
        {
            foreach (var segment in path.Split('/', StringSplitOptions.RemoveEmptyEntries).Where(s => !s.StartsWith('{')))
            {
                Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", segment);
                Assert.DoesNotContain(verbs, verb => segment.StartsWith(verb + "-", StringComparison.Ordinal) || segment == verb);
            }
        }
    }

    [Fact]
    public async Task Operations_declare_problem_details_responses()
    {
        var document = await GetDocumentAsync();

        var responses = document.GetProperty("paths").GetProperty("/api/v1/products/{id}").GetProperty("get").GetProperty("responses");

        Assert.True(responses.TryGetProperty("404", out _));
        Assert.True(responses.TryGetProperty("401", out _));
    }

    [Fact]
    public async Task Swagger_ui_page_and_script_point_to_the_document()
    {
        using var client = factory.CreateClient();

        var page = await client.GetAsync("/swagger/index.html");
        var script = await client.GetAsync("/swagger/index.js");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Contains("/openapi/v1.json", await script.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Documentation_is_off_when_the_setting_is_false()
    {
        using var off = factory.WithWebHostBuilder(builder => builder.UseSetting("Documentation:Enabled", "false"));
        using var client = await TestClient.CreateAsync(off);

        var document = await client.GetAsync("/openapi/v1.json");
        var page = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.NotFound, document.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, page.StatusCode);
    }
}
