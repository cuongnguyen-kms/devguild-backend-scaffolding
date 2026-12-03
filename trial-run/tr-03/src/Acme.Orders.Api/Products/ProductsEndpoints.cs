using System.Globalization;
using Acme.Orders.Api.Idempotency;
using Acme.Orders.Api.Responses;
using Acme.Orders.Api.Security;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Products;

public static class ProductsEndpoints
{
    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var group = app.NewVersionedApi("Products")
            .MapGroup("/api/v{version:apiVersion}/products")
            .HasApiVersion(1.0)
            .RequireAuthorization()
            .AddEndpointFilter<IdempotencyFilter>()
            .AddEndpointFilter<SuccessEnvelopeFilter>();

        group.MapGet("/", ListAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .AddEndpointFilter<ValidationFilter<ListProductsRequest>>()
            .Produces<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", GetAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .WithMetadata(new IdempotentMetadata())
            .AddEndpointFilter<ValidationFilter<CreateProductRequest>>()
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .AddEndpointFilter<ValidationFilter<UpdateProductRequest>>()
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .RequireAuthorization(Permissions.ProductsDelete)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> ListAsync([AsParameters] ListProductsRequest request, IProductService service, CancellationToken ct) =>
        Results.Ok(await service.ListAsync(request, ct));

    private static async Task<IResult> GetAsync(Guid id, IProductService service, HttpContext http, CancellationToken ct)
    {
        var product = await service.GetAsync(id, ct);
        SetETag(http, product);
        return Results.Ok(product);
    }

    private static async Task<IResult> CreateAsync(CreateProductRequest request, IProductService service, HttpContext http, CancellationToken ct)
    {
        var product = await service.CreateAsync(request, ct);
        SetETag(http, product);
        var version = http.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion?.MajorVersion ?? 1;
        return Results.Created($"/api/v{version}/products/{product.Id}", product);
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        IProductService service,
        HttpContext http,
        CancellationToken ct,
        [FromHeader(Name = "If-Match")] string? ifMatch = null)
    {
        uint? expected = null;
        if (!string.IsNullOrWhiteSpace(ifMatch))
        {
            if (!uint.TryParse(ifMatch.Trim().Trim('"'), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
            {
                throw new PreconditionFailedException("The If-Match value is not a valid version.");
            }

            expected = parsed;
        }

        var product = await service.UpdateAsync(id, request, expected, ct);
        SetETag(http, product);
        return Results.Ok(product);
    }

    private static async Task<IResult> DeleteAsync(Guid id, IProductService service, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return Results.NoContent();
    }

    private static void SetETag(HttpContext http, ProductResponse product) =>
        http.Response.Headers.ETag = $"\"{product.Version.ToString(CultureInfo.InvariantCulture)}\"";
}
