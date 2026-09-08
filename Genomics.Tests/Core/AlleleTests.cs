using Genomics;

public class AlleleTests
{
    private static readonly Locus Locus =
        new(new Chromosome("1", 1000), GenomePosition.FromOneBased(100));

    [Fact]
    public void IsReference_DefaultsToFalse()
    {
        var allele = new Allele(Locus, "A");
        Assert.False(allele.IsReference);
    }

    [Fact]
    public void IsReference_CanBeSet() =>
        Assert.True(new Allele(Locus, "A", true).IsReference);

    [Fact]
    public void ExposesLocusAndSequence()
    {
        var allele = new Allele(Locus, "ACGT");
        Assert.Equal(Locus, allele.Locus);
        Assert.Equal("ACGT", allele.Sequence);
    }

    [Theory]
    [InlineData("ACGT")]
    [InlineData("acgt")]
    [InlineData("N")]
    [InlineData("ACGTAACTG")]
    public void IsValidSequence_AcceptsLegalBases(string sequence) =>
        Assert.True(Allele.IsValidSequence(sequence));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ACGX")]
    [InlineData("A C")]
    public void IsValidSequence_RejectsIllegalBases(string sequence) =>
        Assert.False(Allele.IsValidSequence(sequence));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ACGX")]
    public void Constructor_ThrowsOnInvalidSequence(string? sequence) =>
        Assert.Throws<GenomicsValidationException>(() => new Allele(Locus, sequence!));

    [Fact]
    public void Equality_ReferenceFlagPartOfIdentity()
    {
        Assert.NotEqual(
            new Allele(Locus, "A", isReference: false),
            new Allele(Locus, "A", isReference: true));
    }

    [Fact]
    public void ToString_FlagsReferenceState() =>
        Assert.Equal("ref:A", new Allele(Locus, "A", isReference: true).ToString());
}
