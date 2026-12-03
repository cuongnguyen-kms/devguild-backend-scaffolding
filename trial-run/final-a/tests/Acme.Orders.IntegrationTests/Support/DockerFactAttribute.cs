namespace Acme.Orders.IntegrationTests.Support;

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
