using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Vcf;

internal static class VcfTestData
{
    public static MemoryStream ToStream(string text) =>
        new(Encoding.UTF8.GetBytes(text));

    public static MemoryStream ToGzipStream(string text)
    {
        var stream = new MemoryStream();
        using (var gzip = new GZipStream(stream, CompressionMode.Compress, leaveOpen: true))
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            gzip.Write(bytes, 0, bytes.Length);
        }

        stream.Position = 0;
        return stream;
    }

    public static Task<VcfHeader> ReadHeaderAsync(string text, CancellationToken cancellationToken = default) =>
        VcfReader.ReadHeaderAsync(ToStream(text), cancellationToken);

    public static async Task<List<VcfRecord>> ReadAllAsync(string text, CancellationToken cancellationToken = default)
    {
        var records = new List<VcfRecord>();
        await foreach (var record in VcfReader.ReadAsync(ToStream(text), cancellationToken))
        {
            records.Add(record);
        }

        return records;
    }

    public static async Task<List<VcfRecord>> WriterRoundTripAsync(string text, CancellationToken cancellationToken = default)
    {
        var stream = new MemoryStream();
        var header = await VcfReader.ReadHeaderAsync(ToStream(text), cancellationToken);
        var records = await ReadAllAsync(text, cancellationToken);
        await VcfWriter.WriteAsync(stream, header, records, cancellationToken);
        stream.Position = 0;
        return await ReadAllAsync(StreamToString(stream), cancellationToken);
    }

    private static string StreamToString(MemoryStream stream) =>
        Encoding.UTF8.GetString(stream.ToArray());

    public const string StandardHeader =
        "##fileformat=VCFv4.2\n" +
        "##FILTER=<ID=LowQual,Description=\"Low quality\">\n" +
        "##INFO=<ID=DP,Number=1,Type=Integer,Description=\"Total Depth\">\n" +
        "##INFO=<ID=AF,Number=A,Type=Float,Description=\"Allele Frequency\">\n" +
        "##INFO=<ID=DB,Number=0,Type=Flag,Description=\"dbSNP membership, may be multiple entries, separated by ','\">\n" +
        "##INFO=<ID=SOMATIC,Number=0,Type=Flag,Description=\"Somatic event\">\n" +
        "##INFO=<ID=NS,Number=1,Type=Integer,Description=\"Number of Samples With Data\">\n" +
        "##FORMAT=<ID=GT,Number=1,Type=String,Description=\"Genotype\">\n" +
        "##FORMAT=<ID=DP,Number=1,Type=Integer,Description=\"Read Depth\">\n" +
        "##FORMAT=<ID=AD,Number=R,Type=Integer,Description=\"Allelic depths\">\n" +
        "##FORMAT=<ID=GQ,Number=1,Type=Integer,Description=\"Genotype Quality\">\n" +
        "##contig=<ID=chr1,length=249250621>\n" +
        "##contig=<ID=chr2,length=243199373>\n" +
        "##custom=An untyped meta line with = signs and \"quotes\"\n" +
        "#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\tFORMAT\tNA00001\tNA00002\n";

    public const string StandardGenesisRecords =
        "chr1\t10001\trs145\tA\tG\t50\tq10\tDP=25;AF=0.5;DB;NS=2\tGT:GQ:DP\t0/1:35:25\t0/0:99:20\n" +
        "chr1\t10002\t.\tC\tA,C\t.\tPASS\tAF=0.3,0.1;SOMATIC\tGT\t0|2\t1\n" +
        "chr1\t10003\trsX;rsY\tG\tGTT\t12.5\tLowQual\tDP=.\tGT:DP\t./.:5\t0/1:.\n" +
        "chr1\t10004\t.\tT\t<DEL>\t.\tq10;PASS\tXX=ab,cd\tGT\t0/1\t.\n" +
        "chr1\t10005\t.\tG\t.\t.\tPASS\t.\tGT\t0/0\t0\n";

    public const string StandardHeaderNoSamples =
        "##fileformat=VCFv4.2\n" +
        "##INFO=<ID=DP,Number=1,Type=Integer,Description=\"Total Depth\">\n" +
        "#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n";

    public const string StandardVcf = StandardHeader + StandardGenesisRecords;
}