using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Bam;
using Genomics.IO.Sam;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for encoding alignment records into BAM bytes.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class BamWriteBenchmark
{
    private BamHeader _header = null!;
    private List<SamRecord> _records = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _header = BamBenchmarkData.CreateHeader();
        _records = BamBenchmarkData.CreateRecords(BamBenchmarkData.ReadCount);
    }

    [Benchmark]
    public async Task<long> WriteAllRecords()
    {
        using var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, _header, _records);
        return stream.Length;
    }
}