using Genomics;
using Genomics.Sequences;
using Xunit;

public class SequenceMetricsTests
{
    [Fact]
    public void GcContent_MixedSequenceIsFraction() =>
        Assert.Equal(0.5, SequenceMetrics.GcContent(new DnaSequence("ATGC")));

    [Fact]
    public void GcContent_NoGcIsZero() =>
        Assert.Equal(0.0, SequenceMetrics.GcContent(new DnaSequence("AAAA")));

    [Fact]
    public void GcContent_AllGcIsOne() =>
        Assert.Equal(1.0, SequenceMetrics.GcContent(new DnaSequence("GGCGCC")));

    [Fact]
    public void GcContent_EmptySequenceIsZero() =>
        Assert.Equal(0.0, SequenceMetrics.GcContent(new DnaSequence("")));

    [Fact]
    public void HammingDistance_EqualSequencesIsZero() =>
        Assert.Equal(0, SequenceMetrics.HammingDistance(new DnaSequence("ACGT"), new DnaSequence("ACGT")));

    [Fact]
    public void HammingDistance_CountsDifferingPositions() =>
        Assert.Equal(1, SequenceMetrics.HammingDistance(new DnaSequence("ACGT"), new DnaSequence("ACCT")));

    [Fact]
    public void HammingDistance_CountsAllDifferences() =>
        Assert.Equal(4, SequenceMetrics.HammingDistance(new DnaSequence("AAAA"), new DnaSequence("TTTT")));

    [Fact]
    public void HammingDistance_LengthMismatchThrows() =>
        Assert.Throws<GenomicsValidationException>(() =>
            SequenceMetrics.HammingDistance(new DnaSequence("ACG"), new DnaSequence("ACGT")));

    [Fact]
    public void LevenshteinDistance_EqualSequencesIsZero() =>
        Assert.Equal(0, SequenceMetrics.LevenshteinDistance(new DnaSequence("ACGT"), new DnaSequence("ACGT")));

    [Fact]
    public void LevenshteinDistance_EmptyAgainstNonEmptyIsLength() =>
        Assert.Equal(4, SequenceMetrics.LevenshteinDistance(new DnaSequence(""), new DnaSequence("ACGT")));

    [Fact]
    public void LevenshteinDistance_CountsSubstitutions() =>
        Assert.Equal(1, SequenceMetrics.LevenshteinDistance(new DnaSequence("AAAA"), new DnaSequence("AAAT")));

    [Fact]
    public void LevenshteinDistance_CountsInsertions() =>
        Assert.Equal(1, SequenceMetrics.LevenshteinDistance(new DnaSequence("ACG"), new DnaSequence("ACGT")));

    [Fact]
    public void LevenshteinDistance_CountsDeletions() =>
        Assert.Equal(1, SequenceMetrics.LevenshteinDistance(new DnaSequence("ACGT"), new DnaSequence("ACG")));

    [Fact]
    public void LevenshteinDistance_NoTranspositionShortcut() =>
        Assert.Equal(2, SequenceMetrics.LevenshteinDistance(new DnaSequence("ACGT"), new DnaSequence("ACTG")));
}