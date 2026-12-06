using System.Diagnostics;

namespace Playground.Web.Tests;

/// <summary>
/// xUnit class fixture that starts the backend using local 'docker compose' commands 
/// before test execution and tears it down after tests complete.
/// </summary>
public sealed class DockerComposeFixture : IAsyncLifetime
{
    const string BaseUrl = "http://localhost:8080";
    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var envUrl = Environment.GetEnvironmentVariable("TEST_BACKEND_URL");
        if (!string.IsNullOrEmpty(envUrl))
        {
            Client = new HttpClient { BaseAddress = new Uri(envUrl) };
            return;
        }

        await RunDockerCompose("up -d --build");

        Client = new HttpClient { BaseAddress = new Uri(BaseUrl) };

        await WaitForBackendAsync();
    }

    public Task DisposeAsync()
    {
        if (Environment.GetEnvironmentVariable("TEST_BACKEND_URL") is null)
        {
            return RunDockerCompose("down -v");
        }

        return Task.CompletedTask;
    }

    static async Task RunDockerCompose(string arguments)
    {
        var dockerComposePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../docker-compose.yml"));
        var workingDir = Path.GetDirectoryName(dockerComposePath);

        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"compose -f \"{dockerComposePath}\" {arguments}",
            WorkingDirectory = workingDir,
            RedirectStandardOutput = false,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start 'docker' process.");

        var errorTask = process.StandardError.ReadToEndAsync();

        await Task.WhenAll(process.WaitForExitAsync(), (Task)errorTask);

        if (process.ExitCode != 0)
        {
            var err = await errorTask;

            throw new InvalidOperationException($"'docker compose -f \"{dockerComposePath}\" {arguments}' failed with exit code {process.ExitCode}\n{err}");
        }
    }

    async Task WaitForBackendAsync()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (!cts.IsCancellationRequested)
        {
            try
            {
                var response = await Client.GetAsync(new Uri("/bike-rental/bikes", UriKind.Relative), cts.Token);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(500, cts.Token);
        }

        throw new TimeoutException("Backend container in Docker did not respond within 30 seconds.");
    }
}
