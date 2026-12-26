using System.Diagnostics;
using System.Net.Sockets;

[assembly: AssemblyFixture(typeof(Playground.Web.Tests.DockerComposeFixture))]

namespace Playground.Web.Tests;

/// <summary>
/// xUnit class fixture that starts the backend using local 'docker compose' commands 
/// before test execution and tears it down after tests complete.
/// </summary>
public sealed class DockerComposeFixture : IAsyncLifetime
{
    const string BaseUrl = "http://localhost:8880";
    const string ProjectName = "filin-playground-tests";
    bool _startedByFixture;

    public HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var envUrl = Environment.GetEnvironmentVariable("TEST_BACKEND_URL");

        var url = BaseUrl;

        if (string.IsNullOrEmpty(envUrl))
        {
            _startedByFixture = true;

            var buildFlag = Environment.GetEnvironmentVariable("DOCKER_COMPOSE_NO_BUILD") == "1"
                ? ""
                : " --build";

            await RunDockerCompose($"up -d{buildFlag}");
        }
        else
        {
            url = envUrl;
        }

        Client = new HttpClient { BaseAddress = new Uri(url) };

        await WaitForBackendAsync(url);
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();

        if (_startedByFixture)
        {
            await RunDockerCompose("down -v");
        }
    }

    static async Task RunDockerCompose(string arguments)
    {
        var composePath = FindComposeFile();
        var composeDir = Path.GetDirectoryName(composePath);
        var repoRoot = Path.GetFullPath(Path.Combine(composeDir!, "..", ".."));
        var composeTestPath = Path.Combine(composeDir!, "docker-compose.test.yml");

        var envFileArg = File.Exists(Path.Combine(repoRoot, ".env"))
            ? " --env-file \".env\""
            : "";

        var dockerArgs = $"compose{envFileArg} -p {ProjectName} --profile test -f \"{composePath}\" -f \"{composeTestPath}\" {arguments}";

        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = dockerArgs,
            WorkingDirectory = repoRoot,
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
            throw new InvalidOperationException($"'docker {dockerArgs} failed with exit code {process.ExitCode}\n{await errorTask}");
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

            await Task.Delay(50, cts.Token);
        }

        throw new TimeoutException($"Backend service failed to reach 'Healthy' status via '/health' endpoint within timeout limit at '{baseUrl}'.");
    }

    static string FindComposeFile()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "eng", "docker", "docker-compose.yml");
            if (File.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new FileNotFoundException("eng/docker/docker-compose.yml not found above AppContext.BaseDirectory.");
    }
}
