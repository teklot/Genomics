using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Fastq;

internal static class FastqTestData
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

    public static async Task<List<FastqRecord>> ReadAllAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var records = new List<FastqRecord>();
        await foreach (var record in FastqReader.ReadAsync(stream, cancellationToken))
        {
            records.Add(record);
        }

        return records;
    }
}