using Acme.Orders.Api.Settings;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Api.Auth;

internal static class DevTokenEndpoints
{
    public static IEndpointRouteBuilder MapDevToken(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost("/dev/token", (DevTokenRequest request, DevTokenService tokens, IOptions<AuthenticationSettings> auth) =>
                Results.Ok(new
                {
                    accessToken = tokens.Issue(
                        auth.Value.Authority,
                        request.Audience ?? auth.Value.Audience,
                        request.Subject,
                        request.Permissions ?? [],
                        TimeSpan.FromSeconds(request.ExpiresInSeconds ?? 3600)),
                }))
            .AllowAnonymous()
            .ExcludeFromDescription();
        return app;
    }
}
