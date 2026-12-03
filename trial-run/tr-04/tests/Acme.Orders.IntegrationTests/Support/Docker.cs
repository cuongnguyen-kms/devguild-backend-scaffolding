using System.Diagnostics;

namespace Acme.Orders.IntegrationTests.Support;

internal static class Docker
{
    private static readonly Lazy<bool> Available = new(Check);

    public static bool IsAvailable => Available.Value;

    private static bool Check()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("docker", "info")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (process is null)
            {
                return false;
            }

            if (!process.WaitForExit(TimeSpan.FromSeconds(20)))
            {
                process.Kill();
                return false;
            }

            return process.ExitCode == 0;
        }
#pragma warning disable CA1031 // Docker missing or failing means: not available.
        catch (Exception)
#pragma warning restore CA1031
        {
            return false;
        }
    }
}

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
