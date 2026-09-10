using System.IO;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for region queries over a BAI-indexed in-memory
/// BAM file.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class BamRegionQueryBenchmark
{
    private byte[] _bamBytes = null!;
    private BamHeader _header = null!;
    private BamIndex _index = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var gen = BamBenchmarkData.CreateSyntheticBamAsync(default).GetAwaiter().GetResult();
        _bamBytes = gen.Bam;
        _header = gen.Header;

        using var indexStream = new MemoryStream(_bamBytes);
        _index = BamIndexBuilder.BuildAsync(indexStream, _header, default).GetAwaiter().GetResult();
    }

    [Benchmark]
    public async Task<long> QueryRegions()
    {
        using var stream = new MemoryStream(_bamBytes);
        var checksum = 0L;
        for (var i = 0; i < BamBenchmarkData.QueryCount; i++)
        {
            var start = 1_000 + (i * 10);
            await foreach (var record in BamReader.ReadRegionAsync(stream, _header, _index, "chr1", start, start + 400))
            {
                checksum += record.Pos;
            }
        }

        return checksum;
    }
}