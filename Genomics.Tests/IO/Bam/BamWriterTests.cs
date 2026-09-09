using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
using Xunit;

public class BamWriterTests
{
    [Fact]
    public async Task WritesHeaderOnly()
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(TestContext.Current.CancellationToken);
        using var stream = new MemoryStream();
        await BamWriter.WriteHeaderAsync(stream, header, TestContext.Current.CancellationToken);

        Assert.True(stream.Length > 0);
        stream.Position = 0;
        var magic = new byte[4];
        stream.Read(magic, 0, 4);
        Assert.Equal(0x1F, magic[0]);
        Assert.Equal(0x8B, magic[1]);
        Assert.Equal(0x08, magic[2]);
        Assert.Equal(0x04, magic[3]);
    }

    [Fact]
    public async Task WritesHeaderAndRecords()
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(TestContext.Current.CancellationToken);
        var records = await BamTestData.CreateStandardRecordsAsync(TestContext.Current.CancellationToken);
        using var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, header, records, TestContext.Current.CancellationToken);

        Assert.True(stream.Length > 0);
    }

    [Fact]
    public async Task FirstBlockDecompressesToBamMagic()
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(TestContext.Current.CancellationToken);
        using var stream = new MemoryStream();
        await BamWriter.WriteAsync(stream, header, new SamRecord[0], TestContext.Current.CancellationToken);

        stream.Position = 0;
        using var bgzfReader = new BgzfReader(stream);
        var block = await bgzfReader.ReadNextBlockAsync(TestContext.Current.CancellationToken);
        Assert.NotNull(block);
        Assert.Equal(0x42, block!.Value.DecompressedData[0]);
        Assert.Equal(0x41, block.Value.DecompressedData[1]);
        Assert.Equal(0x4D, block.Value.DecompressedData[2]);
        Assert.Equal(0x01, block.Value.DecompressedData[3]);
    }
}
