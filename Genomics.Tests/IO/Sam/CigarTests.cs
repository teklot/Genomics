using System;
using System.Collections.Generic;
using Genomics;
using Genomics.IO.Sam;
using Xunit;

public class CigarTests
{
    [Fact]
    public void ParsesSimpleCigar()
    {
        var cigar = Cigar.Parse("150M");

        Assert.Single(cigar);
        Assert.Equal(CigarOperation.Match, cigar[0].Operation);
        Assert.Equal(150, cigar[0].Length);
    }

    [Fact]
    public void ParsesComplexCigar()
    {
        var cigar = Cigar.Parse("5S140M5S");

        Assert.Equal(3, cigar.Count);
        Assert.Equal(CigarOperation.SoftClip, cigar[0].Operation);
        Assert.Equal(5, cigar[0].Length);
        Assert.Equal(CigarOperation.Match, cigar[1].Operation);
        Assert.Equal(CigarOperation.SoftClip, cigar[2].Operation);
    }

    [Fact]
    public void ParsesSpliceCigar()
    {
        var cigar = Cigar.Parse("30M50N70M");

        Assert.Equal(3, cigar.Count);
        Assert.Equal(CigarOperation.SkippedRegion, cigar[1].Operation);
        Assert.Equal(50, cigar[1].Length);
    }

    [Fact]
    public void ParsesAllOperations()
    {
        var cigar = Cigar.Parse("1M1I1D1N1S1H1P1=1X");

        Assert.Equal(9, cigar.Count);
        Assert.Equal(CigarOperation.Match, cigar[0].Operation);
        Assert.Equal(CigarOperation.Insertion, cigar[1].Operation);
        Assert.Equal(CigarOperation.Deletion, cigar[2].Operation);
        Assert.Equal(CigarOperation.SkippedRegion, cigar[3].Operation);
        Assert.Equal(CigarOperation.SoftClip, cigar[4].Operation);
        Assert.Equal(CigarOperation.HardClip, cigar[5].Operation);
        Assert.Equal(CigarOperation.Padding, cigar[6].Operation);
        Assert.Equal(CigarOperation.SequenceMatch, cigar[7].Operation);
        Assert.Equal(CigarOperation.SequenceMismatch, cigar[8].Operation);
    }

    [Fact]
    public void ComputesReferenceLength()
    {
        Assert.Equal(150, Cigar.Parse("150M").ReferenceLength);
        Assert.Equal(100, Cigar.Parse("20M10I30M10D10N30M").ReferenceLength);
        Assert.Equal(140, Cigar.Parse("5S140M5S").ReferenceLength);
        Assert.Equal(150, Cigar.Parse("10H150M").ReferenceLength);
    }

    [Fact]
    public void ComputesReadLength()
    {
        Assert.Equal(150, Cigar.Parse("150M").ReadLength);
        Assert.Equal(90, Cigar.Parse("20M10I30M10D10N30M").ReadLength);
        Assert.Equal(150, Cigar.Parse("5S140M5S").ReadLength);
        Assert.Equal(150, Cigar.Parse("10H150M").ReadLength);
    }

    [Fact]
    public void RendersCanonically()
    {
        Assert.Equal("150M", Cigar.Parse("150M").ToString());
        Assert.Equal("5S140M5S", Cigar.Parse("5S140M5S").ToString());
        Assert.Equal("1M1I1D1N1S1H1P1=1X", Cigar.Parse("1M1I1D1N1S1H1P1=1X").ToString());
    }

    [Fact]
    public void RejectsEmptyCigar()
    {
        Assert.Throws<GenomicsValidationException>(() => Cigar.Parse(""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("M")]
    [InlineData("150")]
    [InlineData("0M")]
    [InlineData("150Q")]
    [InlineData("1M2")]
    [InlineData("  3M")]
    public void RejectsMalformedCigars(string text)
    {
        Assert.Throws<GenomicsValidationException>(() => Cigar.Parse(text));
    }

    [Fact]
    public void RejectsOperationWithoutLength()
    {
        Assert.Throws<GenomicsValidationException>(() => Cigar.Parse("M10"));
    }

    [Fact]
    public void RejectsNullCigar()
    {
        Assert.Throws<ArgumentNullException>(() => Cigar.Parse(null!));
    }

    [Fact]
    public void RejectsNullOperations()
    {
        Assert.Throws<ArgumentNullException>(() => new Cigar(null!));
    }

    [Fact]
    public void RejectsEmptyOperations()
    {
        Assert.Throws<GenomicsValidationException>(() => new Cigar(Array.Empty<CigarOp>()));
    }

    [Fact]
    public void RejectsZeroLengthOperation()
    {
        Assert.Throws<GenomicsValidationException>(() => new CigarOp(CigarOperation.Match, 0));
        Assert.Throws<GenomicsValidationException>(() => Cigar.Parse("0M"));
    }

    [Fact]
    public void CigarOperationsAreEqualByContent()
    {
        var a = Cigar.Parse("5S140M5S");
        var b = Cigar.Parse("5S140M5S");
        var c = Cigar.Parse("5S141M5S");

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.NotEqual(a, c);
        Assert.True(a != c);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void EnumeratesOperations()
    {
        var cigar = Cigar.Parse("5S140M5S");
        var operations = new List<CigarOperation>();

        foreach (var op in cigar)
        {
            operations.Add(op.Operation);
        }

        Assert.Equal(new[] { CigarOperation.SoftClip, CigarOperation.Match, CigarOperation.SoftClip }, operations);
    }
}