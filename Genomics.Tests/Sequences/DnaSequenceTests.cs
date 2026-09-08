using System;
using Genomics;
using Genomics.Sequences;

public class DnaSequenceTests
{
    [Fact]
    public void Constructor_AcceptsUppercaseDna() =>
        Assert.Equal("ATGC", new DnaSequence("ATGC").ToString());

    [Fact]
    public void Constructor_AcceptsLowercaseInput() =>
        Assert.Equal("ATGC", new DnaSequence("atgc").ToString());

    [Fact]
    public void Constructor_AcceptsEmptySequence()
    {
        var empty = new DnaSequence("");
        Assert.Equal(0, empty.Length);
        Assert.Equal("", empty.ToString());
    }

    [Fact]
    public void Constructor_ThrowsOnNull() =>
        Assert.Throws<ArgumentNullException>(() => new DnaSequence((string)null!));

    [Theory]
    [InlineData("ATGCN")]
    [InlineData("U")]
    [InlineData("AT GC")]
    [InlineData("ATGC*")]
    public void Constructor_ThrowsOnInvalidSymbol(string invalid) =>
        Assert.Throws<GenomicsValidationException>(() => new DnaSequence(invalid));

    [Fact]
    public void Length_ReturnsBaseCount() =>
        Assert.Equal(4, new DnaSequence("ATGC").Length);

    [Fact]
    public void Indexer_ReturnsBase() =>
        Assert.Equal(Nucleotide.G, new DnaSequence("ATGC")[2]);

    [Fact]
    public void Indexer_OutOfRangeThrows() =>
        Assert.Throws<IndexOutOfRangeException>(() => new DnaSequence("ATGC")[4]);

    [Fact]
    public void Slice_ReturnsRange()
    {
        var slice = new DnaSequence("ATGCAT").Slice(2, 2);
        Assert.Equal("GC", slice.ToString());
        Assert.Equal(2, slice.Length);
    }

    [Fact]
    public void Slice_FromStartReturnsSuffix() =>
        Assert.Equal("CAT", new DnaSequence("ATGCAT").Slice(3).ToString());

    [Fact]
    public void Slice_OutOfRangeThrows() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new DnaSequence("ATGC").Slice(2, 5));

    [Fact]
    public void Reverse_ReversesBases() =>
        Assert.Equal("CGTA", new DnaSequence("ATGC").Reverse().ToString());

    [Fact]
    public void ReverseComplement_ReversesAndComplements() =>
        Assert.Equal("GCAT", new DnaSequence("ATGC").ReverseComplement().ToString());

    [Fact]
    public void ReverseComplement_IsIdentity_ForPalindrome() =>
        Assert.Equal("ACGT", new DnaSequence("ACGT").ReverseComplement().ToString());

    [Fact]
    public void ReverseComplement_LongerExample() =>
        Assert.Equal("GCATGCAT", new DnaSequence("ATGCATGC").ReverseComplement().ToString());

    [Fact]
    public void Transcribe_ReplacesThymineWithUracil() =>
        Assert.Equal("AUGGCC", new DnaSequence("ATGGCC").Transcribe().ToString());

    [Fact]
    public void Translate_ShortCodingSequence() =>
        Assert.Equal("MA", new DnaSequence("ATGGCC").Translate().ToString());

    [Fact]
    public void Translate_StopsAtFirstStopCodon() =>
        Assert.Equal("MAGA", new DnaSequence("ATGGCCGGCGCTTAA").Translate().ToString());

    [Fact]
    public void Translate_SingleStartCodon() =>
        Assert.Equal("M", new DnaSequence("ATG").Translate().ToString());

    [Fact]
    public void Translate_PartialTrailingCodonEndsTranslation() =>
        Assert.Equal("M", new DnaSequence("ATGGC").Translate().ToString());

    [Fact]
    public void Contains_FindsContiguousSubsequence() =>
        Assert.True(new DnaSequence("ATGCAT").Contains(new DnaSequence("GCAT")));

    [Fact]
    public void Contains_AcceptsStringPattern() =>
        Assert.True(new DnaSequence("ATGCAT").Contains("TGC"));

    [Fact]
    public void Contains_ReturnsFalseWhenAbsent() =>
        Assert.False(new DnaSequence("ATGCAT").Contains("TTT"));

    [Fact]
    public void Contains_EmptyPatternIsAlwaysFound() =>
        Assert.True(new DnaSequence("ATGC").Contains(""));

    [Fact]
    public void StartsWith_MatchesPrefix()
    {
        Assert.True(new DnaSequence("ATGCAT").StartsWith("ATG"));
        Assert.False(new DnaSequence("ATGCAT").StartsWith("TGC"));
    }

    [Fact]
    public void EndsWith_MatchesSuffix()
    {
        Assert.True(new DnaSequence("ATGCAT").EndsWith("CAT"));
        Assert.False(new DnaSequence("ATGCAT").EndsWith("ATG"));
    }

    [Fact]
    public void Equality_IsContentBased()
    {
        Assert.Equal(new DnaSequence("ATGC"), new DnaSequence("atgc"));
        Assert.NotEqual(new DnaSequence("ATGC"), new DnaSequence("ATGT"));
        Assert.True(new DnaSequence("ATGC") == new DnaSequence("ATGC"));
        Assert.True(new DnaSequence("ATGC") != new DnaSequence("ATGT"));
        Assert.False(new DnaSequence("ATGC").Equals(null));
    }

    [Fact]
    public void GetHashCode_MatchesForEqualContent() =>
        Assert.Equal(new DnaSequence("ATGC").GetHashCode(), new DnaSequence("atgc").GetHashCode());

    [Fact]
    public void ToString_RendersUppercaseSymbols() =>
        Assert.Equal("ATGC", new DnaSequence("atgc").ToString());
}