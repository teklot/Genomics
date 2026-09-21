using System.Linq;
using Genomics.Sequences;
using Xunit;

public class MotifSearchTests
{
    [Fact]
    public void FindOccurrences_BasicMatch() =>
        Assert.Equal(new[] { 0, 4 }, MotifSearch.FindOccurrences(new DnaSequence("ACGTACGT"), new DnaSequence("ACG")).ToArray());

    [Fact]
    public void FindOccurrences_YieldsOverlappingMatches() =>
        Assert.Equal(new[] { 0, 1, 2 }, MotifSearch.FindOccurrences(new DnaSequence("AAAAA"), new DnaSequence("AAA")).ToArray());

    [Fact]
    public void FindOccurrences_MatchesWholeSequence() =>
        Assert.Equal(new[] { 0 }, MotifSearch.FindOccurrences(new DnaSequence("ACGT"), new DnaSequence("ACGT")).ToArray());

    [Fact]
    public void FindOccurrences_NoMatchIsEmpty() =>
        Assert.Empty(MotifSearch.FindOccurrences(new DnaSequence("AAAA"), new DnaSequence("C")));

    [Fact]
    public void FindOccurrences_MotifLongerThanSequenceIsEmpty() =>
        Assert.Empty(MotifSearch.FindOccurrences(new DnaSequence("AC"), new DnaSequence("ACGT")));

    [Fact]
    public void FindOccurrences_EmptyMotifIsEmpty() =>
        Assert.Empty(MotifSearch.FindOccurrences(new DnaSequence("ACGT"), new DnaSequence("")));

    [Fact]
    public void FindOccurrences_SingleBasePositions() =>
        Assert.Equal(new[] { 0, 3 }, MotifSearch.FindOccurrences(new DnaSequence("ATTA"), new DnaSequence("A")).ToArray());

    [Fact]
    public void CountOccurrences_CountsOverlappingMatches() =>
        Assert.Equal(3, MotifSearch.CountOccurrences(new DnaSequence("AAAAA"), new DnaSequence("AAA")));

    [Fact]
    public void CountOccurrences_CountsAdjacentMatches() =>
        Assert.Equal(2, MotifSearch.CountOccurrences(new DnaSequence("ACGACG"), new DnaSequence("ACG")));

    [Fact]
    public void CountOccurrences_NoMatchIsZero() =>
        Assert.Equal(0, MotifSearch.CountOccurrences(new DnaSequence("AAAA"), new DnaSequence("C")));

    [Fact]
    public void CountOccurrences_EmptyMotifIsZero() =>
        Assert.Equal(0, MotifSearch.CountOccurrences(new DnaSequence("ACGT"), new DnaSequence("")));
}