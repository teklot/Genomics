using Genomics.Sequences;

public class GeneticCodeTests
{
    [Theory]
    [InlineData('A', 'U', 'G', true)]
    [InlineData('a', 'u', 'g', true)]
    [InlineData('U', 'G', 'A', false)]
    [InlineData('U', 'U', 'U', false)]
    public void IsStart_RecognizesAugCodon(char a, char b, char c, bool expected) =>
        Assert.Equal(expected, GeneticCode.IsStart(a, b, c));

    [Theory]
    [InlineData('U', 'A', 'A', true)]
    [InlineData('U', 'A', 'G', true)]
    [InlineData('U', 'G', 'A', true)]
    [InlineData('u', 'a', 'g', true)]
    [InlineData('A', 'U', 'G', false)]
    [InlineData('A', 'A', 'A', false)]
    [InlineData('U', 'U', 'U', false)]
    public void IsStop_RecognizesThreeStopCodons(char a, char b, char c, bool expected) =>
        Assert.Equal(expected, GeneticCode.IsStop(a, b, c));

    [Theory]
    [InlineData('A', 'U', 'G', 'M')]
    [InlineData('U', 'U', 'U', 'F')]
    [InlineData('U', 'U', 'C', 'F')]
    [InlineData('U', 'C', 'U', 'S')]
    [InlineData('U', 'A', 'C', 'Y')]
    [InlineData('U', 'G', 'G', 'W')]
    [InlineData('G', 'G', 'U', 'G')]
    [InlineData('G', 'C', 'C', 'A')]
    [InlineData('A', 'A', 'A', 'K')]
    [InlineData('g', 'g', 'u', 'G')]
    public void TryTranslate_ReturnsAminoAcid(char a, char b, char c, char expected)
    {
        Assert.True(GeneticCode.TryTranslate(a, b, c, out var aminoAcid));
        Assert.Equal(expected, aminoAcid);
    }

    [Theory]
    [InlineData('U', 'A', 'A')]
    [InlineData('U', 'A', 'G')]
    [InlineData('U', 'G', 'A')]
    [InlineData('N', 'N', 'N')]
    [InlineData('A', 'T', 'G')]
    public void TryTranslate_ReturnsFalseForStopOrInvalid(char a, char b, char c) =>
        Assert.False(GeneticCode.TryTranslate(a, b, c, out _));

    [Fact]
    public void StartCodon_IsAug() =>
        Assert.Equal("AUG", GeneticCode.StartCodon);
}