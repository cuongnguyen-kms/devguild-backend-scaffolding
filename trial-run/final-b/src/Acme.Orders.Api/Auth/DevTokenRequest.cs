namespace Acme.Orders.Api.Auth;

internal sealed record DevTokenRequest(string Subject, string[]? Permissions, string? Audience, int? ExpiresInSeconds);
