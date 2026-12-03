namespace Acme.Orders.Api.Auth;

public sealed record DevTokenRequest(string Subject, string[]? Permissions, string? Audience, int? ExpiresInSeconds);
