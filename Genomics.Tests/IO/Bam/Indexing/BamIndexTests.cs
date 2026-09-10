using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;
using Genomics.IO.Sam;
using Xunit;

public class BamIndexTests
{
    [Fact]
    public async Task BuildAsyncAssignsBinPerMappedRecord()
    {
        var ct = TestContext.Current.CancellationToken;
        using var stream = await BamTestData.CreateSyntheticBamAsync(ct);
        var header = await BamReader.ReadHeaderAsync(stream, ct);
        stream.Position = 0;

        var index = await BamIndexBuilder.BuildAsync(stream, header, ct);

        var records = await ReadRecordsAsync(await BamTestData.CreateSyntheticBamAsync(ct), ct);
        var mapped = records.Where(r => !r.Flag.IsReadUnmapped() && r.Pos > 0 && r.Cigar is not null).ToArray();
        Assert.Equal(7, mapped.Length);

        foreach (var record in mapped)
        {
            var tid = header.Sequences.ToList().FindIndex(s => s.Name == record.RName);
            Assert.True(tid >= 0);
            var bin = BamEncoding.Reg2Bin(record.Pos - 1, record.Pos - 1 + Math.Max(1, record.Cigar!.ReferenceLength));
            Assert.Contains(index.References[tid].Bins, b => b.Number == bin);
        }
    }

    [Fact]
    public async Task BuildAsyncSkipsUnmappedRecords()
    {
        var ct = TestContext.Current.CancellationToken;
        using var stream = await BamTestData.CreateSyntheticBamAsync(ct);
        var header = await BamReader.ReadHeaderAsync(stream, ct);
        stream.Position = 0;

        var index = await BamIndexBuilder.BuildAsync(stream, header, ct);

        var mappedOffsets = new HashSet<BamVirtualOffset>();
        using (var probe = await BamTestData.CreateSyntheticBamAsync(ct))
        {
            await foreach (var span in BamRecordSpanScanner.ScanAsync(probe, ct))
            {
                if (!span.IsUnmapped && span.RefId >= 0 && span.StartPos >= 0)
                {
                    mappedOffsets.Add(span.Start);
                    mappedOffsets.Add(span.End);
                }
            }
        }

        foreach (var reference in index.References)
        {
            foreach (var bin in reference.Bins)
            {
                foreach (var chunk in bin.Chunks)
                {
                    Assert.Contains(chunk.Begin, mappedOffsets);
                    Assert.Contains(chunk.End, mappedOffsets);
                }
            }
        }

        foreach (var vo in index.References.SelectMany(r => r.LinearIntervals))
        {
            if (vo != default)
            {
                Assert.Contains(vo, mappedOffsets);
            }
        }
    }

    [Fact]
    public async Task BuildAsyncFillsLinearIntervals()
    {
        var ct = TestContext.Current.CancellationToken;
        using var stream = await BamTestData.CreateSyntheticBamAsync(ct);
        var header = await BamReader.ReadHeaderAsync(stream, ct);
        stream.Position = 0;

        var index = await BamIndexBuilder.BuildAsync(stream, header, ct);

        Assert.Equal((249250621 >> 14) + 1, index.References[0].LinearIntervals.Count);
        Assert.Equal((243199373 >> 14) + 1, index.References[1].LinearIntervals.Count);

        var firstMappedPerRef = new Dictionary<int, (int Interval, BamVirtualOffset Start)>();
        using var probe = await BamTestData.CreateSyntheticBamAsync(ct);
        await foreach (var span in BamRecordSpanScanner.ScanAsync(probe, ct))
        {
            if (span.IsUnmapped || span.RefId < 0 || span.StartPos < 0)
            {
                continue;
            }

            if (!firstMappedPerRef.ContainsKey(span.RefId))
            {
                firstMappedPerRef[span.RefId] = (span.StartPos >> 14, span.Start);
            }
        }

        foreach (var pair in firstMappedPerRef)
        {
            Assert.Equal(pair.Value.Start, index.References[pair.Key].LinearIntervals[pair.Value.Interval]);
        }
    }

    [Fact]
    public async Task CodecRoundTripsModel()
    {
        var ct = TestContext.Current.CancellationToken;
        using var stream = await BamTestData.CreateSyntheticBamAsync(ct);
        var header = await BamReader.ReadHeaderAsync(stream, ct);
        stream.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(stream, header, ct);

        using var buffer = new MemoryStream();
        BamIndexCodec.Write(buffer, index);
        buffer.Position = 0;
        var decoded = BamIndexCodec.Read(buffer);

        AssertIndexesEqual(index, decoded);
        BamIndexCodec.Validate(decoded);
    }

    [Fact]
    public async Task BamIndexFileRoundTripsSidecar()
    {
        var ct = TestContext.Current.CancellationToken;
        var path = Path.Combine(Path.GetTempPath(), $"test_{System.Guid.NewGuid():N}.bam");
        try
        {
            using (var stream = await BamTestData.CreateSyntheticBamAsync(ct))
            {
                await File.WriteAllBytesAsync(path, stream.ToArray(), ct);
            }

            var header = await BamReader.OpenHeaderAsync(path, ct);
            var index = await BamIndexBuilder.BuildAsync(path, header, ct);
            await BamIndexFile.WriteAsync(path, index, ct);

            var decoded = await BamIndexFile.ReadAsync(path, ct);
            AssertIndexesEqual(index, decoded);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            if (File.Exists(BamIndexFile.GetIndexPath(path)))
            {
                File.Delete(BamIndexFile.GetIndexPath(path));
            }
        }
    }

    [Fact]
    public void ReadRejectsBadMagic()
    {
        using var stream = new MemoryStream(new byte[] { 0x42, 0x41, 0x49, 0x00, 0x00, 0x00, 0x00, 0x00 });
        Assert.Throws<GenomicsIndexException>(() => BamIndexCodec.Read(stream));
    }

    private static async Task<List<SamRecord>> ReadRecordsAsync(Stream stream, System.Threading.CancellationToken ct)
    {
        var records = new List<SamRecord>();
        await foreach (var record in BamReader.ReadAsync(stream, ct))
        {
            records.Add(record);
        }

        return records;
    }

    private static void AssertIndexesEqual(BamIndex expected, BamIndex actual)
    {
        Assert.Equal(expected.References.Count, actual.References.Count);
        for (var i = 0; i < expected.References.Count; i++)
        {
            var expRef = expected.References[i];
            var actRef = actual.References[i];

            Assert.Equal(expRef.Bins.Count, actRef.Bins.Count);
            for (var b = 0; b < expRef.Bins.Count; b++)
            {
                Assert.Equal(expRef.Bins[b].Number, actRef.Bins[b].Number);
                Assert.Equal(expRef.Bins[b].Chunks.Count, actRef.Bins[b].Chunks.Count);
                for (var c = 0; c < expRef.Bins[b].Chunks.Count; c++)
                {
                    Assert.Equal(expRef.Bins[b].Chunks[c], actRef.Bins[b].Chunks[c]);
                }
            }

            Assert.Equal(expRef.LinearIntervals.Count, actRef.LinearIntervals.Count);
            for (var k = 0; k < expRef.LinearIntervals.Count; k++)
            {
                Assert.Equal(expRef.LinearIntervals[k], actRef.LinearIntervals[k]);
            }
        }
    }
}