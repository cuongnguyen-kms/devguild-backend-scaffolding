using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>();
        services.AddScoped<IProductService, ProductService>();
        return services;
    }
}
