namespace Acme.Orders.Api.Settings;

public sealed class DocumentationSettings
{
    public const string SectionName = "Documentation";

    public required bool Enabled { get; init; }
}
