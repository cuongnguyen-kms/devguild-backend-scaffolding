namespace Acme.Orders.IntegrationTests.Support;

/// <summary>A type with personal data, used to test log masking.</summary>
public sealed record SampleCustomer(string Name, string Email, string Password);
