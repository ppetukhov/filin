using BenchmarkDotNet.Attributes;

namespace Filin.Benchmarks;

[MemoryDiagnoser]
public class CommandBenchmarks
{
    BenchmarkHost _host = null!;

    [GlobalSetup]
    public void Setup() => _host = BenchmarkHost.Create();

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public async Task ExecuteCommand()
    {
        var command = new CreateEntity(Guid.NewGuid(), "benchmark");
        var result = await _host.Mediator.ExecuteAsync<CreateEntity, EntityState>(command, CancellationToken.None);

        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"Command failed: {result.Error.Code} {result.Error.Message}");
        }
    }
}
