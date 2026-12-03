using System.Diagnostics.CodeAnalysis;
using Serilog.Core;
using Serilog.Events;

namespace Acme.Orders.Api.Logging;

/// <summary>Masks the value of every property whose name suggests sensitive data, for types of this solution (SEC-05).</summary>
public sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private static readonly string[] SensitiveNames =
        ["password", "secret", "token", "authorization", "apikey", "email", "phone", "cardnumber", "iban"];

    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [NotNullWhen(true)] out LogEventPropertyValue? result)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(propertyValueFactory);

        var type = value.GetType();
        if (type.Namespace is null || !type.Namespace.StartsWith("Acme.Orders.", StringComparison.Ordinal))
        {
            result = null;
            return false;
        }

        var properties = type.GetProperties()
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .Select(p => new LogEventProperty(
                p.Name,
                SensitiveNames.Any(s => p.Name.Contains(s, StringComparison.OrdinalIgnoreCase))
                    ? new ScalarValue("***")
                    : propertyValueFactory.CreatePropertyValue(p.GetValue(value), destructureObjects: true)));
        result = new StructureValue(properties, type.Name);
        return true;
    }
}
