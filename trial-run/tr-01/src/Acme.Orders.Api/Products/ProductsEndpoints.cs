using Acme.Orders.Api.Http;
using Acme.Orders.Api.Security;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace Acme.Orders.Api.Products;

internal static class ProductsEndpoints
{
    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var group = app.NewVersionedApi("Products")
            .MapGroup("/api/v{version:apiVersion}/products")
            .HasApiVersion(1.0)
            .WithGroupName("v1")
            .WithTags("Products")
            .AddEndpointFilter<SuccessEnvelopeFilter>()
            .AddEndpointFilter<DeprecationHeadersFilter>()
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        group.MapGet("/", ListAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .AddEndpointFilter<ValidationFilter<ListProductsRequest>>()
            .Produces<PagedResult<ProductResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id:guid}", GetAsync)
            .RequireAuthorization(Permissions.ProductsRead)
            .Produces<ProductResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .AddEndpointFilter<ValidationFilter<CreateProductRequest>>()
            .AddEndpointFilter<IdempotencyFilter>()
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequireAuthorization(Permissions.ProductsWrite)
            .AddEndpointFilter<ValidationFilter<UpdateProductRequest>>()
            .Produces<ProductResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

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

    private static async Task<IResult> GetAsync(
        Guid id,
        IProductService service,
        HttpContext http,
        CancellationToken cancellationToken)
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
        var version = http.Features.Get<IApiVersioningFeature>()?.RequestedApiVersion?.MajorVersion ?? 1;
        return Results.Created($"/api/v{version}/products/{product.Id}", product);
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
        http.Response.Headers.ETag = $"\"{product.Version}\"";

    private static uint? ReadIfMatch(HttpContext http)
    {
        var header = http.Request.Headers.IfMatch.FirstOrDefault();
        return header is not null && uint.TryParse(header.Trim('"'), out var version) ? version : null;
    }
}
