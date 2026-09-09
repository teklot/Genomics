using System.IO;
using System.Text;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Xunit;

public class BgzfBlockTests
{
    [Fact]
    public void ConstructsFromRawBytes()
    {
        var compressed = new byte[] { 1, 2, 3 };
        var decompressed = new byte[] { 4, 5, 6, 7 };
        var block = new BgzfBlock(100, compressed, decompressed, 4);

        Assert.Equal(100, block.BlockStartOffset);
        Assert.Equal(compressed, block.CompressedData);
        Assert.Equal(decompressed, block.DecompressedData);
        Assert.Equal(4, block.DecompressedSize);
    }

    [Fact]
    public async Task WriterProducesValidBgzfBlocks()
    {
        var ct = TestContext.Current.CancellationToken;
        var data = new byte[] { 0x42, 0x41, 0x4D, 0x01, 0x08, 0x00, 0x00, 0x00 };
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
        for (var i = 0; i < data.Length; i++)
        {
            Assert.Equal(data[i], block.Value.DecompressedData[i]);
        }

        var eof = await reader.ReadNextBlockAsync(ct);
        Assert.NotNull(eof);
        Assert.Equal(0, eof.Value.DecompressedSize);
    }
}
