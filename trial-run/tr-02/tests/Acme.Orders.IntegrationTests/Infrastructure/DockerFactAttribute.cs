namespace Acme.Orders.IntegrationTests.Infrastructure;

/// <summary>A fact that needs a container runtime. It is skipped, never failed, when Docker is not available.</summary>
public sealed class DockerFactAttribute : FactAttribute
{
    public DockerFactAttribute()
    {
        if (!Docker.IsAvailable)
        {
            Skip = "Docker is not available: this test needs a PostgreSQL container (Testcontainers).";
        }
    }
}
