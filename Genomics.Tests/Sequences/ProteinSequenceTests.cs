using System;
using Genomics;
using Genomics.Sequences;

public class ProteinSequenceTests
{
    [Fact]
    public void Constructor_AcceptsUppercaseResidues() =>
        Assert.Equal("MAY", new ProteinSequence("MAY").ToString());

    [Fact]
    public void Constructor_AcceptsLowercaseInput() =>
        Assert.Equal("MAY", new ProteinSequence("may").ToString());

    [Fact]
    public void Constructor_AcceptsEmptySequence() =>
        Assert.Equal(0, new ProteinSequence("").Length);

    [Fact]
    public void Constructor_ThrowsOnNull() =>
        Assert.Throws<ArgumentNullException>(() => new ProteinSequence((string)null!));

    [Theory]
    [InlineData("MA O")]
    [InlineData("X")]
    [InlineData("B")]
    [InlineData("Z")]
    [InlineData("U")]
    [InlineData("M*")]
    [InlineData("M0Y")]
    public void Constructor_RejectsNonStandardResidues(string invalid) =>
        Assert.Throws<GenomicsValidationException>(() => new ProteinSequence(invalid));

    [Fact]
    public void Length_ReturnsResidueCount() =>
        Assert.Equal(3, new ProteinSequence("MAY").Length);

    [Fact]
    public void Indexer_ReturnsResidue() =>
        Assert.Equal(Nucleotide.A, new ProteinSequence("MAY")[1]);

    [Fact]
    public void Reverse_ReversesResidues() =>
        Assert.Equal("YAM", new ProteinSequence("MAY").Reverse().ToString());

    [Fact]
    public void Contains_FindsContiguousSubsequence() =>
        Assert.True(new ProteinSequence("MKLYVTT").Contains(new ProteinSequence("LYV")));

    [Fact]
    public void Contains_AcceptsStringPattern() =>
        Assert.True(new ProteinSequence("MKLYVTT").Contains("LYV"));

    [Fact]
    public void StartsWith_MatchesPrefix() =>
        Assert.True(new ProteinSequence("MKLYVTT").StartsWith("MKL"));

    [Fact]
    public void EndsWith_MatchesSuffix() =>
        Assert.True(new ProteinSequence("MKLYVTT").EndsWith("VTT"));

    [Fact]
    public void Equality_IsContentBased()
    {
        Assert.Equal(new ProteinSequence("MAY"), new ProteinSequence("may"));
        Assert.NotEqual(new ProteinSequence("MAY"), new ProteinSequence("MAN"));
        Assert.True(new ProteinSequence("MAY") == new ProteinSequence("MAY"));
        Assert.True(new ProteinSequence("MAY") != new ProteinSequence("MAN"));
        Assert.False(new ProteinSequence("MAY").Equals(null));
    }

    [Fact]
    public void GetHashCode_MatchesForEqualContent() =>
        Assert.Equal(new ProteinSequence("MAY").GetHashCode(), new ProteinSequence("may").GetHashCode());
}