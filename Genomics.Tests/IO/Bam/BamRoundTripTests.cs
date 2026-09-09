using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
using Xunit;

public class BamRoundTripTests
{
    [Fact]
    public async Task SamToBamToSamRoundTripsAllRecords()
    {
        var result = await BamTestData.BamRoundTripAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);
        var original = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);

        Assert.Equal(original.Count, result.Count);
        for (var i = 0; i < original.Count; i++)
        {
            Assert.Equal(original[i].QName, result[i].QName);
            Assert.Equal(original[i].Flag, result[i].Flag);
            Assert.Equal(original[i].RName, result[i].RName);
            Assert.Equal(original[i].Pos, result[i].Pos);
            Assert.Equal(original[i].MapQ, result[i].MapQ);
            Assert.Equal(original[i].RNext, result[i].RNext);
            Assert.Equal(original[i].PNext, result[i].PNext);
            Assert.Equal(original[i].TLen, result[i].TLen);
            Assert.Equal(original[i].Sequence, result[i].Sequence);
        }
    }

    [Fact]
    public async Task HeaderRoundTripsVersionSortOrderSequences()
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(TestContext.Current.CancellationToken);
        var records = await BamTestData.CreateStandardRecordsAsync(TestContext.Current.CancellationToken);

        using var stream = new System.IO.MemoryStream();
        await BamWriter.WriteAsync(stream, header, records, TestContext.Current.CancellationToken);
        stream.Position = 0;

        var bamHeader = await BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);

        Assert.Equal(header.SamHeader.Version?.ToString(), bamHeader.SamHeader.Version?.ToString());
        Assert.Equal(header.SamHeader.SortOrder, bamHeader.SamHeader.SortOrder);
        Assert.Equal(header.SamHeader.Sequences.Count, bamHeader.SamHeader.Sequences.Count);
        Assert.Equal(header.SamHeader.ReadGroups.Count, bamHeader.SamHeader.ReadGroups.Count);
    }

    [Fact]
    public async Task UnmappedReadsSurviveRoundTrip()
    {
        var samText = "@SQ\tSN:chr1\tLN:1000\nREAD01\t4\t*\t0\t0\t*\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\n";
        var result = await BamTestData.BamRoundTripAsync(samText, TestContext.Current.CancellationToken);

        Assert.Single(result);
        Assert.True(result[0].Flag.IsReadUnmapped());
        Assert.Equal("*", result[0].RName);
    }

    [Fact]
    public async Task PairedReadsWithEqualRnext()
    {
        var samText = "@SQ\tSN:chr1\tLN:1000\nREAD01\t99\tchr1\t100\t60\t10M\t=\t200\t100\tACGTACGTAC\tIIIIIIIIII\n";
        var result = await BamTestData.BamRoundTripAsync(samText, TestContext.Current.CancellationToken);

        Assert.Single(result);
        Assert.Equal("=", result[0].RNext);
        Assert.Equal(200, result[0].PNext);
    }

    [Fact]
    public async Task AllTagTypesSurviveRoundTrip()
    {
        var samText = "@SQ\tSN:chr1\tLN:1000\nREAD01\t0\tchr1\t100\t60\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\tNM:i:42\tRG:Z:sample1\tAS:f:3.5\tYY:A:R\tXX:H:0A1B\n";
        var result = await BamTestData.BamRoundTripAsync(samText, TestContext.Current.CancellationToken);

        Assert.Single(result);
        Assert.Equal(5, result[0].Tags.Count);

        var nm = result[0].Tags.First(t => t.Name == "NM");
        Assert.Equal(42, nm.Value.GetInteger());

        var rg = result[0].Tags.First(t => t.Name == "RG");
        Assert.Equal("sample1", rg.Value.GetString());

        var yy = result[0].Tags.First(t => t.Name == "YY");
        Assert.Equal('R', yy.Value.GetCharacter());
    }
}
