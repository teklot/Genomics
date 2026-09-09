using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Genomics.IO.Sam;

internal static class BamTestData
{
    public static async Task<BamHeader> CreateStandardBamHeaderAsync(CancellationToken cancellationToken = default)
    {
        var samHeader = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, cancellationToken);
        var sequences = new List<ReferenceSequence>(samHeader.Sequences.Count);
        foreach (var seq in samHeader.Sequences)
        {
            sequences.Add(new ReferenceSequence(seq.Name, (int)seq.Length));
        }

        return new BamHeader(samHeader, sequences);
    }

    public static async Task<List<SamRecord>> CreateStandardRecordsAsync(CancellationToken cancellationToken = default)
    {
        return await SamTestData.ReadAllAsync(SamTestData.StandardSam, cancellationToken).ConfigureAwait(false);
    }

    public static async Task<MemoryStream> CreateSyntheticBamAsync(CancellationToken cancellationToken = default)
    {
        var header = await CreateStandardBamHeaderAsync(cancellationToken);
        var records = await CreateStandardRecordsAsync(cancellationToken);
        var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, header, records, cancellationToken);
        stream.Position = 0;
        return stream;
    }

    public static async Task<List<SamRecord>> BamRoundTripAsync(string samText, CancellationToken cancellationToken = default)
    {
        var samHeader = await SamReader.ReadHeaderAsync(SamTestData.ToStream(samText), cancellationToken);
        var records = new List<SamRecord>();
        await foreach (var record in SamReader.ReadAsync(SamTestData.ToStream(samText), cancellationToken))
        {
            records.Add(record);
        }

        var sequences = new List<ReferenceSequence>(samHeader.Sequences.Count);
        foreach (var seq in samHeader.Sequences)
        {
            sequences.Add(new ReferenceSequence(seq.Name, (int)seq.Length));
        }

        var bamHeader = new BamHeader(samHeader, sequences);
        var bamStream = new MemoryStream();
        await BamWriter.WriteAsync(bamStream, bamHeader, records, cancellationToken);
        bamStream.Position = 0;

        var result = new List<SamRecord>();
        await foreach (var record in BamReader.ReadAsync(bamStream, cancellationToken))
        {
            result.Add(record);
        }

        return result;
    }
}
