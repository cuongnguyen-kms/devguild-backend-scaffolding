using System.ComponentModel.DataAnnotations;
using Acme.Orders.Application.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Infrastructure.Integrations;

public sealed class ExternalReferenceSettings
{
    public const string SectionName = "ExternalReference";

    [Required]
    [Url]
    public required string BaseUrl { get; init; }

    [Range(1, 10)]
    public required int TimeoutSeconds { get; init; }

    [Range(1, 5)]
    public required int RetryCount { get; init; }
}

internal sealed class CorrelationHeaderHandler(ICorrelationIdAccessor accessor) : DelegatingHandler
{
    public const string HeaderName = "X-Correlation-ID";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var id = accessor.CorrelationId;
        if (!string.IsNullOrWhiteSpace(id) && !request.Headers.Contains(HeaderName))
        {
            request.Headers.Add(HeaderName, id);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

internal sealed class ExternalReferenceClient(HttpClient client) : IExternalReferenceClient
{
    public async Task<string> GetReferenceAsync(string code, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        try
        {
            using var response = await client.GetAsync(new Uri($"reference/{Uri.EscapeDataString(code)}", UriKind.Relative), cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new ExternalServiceException("The reference service failed.", exception);
        }
        catch (Exception exception) when (exception is TimeoutException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new ExternalServiceException("The reference service did not answer in time.", exception);
        }
        catch (Polly.Timeout.TimeoutRejectedException exception)
        {
            throw new ExternalServiceException("The reference service did not answer in time.", exception);
        }
        catch (Polly.CircuitBreaker.BrokenCircuitException exception)
        {
            throw new ExternalServiceException("The reference service is unavailable.", exception);
        }
    }
}

internal static class ExternalReferenceRegistration
{
    public static IServiceCollection AddExternalReference(this IServiceCollection services)
    {
        services.AddOptions<ExternalReferenceSettings>()
            .BindConfiguration(ExternalReferenceSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddTransient<CorrelationHeaderHandler>();
        services.AddHttpClient<IExternalReferenceClient, ExternalReferenceClient>((sp, client) =>
            client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<ExternalReferenceSettings>>().Value.BaseUrl.TrimEnd('/') + "/"))
            .AddHttpMessageHandler<CorrelationHeaderHandler>()
            .AddStandardResilienceHandler()
            .Configure((o, sp) =>
            {
                var s = sp.GetRequiredService<IOptions<ExternalReferenceSettings>>().Value;
                o.Retry.MaxRetryAttempts = s.RetryCount;
                o.Retry.DisableForUnsafeHttpMethods();
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(s.TimeoutSeconds);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds((s.TimeoutSeconds * (s.RetryCount + 1)) + 1);
                o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds((s.TimeoutSeconds * 2) + 1);
            });
        return services;
    }
}
