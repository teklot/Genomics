using System;
using Genomics;
using Genomics.Sequencing;

public class QualityScoresTests
{
    [Fact]
    public void ParsesAsciiQualityString()
    {
        var scores = new QualityScores("IIII");
        Assert.Equal(4, scores.Count);
        Assert.Equal(33, scores.PhredOffset);
        Assert.Equal(new QualityScore(40), scores[0]);
        Assert.Equal(new QualityScore(40), scores[3]);
    }

    [Fact]
    public void RemembersCustomOffset()
    {
        var scores = new QualityScores("IIII", phredOffset: 64);
        Assert.Equal(64, scores.PhredOffset);
        Assert.Equal(new QualityScore(9), scores[0]);
    }

    [Fact]
    public void ToAsciiReproducesInput()
    {
        Assert.Equal("IIII", new QualityScores("IIII").ToAscii());
        Assert.Equal("!5?~", new QualityScores("!5?~").ToAscii());
    }

    [Fact]
    public void ToStringIsAsciiForm() => Assert.Equal("IIII", new QualityScores("IIII").ToString());

    [Fact]
    public void ThrowsOnNullQualityString() => Assert.Throws<ArgumentNullException>(() => new QualityScores((string)null!));

    [Fact]
    public void ThrowsOnOutOfRangeSangerCharacter()
    {
        Assert.Throws<GenomicsValidationException>(() => new QualityScores("I I"));
        Assert.Throws<GenomicsValidationException>(() => new QualityScores("I\u007fI"));
    }

    [Fact]
    public void ThrowsOnOutOfRangeOffsetCharacter() =>
        Assert.Throws<GenomicsValidationException>(() => new QualityScores("?", phredOffset: 64));

    [Fact]
    public void CopiesInputMemoryOnConstruction()
    {
        var cells = new[] { new QualityScore(40), new QualityScore(30) };
        var scores = new QualityScores(cells);
        cells[0] = new QualityScore(1);
        Assert.Equal(new QualityScore(40), scores[0]);
        Assert.Equal(new QualityScore(30), scores[1]);
    }

    [Fact]
    public void EqualityIsContentBased()
    {
        Assert.Equal(new QualityScores("IIII"), new QualityScores("IIII"));
        Assert.NotEqual(new QualityScores("IIII"), new QualityScores("IIIH"));
        Assert.Equal(new QualityScores("IIII").GetHashCode(), new QualityScores("IIII").GetHashCode());
        Assert.True(new QualityScores("IIII") == new QualityScores("IIII"));
        Assert.True(new QualityScores("IIII") != new QualityScores("IIIH"));
    }

    [Fact]
    public void EqualityConsidersPhredOffset()
    {
        Assert.NotEqual(new QualityScores("IIII"), new QualityScores("IIII", phredOffset: 64));
    }
}