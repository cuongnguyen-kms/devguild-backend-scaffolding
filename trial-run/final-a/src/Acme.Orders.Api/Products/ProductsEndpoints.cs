using System.Globalization;
using Acme.Orders.Api.Http;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Products;

public static class ProductsEndpoints
{
    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder app)
    {
        var group = app.NewVersionedApi("Products")
            .MapGroup("/api/v{version:apiVersion}/products")
            .HasApiVersion(1.0)
            .RequireAuthorization()
            .WithTags("Products");

        // The first filter added is the outer one: idempotency sees the final, enveloped response.
        group.AddEndpointFilter<IdempotencyFilter>();
        group.AddEndpointFilter<SuccessEnvelopeFilter>();

        group.MapGet("/", ListAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .AddEndpointFilter<ValidationFilter<ListProductsRequest>>()
            .Produces<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .WithName("ListProducts");

        group.MapGet("/{id:guid}", GetAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("GetProduct");

        group.MapPost("/", CreateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .AddEndpointFilter<ValidationFilter<CreateProductRequest>>()
            .WithMetadata(new IdempotentMetadata())
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .WithName("CreateProduct");

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .AddEndpointFilter<ValidationFilter<UpdateProductRequest>>()
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .WithName("UpdateProduct");

        group.MapDelete("/{id:guid}", DeleteAsync)
            .RequireAuthorization(Permissions.ProductsDelete)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithName("DeleteProduct");

        return app;
    }

    private static async Task<IResult> ListAsync([AsParameters] ListProductsRequest request, IProductService service, CancellationToken cancellationToken)
    {
        var page = await service.ListAsync(request, cancellationToken);
        return Results.Ok(page);
    }

    private static async Task<IResult> GetAsync(Guid id, IProductService service, HttpContext http, CancellationToken cancellationToken)
    {
        var product = await service.GetAsync(id, cancellationToken);
        SetETag(http, product);
        return Results.Ok(product);
    }

    private static async Task<IResult> CreateAsync(CreateProductRequest request, IProductService service, HttpContext http, CancellationToken cancellationToken)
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
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        var product = await service.UpdateAsync(id, request, ParseIfMatch(ifMatch), cancellationToken);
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

    private static uint? ParseIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            return null;
        }

        var value = ifMatch.Trim().Trim('"');
        if (!uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version))
        {
            throw new PreconditionFailedException("The If-Match value is not a valid version.");
        }

        return version;
    }
}
