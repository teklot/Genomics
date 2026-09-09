using System;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Sam;
using Xunit;

public class SamHeaderTests
{
    [Fact]
    public async Task ParsesVersionAndSortOrder()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(1, header.Version?.Major);
        Assert.Equal(6, header.Version?.Minor);
        Assert.Equal(SamSortOrder.Coordinate, header.SortOrder);
    }

    [Fact]
    public async Task ParsesSequences()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(2, header.Sequences.Count);
        Assert.Equal("chr1", header.Sequences[0].Name);
        Assert.Equal(249250621, header.Sequences[0].Length);
        Assert.Equal("chr2", header.Sequences[1].Name);
        Assert.Equal(243199373, header.Sequences[1].Length);
    }

    [Fact]
    public async Task ParsesExtraSequenceTags()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal("GRCh37", header.Sequences[0].Fields[0].Value);
    }

    [Fact]
    public async Task ParsesReadGroups()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        var group = Assert.Single(header.ReadGroups);
        Assert.Equal("sample1", group.Id);
        Assert.Equal("NA00001", group.Fields[1].Value);
    }

    [Fact]
    public async Task ParsesPrograms()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        var program = Assert.Single(header.Programs);
        Assert.Equal("bwa", program.Id);
        Assert.Equal("0.7.17", program.Fields[1].Value);
    }

    [Fact]
    public async Task ParsesCommentsAndCustomLines()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(new[] { "This is a test fixture comment." }, header.Comments);
        Assert.Equal(new[] { "@DL\tAn unknown header line preserved verbatim." }, header.CustomLines);
    }

    [Fact]
    public async Task FindSequenceLocatesEntries()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Same(header.Sequences[0], header.FindSequence("chr1"));
        Assert.Null(header.FindSequence("chrX"));
    }

    [Fact]
    public async Task HeaderWithoutEmbeddedRecordTextRendersBack()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(SamTestData.StandardHeader, header.ToString());
    }

    [Fact]
    public async Task HeaderWithoutHdIsUnknownOrder()
    {
        var header = await SamTestData.ReadHeaderAsync("@SQ\tSN:chr1\tLN:1000\n", TestContext.Current.CancellationToken);

        Assert.Null(header.Version);
        Assert.Equal(SamSortOrder.Unknown, header.SortOrder);
        Assert.Single(header.Sequences);
    }

    [Fact]
    public async Task EmptyHeaderForMissingHeaderBlock()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.HeaderlessRecords, TestContext.Current.CancellationToken);

        Assert.True(header.Equals(SamHeader.Empty));
        Assert.Equal(SamSortOrder.Unknown, header.SortOrder);
    }

    [Fact]
    public async Task HeadersAreEqualByContent()
    {
        var a = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);
        var b = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public async Task HeadersDifferOnSequences()
    {
        var a = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);
        var b = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader.Replace("LN:243199373", "LN:243199374"), TestContext.Current.CancellationToken);

        Assert.NotEqual(a, b);
    }

    [Fact]
    public async Task HeadersDifferOnComments()
    {
        var a = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);
        var b = await SamTestData.ReadHeaderAsync(SamTestData.StandardHeader.Replace("This is a test fixture comment.", "Other comment."), TestContext.Current.CancellationToken);

        Assert.NotEqual(a, b);
    }

    [Fact]
    public async Task MalformedHeaderLineFails()
    {
        var ex = await Assert.ThrowsAsync<GenomicsFormatException>(
            () => SamTestData.ReadHeaderAsync("@HD\tVN\n", TestContext.Current.CancellationToken));

        Assert.Contains("malformed field", ex.Message);
    }

    [Fact]
    public void EmptyHeaderIsAlwaysAvailable()
    {
        Assert.Empty(SamHeader.Empty.Sequences);
        Assert.Null(SamHeader.Empty.FindSequence("chr1"));
        Assert.Equal("", SamHeader.Empty.ToString());
    }
}