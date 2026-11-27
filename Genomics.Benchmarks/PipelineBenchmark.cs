using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Fastq;
using Genomics.Pipeline;
using Genomics.Pipeline.Stages;
using Genomics.Sequencing;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for the v1.3 streaming pipeline: a FASTQ source,
/// a mean-quality filter and a counting stage over 1k, 10k and 100k reads,
/// compared with reading the same files directly. With OperationsPerInvoke set
/// to the record count, BenchmarkDotNet's Ops/s is records/s; divide the file
/// size by that rate for MB/s.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class PipelineBenchmark
{
    private string _directory = null!;
    private string _reads1k = null!;
    private string _reads10k = null!;
    private string _reads100k = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"genomics-pipeline-bench-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _reads1k = WriteReads(1_000);
        _reads10k = WriteReads(10_000);
        _reads100k = WriteReads(100_000);
    }

    [GlobalCleanup]
    public void GlobalCleanup() => Directory.Delete(_directory, recursive: true);

    [Benchmark(OperationsPerInvoke = 1_000)]
    public Task<long> Pipeline_1k() => RunPipelineAsync(_reads1k);

    [Benchmark(OperationsPerInvoke = 10_000)]
    public Task<long> Pipeline_10k() => RunPipelineAsync(_reads10k);

    [Benchmark(OperationsPerInvoke = 100_000)]
    public Task<long> Pipeline_100k() => RunPipelineAsync(_reads100k);

    [Benchmark(Baseline = true, OperationsPerInvoke = 1_000)]
    public Task<long> Reader_1k() => ReadDirectAsync(_reads1k);

    [Benchmark(OperationsPerInvoke = 10_000)]
    public Task<long> Reader_10k() => ReadDirectAsync(_reads10k);

    [Benchmark(OperationsPerInvoke = 100_000)]
    public Task<long> Reader_100k() => ReadDirectAsync(_reads100k);

    private static async Task<long> RunPipelineAsync(string path)
    {
        var options = new PipelineExecutionOptions(4);
        var context = new PipelineContext(options);
        var pipeline = new Pipeline<string, Read>(new FastqSourceStage(), options)
            .Then(new ReadQualityFilterStage(20))
            .Then(new CountStage<Read>());

        long count = 0;
        await foreach (var value in pipeline.ExecuteAsync(
            PipelineInput.FromItems(new[] { path }),
            context,
            CancellationToken.None))
        {
            count += value;
        }

        return count;
    }

    private static async Task<long> ReadDirectAsync(string path)
    {
        long count = 0;
        await foreach (var record in FastqReader.OpenAsync(path))
        {
            count++;
        }

        return count;
    }

    private string WriteReads(int count)
    {
        var path = Path.Combine(_directory, $"reads-{count}.fastq");
        using var writer = new StreamWriter(path);
        var state = 20261127u;
        for (var i = 0; i < count; i++)
        {
            var bases = new char[40];
            for (var j = 0; j < bases.Length; j++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                bases[j] = "ACGT"[(int)(state & 3)];
            }

            writer.WriteLine($"@read{i:D6}");
            writer.WriteLine(new string(bases));
            writer.WriteLine("+");
            writer.WriteLine(new string('I', bases.Length));
        }

        return path;
    }
}
