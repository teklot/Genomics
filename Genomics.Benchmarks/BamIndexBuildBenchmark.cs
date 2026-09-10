using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;
using Genomics.IO.Sam;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for building a BAI index over an in-memory BAM file.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class BamIndexBuildBenchmark
{
    private BamHeader _header = null!;
    private List<SamRecord> _records = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _header = BamBenchmarkData.CreateHeader();
        _records = BamBenchmarkData.CreateRecords(BamBenchmarkData.QueryCount);
    }

    [Benchmark]
    public async Task<long> BuildIndex()
    {
        using var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, _header, _records);
        stream.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(stream, _header);
        return index.References.Count;
    }
}