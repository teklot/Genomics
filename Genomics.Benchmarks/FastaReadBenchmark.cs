using System.IO;
using System.Text;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Fasta;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for the streaming FASTA reader: many short reads
/// and one chromosome-scale record.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class FastaReadBenchmark
{
    private MemoryStream _manySmallRecords = null!;
    private MemoryStream _singleLargeRecord = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _manySmallRecords = BuildManySmallRecords();
        _singleLargeRecord = BuildSingleLargeRecord();
    }

    [Benchmark]
    public Task<long> ManySmallRecords() => ConsumeAsync(_manySmallRecords);

    [Benchmark]
    public Task<long> SingleLargeRecord() => ConsumeAsync(_singleLargeRecord);

    private static async Task<long> ConsumeAsync(MemoryStream stream)
    {
        stream.Position = 0;
        long bases = 0;
        await foreach (var record in FastaReader.ReadAsync(stream))
        {
            bases += record.Sequence.Length;
        }

        return bases;
    }

    private static MemoryStream BuildManySmallRecords()
    {
        var text = new StringBuilder();
        for (var i = 0; i < 50_000; i++)
        {
            text.Append('>').Append("read").Append(i).Append('\n');
            text.Append('A', 100).Append('\n');
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(text.ToString()));
    }

    private static MemoryStream BuildSingleLargeRecord()
    {
        var text = new StringBuilder();
        text.Append(">chr1\n");
        text.Append('A', 1_000_000);
        text.Append('\n');
        return new MemoryStream(Encoding.UTF8.GetBytes(text.ToString()));
    }
}