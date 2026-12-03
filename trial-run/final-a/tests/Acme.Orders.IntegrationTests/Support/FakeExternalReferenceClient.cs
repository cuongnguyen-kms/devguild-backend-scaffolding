using Acme.Orders.Application.Common;

namespace Acme.Orders.IntegrationTests.Support;

public sealed class FakeExternalReferenceClient : IExternalReferenceClient
{
    private readonly Dictionary<string, string> _references = new(StringComparer.Ordinal);

    public void Add(string code, string value) => _references[code] = value;

    public Task<string?> GetReferenceAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(_references.TryGetValue(code, out var value) ? value : null);
}
