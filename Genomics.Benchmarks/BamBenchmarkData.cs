using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
using Genomics.Sequencing;

namespace Genomics.Benchmarks;

/// <summary>
/// Shared fixtures for the BAM benchmarks: a realistic in-memory dataset of
/// 100 bp mapped reads used by the read, write, index, and region-query cases.
/// </summary>
internal static class BamBenchmarkData
{
    public const int ReadCount = 100_000;
    public const int QueryCount = 10_000;

    public static BamHeader CreateHeader()
    {
        var sequences = new List<ReferenceSequence>
        {
            new("chr1", 249_250_621),
        };
        return new BamHeader(SamHeader.Empty, sequences);
    }

    public static List<SamRecord> CreateRecords(int count)
    {
        var sequence = new string('A', 100);
        var quality = new QualityScores(new string('I', 100));
        var cigar = Cigar.Parse("100M");
        var tags = new List<SamTag> { new("NM", SamTagType.Integer, SamTagValue.Integer(0)) };

        var records = new List<SamRecord>(count);
        for (var i = 0; i < count; i++)
        {
            records.Add(new SamRecord(
                $"READ{i:00000}",
                SamFlag.None,
                "chr1",
                1_000 + (i * 10),
                60,
                cigar,
                "*",
                0,
                0,
                sequence,
                quality,
                tags));
        }

        return records;
    }

    public static async Task<byte[]> CreateBamBytesAsync(BamHeader header, List<SamRecord> records, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, header, records, cancellationToken);
        return stream.ToArray();
    }

    public static async Task<(byte[] Bam, BamHeader Header)> CreateSyntheticBamAsync(CancellationToken cancellationToken = default)
    {
        var header = CreateHeader();
        var records = CreateRecords(ReadCount);
        var bytes = await CreateBamBytesAsync(header, records, cancellationToken);
        return (bytes, header);
    }
}