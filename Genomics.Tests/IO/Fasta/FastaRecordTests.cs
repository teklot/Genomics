using System;
using Genomics.IO.Fasta;

public class FastaRecordTests
{
    [Fact]
    public void Constructor_ExposesHeaderAndSequence()
    {
        var record = new FastaRecord(new FastaHeader("chr1"), "ACGT");
        Assert.Equal("chr1", record.Header.Id);
        Assert.Equal("ACGT", record.Sequence);
    }

    [Fact]
    public void Constructor_AllowsEmptySequence()
    {
        var record = new FastaRecord(new FastaHeader("chr1"), "");
        Assert.Equal("", record.Sequence);
    }

    [Fact]
    public void Constructor_ThrowsOnNullHeader() =>
        Assert.Throws<ArgumentNullException>(() => new FastaRecord(null!, "ACGT"));

    [Fact]
    public void Constructor_ThrowsOnNullSequence() =>
        Assert.Throws<ArgumentNullException>(() => new FastaRecord(new FastaHeader("chr1"), null!));

    [Fact]
    public void ToString_RendersFastaText() =>
        Assert.Equal(">chr1 chr1 description\nACGT", new FastaRecord(new FastaHeader("chr1", "chr1 description"), "ACGT").ToString());

    [Fact]
    public void Equality_IsStructural()
    {
        var a = new FastaRecord(new FastaHeader("chr1"), "ACGT");
        var b = new FastaRecord(new FastaHeader("chr1"), "ACGT");
        var c = new FastaRecord(new FastaHeader("chr1"), "ACGG");
        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }
}