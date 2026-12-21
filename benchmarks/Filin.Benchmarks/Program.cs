using BenchmarkDotNet.Running;

using Filin.Benchmarks;

if (args.Contains("--mode", StringComparer.Ordinal) && args.Contains("load", StringComparer.Ordinal))
{
    return await LoadRunner.RunAsync(LoadOptions.Parse(args));
}

_ = BenchmarkSwitcher.FromAssembly(typeof(CommandBenchmarks).Assembly).Run(args);
return 0;
