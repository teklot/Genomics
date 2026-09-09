using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Genomics.IO.Sam;
using Xunit;

public class BamHeaderCodecTests
{
    [Fact]
    public async Task EncodesDecodesFullHeader()
    {
        var ct = TestContext.Current.CancellationToken;
        var header = await BamTestData.CreateStandardBamHeaderAsync(ct);
        var encoded = BamHeaderCodec.Encode(header.SamHeader, header.Sequences);

        using var stream = new MemoryStream(encoded);
        var (samHeader, sequences) = await BamHeaderCodec.DecodeAsync(stream, ct);

        Assert.Equal(header.SamHeader.Version?.ToString(), samHeader.Version?.ToString());
        Assert.Equal(header.SamHeader.SortOrder, samHeader.SortOrder);
        Assert.Equal(header.SamHeader.Sequences.Count, samHeader.Sequences.Count);
        Assert.Equal(header.Sequences.Count, sequences.Count);
        Assert.Equal(header.SamHeader.ReadGroups.Count, samHeader.ReadGroups.Count);
        Assert.Equal(header.SamHeader.Programs.Count, samHeader.Programs.Count);
    }

    [Fact]
    public async Task EncodesEmptyHeader()
    {
        var ct = TestContext.Current.CancellationToken;
        var header = BamHeader.Empty;
        var encoded = BamHeaderCodec.Encode(header.SamHeader, header.Sequences);

        using var stream = new MemoryStream(encoded);
        var (samHeader, sequences) = await BamHeaderCodec.DecodeAsync(stream, ct);

        Assert.Empty(samHeader.Sequences);
        Assert.Empty(sequences);
    }

    [Fact]
    public void ReferenceNameMapMapsKnownSequence()
    {
        var sequences = new List<ReferenceSequence>
        {
            new("chr1", 249250621),
            new("chr2", 243199373),
        };
        var map = new ReferenceNameMap(sequences);

        Assert.Equal(0, map.GetTid("chr1"));
        Assert.Equal(1, map.GetTid("chr2"));
        Assert.Equal("chr1", map.GetName(0));
        Assert.Equal("chr2", map.GetName(1));
    }

    [Fact]
    public void ReferenceNameMapUnknownReturnsMinusOne()
    {
        var sequences = new List<ReferenceSequence>
        {
            new("chr1", 249250621),
        };
        var map = new ReferenceNameMap(sequences);

        Assert.Equal(-1, map.GetTid("chrX"));
    }

    [Fact]
    public void ReferenceNameMapWildcardReturnsMinusOne()
    {
        var sequences = new List<ReferenceSequence>
        {
            new("chr1", 249250621),
        };
        var map = new ReferenceNameMap(sequences);

        Assert.Equal(-1, map.GetTid("*"));
        Assert.Equal(-2, map.GetTid("="));
    }
}
