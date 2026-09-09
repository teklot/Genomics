using System.IO;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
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
}
