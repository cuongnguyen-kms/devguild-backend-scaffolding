using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Acme.Orders.Api.Health;

public static class ReadinessWriter
{
    public static async Task WriteReadinessAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        if (!IsInternal(context.Connection.RemoteIpAddress))
        {
            await JsonSerializer.SerializeAsync(
                context.Response.Body,
                new { status = report.Status.ToString() },
                cancellationToken: context.RequestAborted);
            return;
        }

        var checks = report.Entries.Select(e => new
        {
            name = e.Key,
            status = e.Value.Status.ToString(),
            description = e.Value.Description,
        });
        await JsonSerializer.SerializeAsync(
            context.Response.Body,
            new { status = report.Status.ToString(), checks },
            cancellationToken: context.RequestAborted);
    }

    public static bool IsInternal(IPAddress? address)
    {
        if (address is null || IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        var b = address.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168));
    }
}
