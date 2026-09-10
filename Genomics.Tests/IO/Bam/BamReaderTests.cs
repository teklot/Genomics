using System.IO;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
using Genomics.Sequencing;
using Xunit;

public class BamReaderTests
{
    [Fact]
    public async Task ReadsAllRecordsFromSyntheticBam()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var records = new System.Collections.Generic.List<SamRecord>();
        await foreach (var record in BamReader.ReadAsync(stream, TestContext.Current.CancellationToken))
        {
            records.Add(record);
        }

        Assert.Equal(9, records.Count);
    }

    [Fact]
    public async Task OpenAsyncReadsTempFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"test_{System.Guid.NewGuid():N}.bam");
        try
        {
            using (var writeStream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken))
            {
                await File.WriteAllBytesAsync(path, writeStream.ToArray(), TestContext.Current.CancellationToken);
            }

            var records = new System.Collections.Generic.List<SamRecord>();
            await foreach (var record in BamReader.OpenAsync(path, TestContext.Current.CancellationToken))
            {
                records.Add(record);
            }

            Assert.Equal(9, records.Count);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task ReadsEmptyBamHeaderOnly()
    {
        var header = BamHeader.Empty;
        using var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, header, new SamRecord[0], TestContext.Current.CancellationToken);
        stream.Position = 0;

        var bamHeader = await BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        Assert.Empty(bamHeader.Sequences);
    }

    [Fact]
    public async Task RejectsCorruptMagic()
    {
        using var stream = new MemoryStream();
        stream.Write(new byte[] { 0xDE, 0xAD, 0xBE, 0xEF }, 0, 4);
        stream.Position = 0;

        await Assert.ThrowsAsync<GenomicsFormatException>(() => BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadAsyncFromVirtualOffsetReturnsRemainingRecords()
    {
        var ct = TestContext.Current.CancellationToken;
        var allRecords = await BamTestData.CreateStandardRecordsAsync(ct);
        BamVirtualOffset record3Start;
        using (var probe = await BamTestData.CreateSyntheticBamAsync(ct))
        {
            record3Start = await GetRecordStartOffsetAsync(probe, 3, ct);
        }

        using var stream = await BamTestData.CreateSyntheticBamAsync(ct);
        var header = await BamReader.ReadHeaderAsync(stream, ct);

        var records = new System.Collections.Generic.List<SamRecord>();
        await foreach (var record in BamReader.ReadAsync(stream, header, record3Start, ct))
        {
            records.Add(record);
        }

        Assert.Equal(6, records.Count);
        for (var i = 0; i < records.Count; i++)
        {
            Assert.Equal(allRecords[i + 3].QName, records[i].QName);
        }
    }

    [Fact]
    public async Task OpenAsyncFromVirtualOffsetReturnsRemainingRecords()
    {
        var ct = TestContext.Current.CancellationToken;
        BamVirtualOffset record6Start;
        using (var probe = await BamTestData.CreateSyntheticBamAsync(ct))
        {
            record6Start = await GetRecordStartOffsetAsync(probe, 6, ct);
        }

        var path = Path.Combine(Path.GetTempPath(), $"test_{System.Guid.NewGuid():N}.bam");
        try
        {
            using (var writeStream = await BamTestData.CreateSyntheticBamAsync(ct))
            {
                await File.WriteAllBytesAsync(path, writeStream.ToArray(), ct);
            }

            var header = await BamReader.OpenHeaderAsync(path, ct);
            var records = new System.Collections.Generic.List<SamRecord>();
            await foreach (var record in BamReader.OpenAsync(path, header, record6Start, ct))
            {
                records.Add(record);
            }

            Assert.Equal(3, records.Count);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task ReadAsyncFromVirtualOffsetRejectsNullHeader()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        Assert.Throws<System.ArgumentNullException>(
            () => BamReader.ReadAsync(stream, null!, new BamVirtualOffset(0, 0), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadAsyncFromIntraBlockOffsetAcrossBlocks()
    {
        var ct = TestContext.Current.CancellationToken;
        using var stream = await CreateMultiBlockBamAsync(ct);
        var header = await BamReader.ReadHeaderAsync(stream, ct);
        stream.Position = 0;

        var seek = await GetRecordStartOffsetAsync(stream, 500, ct);

        var qNames = new System.Collections.Generic.List<string>();
        await foreach (var record in BamReader.ReadAsync(stream, header, seek, ct))
        {
            qNames.Add(record.QName);
        }

        Assert.Equal(500, qNames.Count);
        for (var i = 0; i < qNames.Count; i++)
        {
            Assert.Equal($"READ{i + 500:D4}", qNames[i]);
        }
    }

    private static async Task<MemoryStream> CreateMultiBlockBamAsync(System.Threading.CancellationToken ct)
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(ct);
        const int recordCount = 1000;
        var sequence = new string('A', 400);
        var quality = new string('I', 400);
        var records = new System.Collections.Generic.List<SamRecord>(recordCount);
        for (var i = 0; i < recordCount; i++)
        {
            records.Add(new SamRecord(
                $"READ{i:D4}",
                SamFlag.None,
                "chr1",
                1000 + i,
                60,
                Cigar.Parse("400M"),
                "*",
                0,
                0,
                sequence,
                new QualityScores(quality),
                System.Array.Empty<SamTag>()));
        }

        var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, header, records, ct);
        stream.Position = 0;

        var blockCount = 0;
        using (var bgzf = new BgzfReader(stream))
        {
            while ((await bgzf.ReadNextBlockAsync(ct)) is { })
            {
                blockCount++;
            }
        }

        stream.Position = 0;
        Assert.True(blockCount > 3, $"Expected the fixture to span multiple blocks, got {blockCount}.");
        return stream;
    }

    private static async Task<BamVirtualOffset> GetRecordStartOffsetAsync(Stream stream, int recordIndex, System.Threading.CancellationToken ct)
    {
        using var bgzf = new BgzfReader(stream);
        var recordSeen = -1;
        while (true)
        {
            var block = await bgzf.ReadNextBlockAsync(ct);
            if (block is null)
            {
                break;
            }

            var data = block.Value.DecompressedData;
            var len = block.Value.DecompressedSize;
            var blockStart = block.Value.BlockStartOffset;
            var pos = 0;
            while (pos + 4 <= len)
            {
                var size = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(pos, 4));
                if (size <= 0 || pos + 4 + size > len)
                {
                    break;
                }

                recordSeen++;
                if (recordSeen == recordIndex)
                {
                    return new BamVirtualOffset(blockStart, pos);
                }

                pos += 4 + size;
            }
        }

        throw new System.InvalidOperationException($"Record {recordIndex} not found.");
    }
}
