using System.IO;
using System.Text;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Genomics.IO.Vcf;

namespace Genomics.Benchmarks;

/// <summary>
/// Throughput and allocation for the strict streaming VCF reader: records
/// with typed INFO fields and two-sample FORMAT columns, and minimal
/// records without sample data.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
public class VcfReadBenchmark
{
    private MemoryStream _genotypedRecords = null!;
    private MemoryStream _minimalRecords = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _genotypedRecords = BuildHeader(withSamples: true);
        _minimalRecords = BuildHeader(withSamples: false);
    }

    [Benchmark]
    public Task<long> GenotypedRecords() => ConsumeAsync(_genotypedRecords);

    [Benchmark]
    public Task<long> MinimalRecords() => ConsumeAsync(_minimalRecords);

    private static async Task<long> ConsumeAsync(MemoryStream stream)
    {
        stream.Position = 0;
        long positions = 0;
        await foreach (var record in VcfReader.ReadAsync(stream))
        {
            positions += record.Position.OneBased;
        }

        return positions;
    }

    private static MemoryStream BuildHeader(bool withSamples)
    {
        var text = new StringBuilder();
        text.Append("##fileformat=VCFv4.2\n");
        text.Append("##INFO=<ID=DP,Number=1,Type=Integer,Description=\"Total Depth\">\n");
        text.Append("##INFO=<ID=AF,Number=A,Type=Float,Description=\"Allele Frequency\">\n");
        text.Append("##INFO=<ID=DB,Number=0,Type=Flag,Description=\"dbSNP membership\">\n");
        text.Append("##INFO=<ID=NS,Number=1,Type=Integer,Description=\"Number of Samples With Data\">\n");
        text.Append("##FORMAT=<ID=GT,Number=1,Type=String,Description=\"Genotype\">\n");
        text.Append("##FORMAT=<ID=DP,Number=1,Type=Integer,Description=\"Read Depth\">\n");
        text.Append("##FORMAT=<ID=AD,Number=R,Type=Integer,Description=\"Allelic depths\">\n");
        text.Append("##contig=<ID=chr1,length=249250621>\n");
        text.Append(withSamples
            ? "#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\tFORMAT\tNA00001\tNA00002\n"
            : "#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n");
        for (var i = 0; i < 50_000; i++)
        {
            var pos = 1000 + (i * 2);
            text.Append("chr1\t").Append(pos).Append("\trs").Append(i).Append("\tA\tG\t50\tPASS\tDP=25;AF=0.5;DB;NS=2");
            if (withSamples)
            {
                text.Append("\tGT:GQ:DP\t0/1:35:25\t0/0:99:20");
            }

            text.Append('\n');
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(text.ToString()));
    }
}