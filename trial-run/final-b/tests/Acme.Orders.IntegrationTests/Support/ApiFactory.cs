using System.Collections.Concurrent;
using Acme.Orders.Application.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;

namespace Acme.Orders.IntegrationTests.Support;

public class ApiFactory : WebApplicationFactory<Program>
{
    public ApiFactory()
    {
        Sink = new CapturingSink();
    }

    public CapturingSink Sink { get; }

    public virtual string ConnectionString =>
        "Host=127.0.0.1;Port=1;Database=none;Username=app;Password=<change-me>;Timeout=2;Command Timeout=2";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseSetting("Database:ConnectionString", ConnectionString);
        builder.UseSetting("Seed:Enabled", "false");
        builder.UseSetting("RateLimit:Permits", "10000");
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<ILogEventSink>(Sink);
            services.AddSingleton<IExternalReferenceClient, FakeExternalReferenceClient>();
        });
    }

    public sealed class CapturingSink : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> _events = new();

        public IReadOnlyList<LogEvent> Events => [.. _events];

        public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);
    }
}
