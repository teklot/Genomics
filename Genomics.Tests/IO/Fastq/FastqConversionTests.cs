using System;
using Genomics;
using Genomics.IO.Fastq;

public class FastqConversionTests
{
    [Fact]
    public void ToRead_PreservesNameSequenceAndQuality()
    {
        var record = new FastqRecord("read1", "desc", "ACGT", "IIII");
        var read = record.ToRead();

        Assert.Equal("read1", read.Name);
        Assert.Equal("ACGT", read.Sequence.ToString());
        Assert.Equal(4, read.Length);
        Assert.Equal("IIII", read.Quality.ToAscii());
        for (var i = 0; i < read.Quality.Count; i++)
        {
            Assert.Equal(40, read.Quality[i].Score);
        }
    }

    [Fact]
    public void ToRead_AppliesCustomPhredOffset()
    {
        var record = new FastqRecord("read1", "ACGT", "BBBB");
        var read = record.ToRead(phredOffset: 64);

        Assert.Equal("BBBB", read.Quality.ToAscii());
        Assert.Equal(2, read.Quality[0].Score);
    }

    [Fact]
    public void ToRead_AcceptsLowercaseBases()
    {
        var record = new FastqRecord("read1", "acgt", "IIII");
        var read = record.ToRead();

        Assert.Equal("ACGT", read.Sequence.ToString());
    }

    [Fact]
    public void ToRead_RejectsAmbiguousBases()
    {
        var record = new FastqRecord("read1", "ACNGT", "IIIII");
        Assert.Throws<GenomicsValidationException>(() => record.ToRead());
    }

    [Fact]
    public void ToRead_NullRecordThrows() =>
        Assert.Throws<ArgumentNullException>(() => FastqRecordExtensions.ToRead(null!));

    [Fact]
    public void ToRead_RejectsQualityOutOfRangeForOffset()
    {
        var record = new FastqRecord("read1", "ACGT", "?###");
        Assert.Throws<GenomicsValidationException>(() => record.ToRead(phredOffset: 64));
    }

    [Fact]
    public void ToReadPair_PairsBothMates()
    {
        var mate1 = new FastqRecord("read1/1", "ACGT", "IIII");
        var mate2 = new FastqRecord("read1/2", "TTTT", "!!!!");

        var pair = mate1.ToReadPair(mate2);

        Assert.Equal("read1/1", pair.Mate1.Name);
        Assert.Equal("ACGT", pair.Mate1.Sequence.ToString());
        Assert.Equal("read1/2", pair.Mate2.Name);
        Assert.Equal("TTTT", pair.Mate2.Sequence.ToString());
    }

    [Fact]
    public void ToReadPair_NullMateThrows()
    {
        Assert.Throws<ArgumentNullException>(() => FastqRecordExtensions.ToReadPair(null!, new FastqRecord("read1/2", "ACGT", "IIII")));
        Assert.Throws<ArgumentNullException>(() => new FastqRecord("read1/1", "ACGT", "IIII").ToReadPair(null!));
    }
}