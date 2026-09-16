using System.IO;
using System.Text;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Sam;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for the strict streaming SAM reader: plain
/// records and records carrying typed tags both in file order.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class SamReadBenchmark
{
    private MemoryStream _plainRecords = null!;
    private MemoryStream _taggedRecords = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _plainRecords = BuildRecords(withTags: false);
        _taggedRecords = BuildRecords(withTags: true);
    }

    [Benchmark]
    public Task<long> ManyPlainRecords() => ConsumeAsync(_plainRecords);

    [Benchmark]
    public Task<long> ManyTaggedRecords() => ConsumeAsync(_taggedRecords);

    private static async Task<long> ConsumeAsync(MemoryStream stream)
    {
        stream.Position = 0;
        long alignments = 0;
        await foreach (var record in SamReader.ReadAsync(stream))
        {
            alignments += record.ReferenceLength;
        }

        return alignments;
    }

    private static MemoryStream BuildRecords(bool withTags)
    {
        var text = new StringBuilder();
        text.Append("@HD\tVN:1.6\tSO:coordinate\n");
        text.Append("@SQ\tSN:chr1\tLN:249250621\n");
        for (var i = 0; i < 50_000; i++)
        {
            text.Append('R').Append(i).Append("\t0\tchr1\t").Append(1 + (i * 2)).Append("\t60\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII");
            if (withTags)
            {
                text.Append("\tNM:i:0\tRG:Z:sample1\tAS:f:3.5");
            }

            text.Append('\n');
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(text.ToString()));
    }
}