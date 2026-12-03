using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Acme.Orders.IntegrationTests.Support;

public class ApiFactory : WebApplicationFactory<Program>
{
    public virtual string ConnectionString =>
        "Host=127.0.0.1;Port=1;Database=none;Username=app;Password=<change-me>;Timeout=2;Command Timeout=2";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseSetting("Database:ConnectionString", ConnectionString);
        builder.UseSetting("Seed:Enabled", "false");
    }
}
