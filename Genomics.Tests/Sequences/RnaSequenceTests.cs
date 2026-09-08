using System;
using Genomics;
using Genomics.Sequences;

public class RnaSequenceTests
{
    [Fact]
    public void Constructor_AcceptsUppercaseRna() =>
        Assert.Equal("AUGCC", new RnaSequence("AUGCC").ToString());

    [Fact]
    public void Constructor_ThrowsOnThymine() =>
        Assert.Throws<GenomicsValidationException>(() => new RnaSequence("AUGCT"));

    [Fact]
    public void Constructor_AcceptsEmptySequence() =>
        Assert.Equal(0, new RnaSequence("").Length);

    [Fact]
    public void Constructor_ThrowsOnNull() =>
        Assert.Throws<ArgumentNullException>(() => new RnaSequence((string)null!));

    [Fact]
    public void Reverse_ReversesBases() =>
        Assert.Equal("CCGUA", new RnaSequence("AUGCC").Reverse().ToString());

    [Fact]
    public void Translate_CourseExample()
    {
        // "AUG GCU UAC UGA" -> Met-Ala-Tyr then stop.
        Assert.Equal("MAY", new RnaSequence("AUGGCUUACUGA").Translate().ToString());
    }

    [Fact]
    public void Translate_StartCodonIsMethionine() =>
        Assert.Equal("M", new RnaSequence("AUG").Translate().ToString());

    [Fact]
    public void Translate_ImmediateStopGivesEmpty() =>
        Assert.Equal("", new RnaSequence("UAA").Translate().ToString());

    [Fact]
    public void Translate_PartialTrailingCodonEndsTranslation() =>
        Assert.Equal("M", new RnaSequence("AUGGC").Translate().ToString());

    [Fact]
    public void Translate_MatchesDnaTranslation()
    {
        var fromDna = new DnaSequence("ATGGCC").Translate();
        var fromRna = new RnaSequence("AUGGCC").Translate();
        Assert.Equal(fromDna, fromRna);
    }

    [Fact]
    public void Contains_FindsContiguousSubsequence() =>
        Assert.True(new RnaSequence("AUGGCC").Contains(new RnaSequence("GGC")));

    [Fact]
    public void Contains_AcceptsStringPattern() =>
        Assert.True(new RnaSequence("AUGGCC").Contains("UGG"));

    [Fact]
    public void Contains_ReturnsFalseWhenAbsent() =>
        Assert.False(new RnaSequence("AUGGCC").Contains("UUU"));

    [Fact]
    public void StartsWith_MatchesPrefix() =>
        Assert.True(new RnaSequence("AUGGCC").StartsWith("AUG"));

    [Fact]
    public void EndsWith_MatchesSuffix() =>
        Assert.True(new RnaSequence("AUGGCC").EndsWith("GCC"));

    [Fact]
    public void Equality_IsContentBased()
    {
        Assert.Equal(new RnaSequence("AUGCC"), new RnaSequence("augcc"));
        Assert.NotEqual(new RnaSequence("AUGCC"), new RnaSequence("AUGGC"));
        Assert.False(new RnaSequence("AUGCC").Equals(null));
    }
}