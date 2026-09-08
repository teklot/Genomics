using System;
using Genomics;
using Genomics.Sequencing;

public class QualityScoreTests
{
    [Fact]
    public void ScoreRoundTripsThroughByteConstructor()
    {
        Assert.Equal(40, new QualityScore(40).Score);
        Assert.Equal(0, new QualityScore((byte)0).Score);
    }

    [Fact]
    public void ByteConstructorRejectsScoreAboveMax()
    {
        Assert.Throws<GenomicsValidationException>(() => new QualityScore((byte)94));
    }

    [Fact]
    public void IntConstructorRejectsOutOfRange()
    {
        Assert.Throws<GenomicsValidationException>(() => new QualityScore(94));
        Assert.Throws<GenomicsValidationException>(() => new QualityScore(-1));
    }

    [Fact]
    public void MaxScoreIsNinetyThree() => Assert.Equal((byte)93, QualityScore.MaxScore);

    [Fact]
    public void FromAsciiDecodesSangerOffset()
    {
        Assert.Equal(0, QualityScore.FromAscii('!').Score);
        Assert.Equal(40, QualityScore.FromAscii('I').Score);
        Assert.Equal(93, QualityScore.FromAscii('~').Score);
    }

    [Fact]
    public void FromAsciiDecodesCustomOffset()
    {
        Assert.Equal(0, QualityScore.FromAscii('@', phredOffset: 64).Score);
        Assert.Equal(40, QualityScore.FromAscii('h', phredOffset: 64).Score);
    }

    [Fact]
    public void FromAsciiRejectsOutOfRange()
    {
        Assert.Throws<GenomicsValidationException>(() => QualityScore.FromAscii(' '));
        Assert.Throws<GenomicsValidationException>(() => QualityScore.FromAscii('\u007f'));
        Assert.Throws<GenomicsValidationException>(() => QualityScore.FromAscii('<', phredOffset: 64));
    }

    [Fact]
    public void ToAsciiRoundTrips()
    {
        Assert.Equal('I', QualityScore.FromAscii('I').ToAscii());
        Assert.Equal('h', QualityScore.FromAscii('h', 64).ToAscii(64));
    }

    [Fact]
    public void ToStringIsNumericScore() => Assert.Equal("40", new QualityScore(40).ToString());

    [Fact]
    public void EqualityIsValueBased()
    {
        Assert.Equal(new QualityScore(40), new QualityScore(40));
        Assert.NotEqual(new QualityScore(40), new QualityScore(39));
        Assert.Equal(new QualityScore(40).GetHashCode(), new QualityScore(40).GetHashCode());
        Assert.True(new QualityScore(40) == new QualityScore(40));
        Assert.True(new QualityScore(40) != new QualityScore(39));
    }
}