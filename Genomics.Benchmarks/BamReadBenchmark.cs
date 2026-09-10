using System.IO;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Bam;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for scanning all alignment records of an
/// in-memory BAM file.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class BamReadBenchmark
{
    private byte[] _bamBytes = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var (bytes, _) = BamBenchmarkData.CreateSyntheticBamAsync(default).GetAwaiter().GetResult();
        _bamBytes = bytes;
    }

    [Benchmark]
    public async Task<long> ReadAllRecords()
    {
        using var stream = new MemoryStream(_bamBytes);
        var checksum = 0L;
        await foreach (var record in BamReader.ReadAsync(stream))
        {
            checksum += record.Pos;
        }

        return checksum;
    }
}