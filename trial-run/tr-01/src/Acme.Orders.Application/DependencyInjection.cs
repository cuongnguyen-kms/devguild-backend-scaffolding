using Acme.Orders.Application.Products;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.Application;

/// <summary>Marker type used to locate the Application assembly.</summary>
public sealed class ApplicationAssemblyMarker;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        return services;
    }
}
