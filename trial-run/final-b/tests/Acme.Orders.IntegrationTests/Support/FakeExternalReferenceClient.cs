using Acme.Orders.Application.Common;

namespace Acme.Orders.IntegrationTests.Support;

internal sealed class FakeExternalReferenceClient : IExternalReferenceClient
{
    public Task<string> GetReferenceNameAsync(string reference, CancellationToken cancellationToken) =>
        Task.FromResult($"fake-{reference}");
}
