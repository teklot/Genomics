using System.IO;
using System.Text;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Fastq;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for the strict streaming FASTQ reader: many short
/// reads and one long-read-scale record.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class FastqReadBenchmark
{
    private MemoryStream _manyShortReads = null!;
    private MemoryStream _longReadFile = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _manyShortReads = BuildManyShortReads();
        _longReadFile = BuildLongReadFile();
    }

    [Benchmark]
    public Task<long> ManyShortReads() => ConsumeAsync(_manyShortReads);

    [Benchmark]
    public Task<long> LongReadFile() => ConsumeAsync(_longReadFile);

    private static async Task<long> ConsumeAsync(MemoryStream stream)
    {
        stream.Position = 0;
        long bases = 0;
        await foreach (var record in FastqReader.ReadAsync(stream))
        {
            bases += record.Sequence.Length;
        }

        return bases;
    }

    private static MemoryStream BuildManyShortReads()
    {
        var text = new StringBuilder();
        for (var i = 0; i < 50_000; i++)
        {
            text.Append('@').Append("read").Append(i).Append('\n');
            text.Append('A', 100).Append('\n');
            text.Append('+').Append('\n');
            text.Append('I', 100).Append('\n');
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(text.ToString()));
    }

    private static MemoryStream BuildLongReadFile()
    {
        var text = new StringBuilder();
        text.Append("@chr1\n");
        text.Append('A', 1_000_000);
        text.Append("\n+\n");
        text.Append('I', 1_000_000);
        text.Append('\n');
        return new MemoryStream(Encoding.UTF8.GetBytes(text.ToString()));
    }
}