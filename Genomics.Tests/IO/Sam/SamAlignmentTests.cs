using System;
using Genomics;
using Genomics.IO.Sam;
using Genomics.Sequences;
using Genomics.Sequencing;
using Xunit;

public class SamAlignmentTests
{
    [Fact]
    public void ConvertsToSamRecord()
    {
        var alignment = CreateAlignment();

        var record = alignment.ToSamRecord();
        Assert.Equal("READ1", record.QName);
        Assert.Equal("chr1", record.RName);
        Assert.Equal(1000, record.Pos);
        Assert.Equal(60, record.MapQ);
        Assert.Equal("10M", record.Cigar?.ToString());
        Assert.Equal("ACGTACGTAC", record.Sequence);
        Assert.Equal(10, record.Quality?.Count);
        Assert.False(record.Flag.IsReverseStrand());
    }

    [Fact]
    public void ReverseStrandSetsFlagBit()
    {
        var alignment = CreateAlignment(SamStrand.Reverse);

        var record = alignment.ToSamRecord();
        Assert.True(record.IsReverseStrand);
        Assert.True(record.Flag.IsReverseStrand() && !record.Flag.IsReadPaired());
    }

    [Fact]
    public void PreservesExistingFlag()
    {
        var alignment = CreateAlignment(SamStrand.Forward, (SamFlag)1024);

        var record = alignment.ToSamRecord();
        Assert.True(record.Flag.IsDuplicate());
        Assert.False(record.Flag.IsReverseStrand());
    }

    [Fact]
    public void RejectsRegionCigarLengthMismatch()
    {
        Assert.Throws<GenomicsValidationException>(() => CreateAlignment(region: GenomeInterval.FromOneBasedInclusive(1000, 1008)));
    }

    [Fact]
    public void RejectsInvalidMappingQuality()
    {
        Assert.Throws<GenomicsValidationException>(() => CreateAlignment(mappingQuality: 300));
    }

    [Fact]
    public void RequiresTypedSequence()
    {
        Assert.Throws<ArgumentNullException>(() => new Alignment(
            "READ1",
            "chr1",
            GenomeInterval.FromOneBasedInclusive(1000, 1009),
            SamStrand.Forward,
            Cigar.Parse("10M"),
            60,
            SamFlag.None,
            null!,
            new QualityScores("IIIIIIIIII")));
    }

    private static Alignment CreateAlignment(
        SamStrand strand = SamStrand.Forward,
        SamFlag flag = SamFlag.None,
        GenomeInterval? region = null,
        int mappingQuality = 60)
    {
        var interval = region ?? GenomeInterval.FromOneBasedInclusive(1000, 1009);
        return new Alignment(
            "READ1",
            "chr1",
            interval,
            strand,
            Cigar.Parse("10M"),
            mappingQuality,
            flag,
            new DnaSequence("ACGTACGTAC"),
            new QualityScores("IIIIIIIIII"));
    }
}