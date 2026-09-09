using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Sam;

internal static class SamTestData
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

    public static Task<SamHeader> ReadHeaderAsync(string text, CancellationToken cancellationToken = default) =>
        SamReader.ReadHeaderAsync(ToStream(text), cancellationToken);

    public static async Task<List<SamRecord>> ReadAllAsync(string text, CancellationToken cancellationToken = default)
    {
        var records = new List<SamRecord>();
        await foreach (var record in SamReader.ReadAsync(ToStream(text), cancellationToken))
        {
            records.Add(record);
        }

        return records;
    }

    public static async Task<List<SamRecord>> WriterRoundTripAsync(string text, CancellationToken cancellationToken = default)
    {
        var stream = new MemoryStream();
        var header = await SamReader.ReadHeaderAsync(ToStream(text), cancellationToken);
        var records = await ReadAllAsync(text, cancellationToken);
        await SamWriter.WriteAsync(stream, header, records, cancellationToken);
        stream.Position = 0;
        return await ReadAllAsync(Encoding.UTF8.GetString(stream.ToArray()), cancellationToken);
    }

    public static string WriteAll(SamHeader header, IEnumerable<SamRecord> records)
    {
        var stream = new MemoryStream();
        SamWriter.WriteAsync(stream, header, records, new CancellationToken()).GetAwaiter().GetResult();
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public const string Sequence10 = "ACGTACGTAC";
    public const string Quality10 = "IIIIIIIIII";
    public const string Sequence20 = "ACGTACGTACGTACGTACGT";
    public const string Quality20 = "IIIIIIIIIIIIIIIIIIII";

    public const string StandardHeader =
        "@HD\tVN:1.6\tSO:coordinate\n" +
        "@SQ\tSN:chr1\tLN:249250621\tAS:GRCh37\n" +
        "@SQ\tSN:chr2\tLN:243199373\n" +
        "@RG\tID:sample1\tSM:NA00001\tPL:ILLUMINA\n" +
        "@PG\tID:bwa\tVN:0.7.17\tCL:bwa mem\n" +
        "@CO\tThis is a test fixture comment.\n" +
        "@DL\tAn unknown header line preserved verbatim.\n";

    public const string StandardRecords =
        "READ01\t99\tchr1\t10000\t60\t10M\t=\t10200\t200\tACGTACGTAC\tIIIIIIIIII\tNM:i:0\tRG:Z:sample1\n" +
        "READ01\t147\tchr1\t10200\t60\t10M\t=\t10000\t-200\tACGTACGTAC\tIIIIIIIIII\tNM:i:1\n" +
        "READ02\t4\t*\t0\t0\t*\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\n" +
        "READ03\t73\tchr1\t15000\t0\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\tNM:i:3\n" +
        "READ04\t256\tchr1\t20000\t30\t10M\t=\t0\t0\tACGTACGTAC\tIIIIIIIIII\tAS:f:3.5\n" +
        "READ05\t2064\tchr1\t30000\t20\t5S5M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\tSA:Z:chr1,31000,+,5M,0,0\n" +
        "READ06\t0\tchr2\t50000\t60\t10M10N10M\t*\t0\t0\tACGTACGTACGTACGTACGT\tIIIIIIIIIIIIIIIIIIII\n" +
        "READ07\t4\t*\t0\t0\t*\t*\t0\t0\t*\t*\n" +
        "READ08\t0\tchr1\t40000\t60\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\tNM:i:0\tYY:A:R\tZZ:B:c,1,2,-3\tWW:B:i,10,20\tVV:B:f,1.5,2.5\tXX:H:0A1B\n";

    public const string StandardSam = StandardHeader + StandardRecords;

    public const string HeaderlessRecords =
        "READ01\t0\tchr1\t10000\t60\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\n" +
        "READ02\t4\t*\t0\t0\t*\t*\t0\t0\t*\t*\n";
}