using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam;
using Xunit;

public class BgzfReaderWriterTests
{
    [Fact]
    public async Task RoundTripsSingleBlock()
    {
        var ct = TestContext.Current.CancellationToken;
        var data = Encoding.UTF8.GetBytes("Hello BGZF");
        using var stream = new MemoryStream();
        using (var writer = new BgzfWriter(stream))
        {
            await writer.WriteBlockAsync(data, 0, data.Length, ct);
            await writer.FinalizeAsync(ct);
        }

        stream.Position = 0;
        using var reader = new BgzfReader(stream);
        var block = await reader.ReadNextBlockAsync(ct);

        Assert.NotNull(block);
        Assert.Equal(data.Length, block.Value.DecompressedSize);
        Assert.Equal(data, block.Value.DecompressedData.AsSpan(0, data.Length).ToArray());
    }

    [Fact]
    public async Task RoundTripsMultipleBlocks()
    {
        var ct = TestContext.Current.CancellationToken;
        var data1 = Encoding.UTF8.GetBytes("Block one content here");
        var data2 = Encoding.UTF8.GetBytes("Block two content here");
        using var stream = new MemoryStream();
        using (var writer = new BgzfWriter(stream))
        {
            await writer.WriteBlockAsync(data1, 0, data1.Length, ct);
            await writer.WriteBlockAsync(data2, 0, data2.Length, ct);
            await writer.FinalizeAsync(ct);
        }

        stream.Position = 0;
        using var reader = new BgzfReader(stream);
        var block1 = await reader.ReadNextBlockAsync(ct);
        var block2 = await reader.ReadNextBlockAsync(ct);
        var eof = await reader.ReadNextBlockAsync(ct);

        Assert.NotNull(block1);
        Assert.NotNull(block2);
        Assert.NotNull(eof);
        Assert.Equal(0, eof.Value.DecompressedSize);
        Assert.Equal(data1.Length, block1.Value.DecompressedSize);
        Assert.Equal(data2.Length, block2.Value.DecompressedSize);
    }

    [Fact]
    public async Task HandlesEmptyInput()
    {
        var ct = TestContext.Current.CancellationToken;
        using var stream = new MemoryStream();
        using (var writer = new BgzfWriter(stream))
        {
            await writer.FinalizeAsync(ct);
        }

        stream.Position = 0;
        using var reader = new BgzfReader(stream);
        var block = await reader.ReadNextBlockAsync(ct);

        Assert.NotNull(block);
        Assert.Equal(0, block.Value.DecompressedSize);
    }

    [Fact]
    public async Task RejectsCorruptCrc32()
    {
        var ct = TestContext.Current.CancellationToken;
        var data = Encoding.UTF8.GetBytes("test");
        using var stream = new MemoryStream();
        using (var writer = new BgzfWriter(stream))
        {
            await writer.WriteBlockAsync(data, 0, data.Length, ct);
        }

        var bytes = stream.ToArray();
        bytes[bytes.Length - 5] ^= 0xFF;

        using var corruptStream = new MemoryStream(bytes);
        using var reader = new BgzfReader(corruptStream);

        await Assert.ThrowsAsync<GenomicsFormatException>(() => reader.ReadNextBlockAsync(ct).AsTask());
    }

    [Fact]
    public async Task ReadExactlySpansBlockBoundary()
    {
        var ct = TestContext.Current.CancellationToken;
        var data1 = new byte[] { 1, 2, 3, 4, 5 };
        var data2 = new byte[] { 6, 7, 8, 9, 10 };
        using var stream = new MemoryStream();
        using (var writer = new BgzfWriter(stream))
        {
            await writer.WriteBlockAsync(data1, 0, data1.Length, ct);
            await writer.WriteBlockAsync(data2, 0, data2.Length, ct);
            await writer.FinalizeAsync(ct);
        }

        stream.Position = 0;
        using var reader = new BgzfReader(stream);
        var buffer = new byte[10];
        var read = await reader.ReadExactlyAsync(buffer, 0, 10, ct);

        Assert.Equal(10, read);
        Assert.Equal(1, buffer[0]);
        Assert.Equal(5, buffer[4]);
        Assert.Equal(6, buffer[5]);
        Assert.Equal(10, buffer[9]);
    }

    [Fact]
    public async Task CurrentVirtualOffsetTracksBlockStarts()
    {
        var ct = TestContext.Current.CancellationToken;
        var data1 = new byte[] { 1, 2, 3 };
        var data2 = new byte[] { 4, 5, 6 };
        using var stream = new MemoryStream();
        using (var writer = new BgzfWriter(stream))
        {
            await writer.WriteBlockAsync(data1, 0, data1.Length, ct);
            await writer.WriteBlockAsync(data2, 0, data2.Length, ct);
            await writer.FinalizeAsync(ct);
        }

        stream.Position = 0;
        using var reader = new BgzfReader(stream);

        var block1 = await reader.ReadNextBlockAsync(ct);
        var afterBlock1 = reader.CurrentVirtualOffset;
        Assert.Equal(new BamVirtualOffset(reader.Position, 0), afterBlock1);

        var block2 = await reader.ReadNextBlockAsync(ct);
        Assert.NotNull(block2);
        Assert.Equal(new BamVirtualOffset(reader.Position, 0), reader.CurrentVirtualOffset);
        Assert.Equal(block2.Value.BlockStartOffset, afterBlock1.BlockStartOffset);
    }

    [Fact]
    public async Task SeekResumesAtBlockAndIntraBlockOffset()
    {
        var ct = TestContext.Current.CancellationToken;
        var data1 = Encoding.UTF8.GetBytes("AAAA");
        var data2 = Encoding.UTF8.GetBytes("BBBB");
        var data3 = Encoding.UTF8.GetBytes("CCCC");
        using var stream = new MemoryStream();
        using (var writer = new BgzfWriter(stream))
        {
            await writer.WriteBlockAsync(data1, 0, data1.Length, ct);
            await writer.WriteBlockAsync(data2, 0, data2.Length, ct);
            await writer.WriteBlockAsync(data3, 0, data3.Length, ct);
            await writer.FinalizeAsync(ct);
        }

        stream.Position = 0;
        using var reader = new BgzfReader(stream);
        await reader.ReadNextBlockAsync(ct);

        var block2Start = reader.CurrentVirtualOffset;
        await reader.SeekAsync(block2Start, ct);
        var block2 = await reader.ReadNextBlockAsync(ct);
        Assert.NotNull(block2);

        Assert.Equal(data2, block2.Value.DecompressedData.AsSpan(0, block2.Value.DecompressedSize).ToArray());

        var block3Start = reader.CurrentVirtualOffset;
        await reader.SeekAsync(new BamVirtualOffset(block3Start.BlockStartOffset, 2), ct);
        var block3 = await reader.ReadNextBlockAsync(ct);
        Assert.NotNull(block3);

        Assert.Equal(2, block3.Value.DecompressedSize);
        Assert.Equal(data3.AsSpan(2).ToArray(), block3.Value.DecompressedData.AsSpan(0, 2).ToArray());
    }
}
