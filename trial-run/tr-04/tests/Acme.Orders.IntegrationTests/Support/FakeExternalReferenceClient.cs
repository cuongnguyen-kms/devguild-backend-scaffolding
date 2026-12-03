using Acme.Orders.Application.Common;

namespace Acme.Orders.IntegrationTests.Support;

/// <summary>A fake of the external reference service for tests that must not call the network.</summary>
public sealed class FakeExternalReferenceClient : IExternalReferenceClient
{
    public Task<string> GetReferenceAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult($"fake-reference-{code}");
}
