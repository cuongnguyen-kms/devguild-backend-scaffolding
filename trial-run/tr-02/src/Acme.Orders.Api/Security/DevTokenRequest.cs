namespace Acme.Orders.Api.Security;

internal sealed record DevTokenRequest(string Subject, string[]? Permissions, string? Audience, int? ExpiresInSeconds);
