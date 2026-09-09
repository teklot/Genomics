using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
using Xunit;

public class BamSamInteropTests
{
    [Fact]
    public async Task BamReadsAsSamWhenConverted()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var bamRecords = new List<SamRecord>();
        await foreach (var record in BamReader.ReadAsync(stream, TestContext.Current.CancellationToken))
        {
            bamRecords.Add(record);
        }

        var samRecords = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);

        Assert.Equal(samRecords.Count, bamRecords.Count);
        for (var i = 0; i < samRecords.Count; i++)
        {
            Assert.Equal(samRecords[i].QName, bamRecords[i].QName);
            Assert.Equal(samRecords[i].Flag, bamRecords[i].Flag);
            Assert.Equal(samRecords[i].RName, bamRecords[i].RName);
            Assert.Equal(samRecords[i].Pos, bamRecords[i].Pos);
            Assert.Equal(samRecords[i].Sequence, bamRecords[i].Sequence);
        }
    }

    [Fact]
    public async Task SamWritesAsBamThenReadsAsSam()
    {
        var ct = TestContext.Current.CancellationToken;
        var bamHeader = await BamTestData.CreateStandardBamHeaderAsync(ct);
        var samRecords = await SamTestData.ReadAllAsync(SamTestData.StandardSam, ct);

        var bamStream = new MemoryStream();
        await BamWriter.WriteAsync(bamStream, bamHeader, samRecords, ct);
        bamStream.Position = 0;

        var bamRecords = new List<SamRecord>();
        await foreach (var record in BamReader.ReadAsync(bamStream, ct))
        {
            bamRecords.Add(record);
        }

        Assert.Equal(samRecords.Count, bamRecords.Count);
    }
}
