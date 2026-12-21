using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Filin.Benchmarks;

static class LoadRunner
{
    public static async Task<int> RunAsync(LoadOptions options)
    {
        using var host = BenchmarkHost.Create();

        for (var i = 0; i < options.Warmup; i++)
        {
            await ExecuteAsync(host, CancellationToken.None);
        }

        var latencies = new double[options.Commands];
        var next = -1;
        var failures = 0;
        var stopwatch = Stopwatch.StartNew();

        var workers = Enumerable.Range(0, Math.Min(options.Concurrency, options.Commands))
            .Select(_ => Task.Run(async () =>
            {
                while (true)
                {
                    var index = Interlocked.Increment(ref next);

                    if (index >= options.Commands)
                    {
                        return;
                    }

                    var started = Stopwatch.GetTimestamp();

                    try
                    {
                        await ExecuteAsync(host, CancellationToken.None);
                    }
                    catch
                    {
                        Interlocked.Increment(ref failures);
                    }
                    finally
                    {
                        latencies[index] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                    }
                }
            }))
            .ToArray();

        await Task.WhenAll(workers);
        stopwatch.Stop();

        Array.Sort(latencies);
        var totalSeconds = stopwatch.Elapsed.TotalSeconds;
        var throughput = options.Commands / totalSeconds;
        var average = latencies.Average();

        var summary = new
        {
            timestamp_utc = DateTimeOffset.UtcNow,
            machine = Environment.MachineName,
            os = Environment.OSVersion.ToString(),
            runtime = Environment.Version.ToString(),
            processor_count = Environment.ProcessorCount,
            commands = options.Commands,
            concurrency = options.Concurrency,
            warmup = options.Warmup,
            failures,
            total_seconds = Math.Round(totalSeconds, 3),
            throughput_commands_per_second = Math.Round(throughput, 1),
            latency_ms = new
            {
                average = Math.Round(average, 3),
                p50 = Math.Round(Percentile(latencies, 50), 3),
                p95 = Math.Round(Percentile(latencies, 95), 3),
                p99 = Math.Round(Percentile(latencies, 99), 3),
                max = Math.Round(latencies[^1], 3)
            }
        };

        var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });

        Console.WriteLine(json);

        if (!string.IsNullOrWhiteSpace(options.Output))
        {
            await File.WriteAllTextAsync(options.Output, json, Encoding.UTF8);
        }

        return failures == 0 ? 0 : 1;
    }

    static async Task ExecuteAsync(BenchmarkHost host, CancellationToken cancellationToken)
    {
        var command = new CreateEntity(Guid.NewGuid(), "benchmark-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
        var result = await host.Mediator.ExecuteAsync<CreateEntity, EntityState>(command, cancellationToken);

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Command failed: {result.Error.Code} {result.Error.Message}");
        }
    }

    static double Percentile(double[] sorted, double percentile)
    {
        if (sorted.Length == 0)
        {
            return 0;
        }

        var rank = (percentile / 100d) * (sorted.Length - 1);
        var low = (int)Math.Floor(rank);
        var high = (int)Math.Ceiling(rank);

        if (low == high)
        {
            return sorted[low];
        }

        return sorted[low] + ((sorted[high] - sorted[low]) * (rank - low));
    }
}

sealed record LoadOptions(int Commands, int Concurrency, int Warmup, string? Output)
{
    public static LoadOptions Parse(string[] args)
    {
        var commands = GetInt(args, "--commands", 5000);
        var concurrency = GetInt(args, "--concurrency", 64);
        var warmup = GetInt(args, "--warmup", 100);
        var output = GetString(args, "--output");

        return new LoadOptions(commands, concurrency, warmup, output);
    }

    static int GetInt(string[] args, string name, int defaultValue)
    {
        var value = GetString(args, name);
        return value is null ? defaultValue : int.Parse(value, CultureInfo.InvariantCulture);
    }

    static string? GetString(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
