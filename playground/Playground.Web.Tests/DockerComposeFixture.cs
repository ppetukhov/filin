using System.Diagnostics;
using System.Net.Sockets;

namespace Playground.Web.Tests;

/// <summary>
/// xUnit class fixture that starts the backend using local 'docker compose' commands 
/// before test execution and tears it down after tests complete.
/// </summary>
public sealed class DockerComposeFixture : IAsyncLifetime
{
    const string BaseUrl = "http://localhost:8080";

    static readonly Lazy<ValueTask> StartBackendTask = new(async () =>
    {
        AppDomain.CurrentDomain.ProcessExit += async (_, _) => await RunDockerCompose("down -v");

        await RunDockerCompose("up -d --build");

        await WaitForBackendAsync(BaseUrl);
    });

    public HttpClient Client { get; private set; } = null!;

    public ValueTask InitializeAsync()
    {
        var envUrl = Environment.GetEnvironmentVariable("TEST_BACKEND_URL");

        if (string.IsNullOrEmpty(envUrl))
        {
            Client = new HttpClient { BaseAddress = new Uri(BaseUrl) };

            return StartBackendTask.Value;
        }
        else
        {
            Client = new HttpClient { BaseAddress = new Uri(envUrl) };

            return ValueTask.CompletedTask;
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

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

    static async Task WaitForBackendAsync(string baseUrl)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var client = new HttpClient { BaseAddress = new Uri(baseUrl) };

        while (!cts.IsCancellationRequested)
        {
            try
            {
                var response = await client.GetAsync(new Uri("/health", UriKind.Relative), cts.Token);

                if (response.IsSuccessStatusCode)
                {
                    var status = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);

                    if (status.Contains("Healthy", StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or SocketException or TaskCanceledException)
            {
            }

            await Task.Delay(25, cts.Token);
        }

        throw new TimeoutException($"Backend service failed to reach 'Healthy' status via '/health' endpoint within timeout limit at '{baseUrl}'.");
    }
}
