using System.Globalization;
using Acme.Orders.Api.Http;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Asp.Versioning;
using Asp.Versioning.Builder;

namespace Acme.Orders.Api.Products;

public static class ProductsEndpoints
{
    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var group = app.NewVersionedApi("Products")
            .MapGroup("/api/v{version:apiVersion}/products")
            .HasApiVersion(1.0)
            .RequireAuthorization();
        group.AddEndpointFilter<IdempotencyFilter>();
        group.AddEndpointFilter<SuccessEnvelopeFilter>();

        group.MapGet("/", ListAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .Produces<PagedResult<ProductResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .AddEndpointFilter<ValidationFilter<ListProductsRequest>>();
        group.MapGet("/{id:guid}", GetAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .Produces<ProductResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/", CreateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .WithMetadata(new IdempotentMetadata())
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .AddEndpointFilter<ValidationFilter<CreateProductRequest>>();
        group.MapPut("/{id:guid}", UpdateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .Produces<ProductResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .AddEndpointFilter<ValidationFilter<UpdateProductRequest>>();
        group.MapDelete("/{id:guid}", DeleteAsync)
            .RequireAuthorization(Permissions.ProductsDelete)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> ListAsync(
        [AsParameters] ListProductsRequest request,
        IProductService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.ListAsync(request, cancellationToken));

    private static async Task<IResult> GetAsync(Guid id, IProductService service, HttpContext http, CancellationToken cancellationToken)
    {
        var product = await service.GetAsync(id, cancellationToken);
        SetETag(http, product);
        return Results.Ok(product);
    }

    private static async Task<IResult> CreateAsync(
        CreateProductRequest request,
        IProductService service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var product = await service.CreateAsync(request, cancellationToken);
        SetETag(http, product);
        return Results.Created($"/api/v1/products/{product.Id}", product);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        IProductService service,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var product = await service.UpdateAsync(id, request, ReadIfMatch(http), cancellationToken);
        SetETag(http, product);
        return Results.Ok(product);
    }

    private static async Task<IResult> DeleteAsync(Guid id, IProductService service, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);
        return Results.NoContent();
    }

    private static void SetETag(HttpContext http, ProductResponse product) =>
        http.Response.Headers.ETag = $"\"{product.Version.ToString(CultureInfo.InvariantCulture)}\"";

    private static uint? ReadIfMatch(HttpContext http)
    {
        var value = http.Request.Headers.IfMatch.ToString().Trim().Trim('"');
        if (string.IsNullOrEmpty(value) || value == "*")
        {
            return null;
        }

        // A value that is not a number can never match a version.
        return uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version) ? version : uint.MaxValue;
    }
}
