using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

var config = DefaultConfig.Instance;

#if DEBUG
// Debug builds have optimizations disabled, so BenchmarkDotNet refuses to run them
// by default. Allow it here so benchmarks can be sanity-checked during development;
// treat any Debug numbers as indicative only, and always rely on Release runs.
config = config.WithOptions(ConfigOptions.DisableOptimizationsValidator);
#endif

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);