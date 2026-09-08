using System;
using Genomics;
using Genomics.IO.Fastq;

public class FastqRecordTests
{
    [Fact]
    public void ExposesConstructedElements()
    {
        var record = new FastqRecord("read1", "desc line", "ACGT", "IIII");
        Assert.Equal("read1", record.Id);
        Assert.Equal("desc line", record.Description);
        Assert.Equal("ACGT", record.Sequence);
        Assert.Equal("IIII", record.Quality);
    }

    [Fact]
    public void ConvenienceConstructorDefaultsDescriptionToEmpty()
    {
        var record = new FastqRecord("read1", "ACGT", "IIII");
        Assert.Equal(string.Empty, record.Description);
    }

    [Fact]
    public void ThrowsOnLengthMismatch() =>
        Assert.Throws<GenomicsValidationException>(() => new FastqRecord("read1", "ACGT", "III"));

    [Fact]
    public void ThrowsOnNullElements()
    {
        Assert.Throws<ArgumentNullException>(() => new FastqRecord(null!, "ACGT", "IIII"));
        Assert.Throws<ArgumentNullException>(() => new FastqRecord("read1", null!, "ACGT", "IIII"));
        Assert.Throws<ArgumentNullException>(() => new FastqRecord("read1", "ACGT", null!));
        Assert.Throws<ArgumentNullException>(() => new FastqRecord("read1", "ACGT", "IIII", null!));
    }

    [Fact]
    public void ThrowsOnWhitespaceId() =>
        Assert.Throws<GenomicsValidationException>(() => new FastqRecord(" ", "ACGT", "IIII"));

    [Fact]
    public void ToStringIsStrictFourLine()
    {
        var record = new FastqRecord("read1", "desc", "ACGT", "IIII");
        Assert.Equal("@read1 desc\nACGT\n+\nIIII\n", record.ToString());
    }

    [Fact]
    public void ToStringOmitsDescriptionWhenEmpty()
    {
        var record = new FastqRecord("read1", "ACGT", "IIII");
        Assert.Equal("@read1\nACGT\n+\nIIII\n", record.ToString());
    }

    [Fact]
    public void PreservesRawBasesIncludingAmbiguityCodes()
    {
        var record = new FastqRecord("read1", "ACNGT", "IIIII");
        Assert.Equal("ACNGT", record.Sequence);
    }

    [Fact]
    public void RecordEqualityIsValueBased()
    {
        var a = new FastqRecord("read1", "ACGT", "IIII");
        var b = new FastqRecord("read1", "ACGT", "IIII");
        var c = new FastqRecord("read1", "desc", "ACGT", "IIII");
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);
    }
}