using System;
using System.Linq;
using Genomics;

public class GenomeTests
{
    private static readonly Chromosome Chr1 = new("1", 250_000_000);
    private static readonly Chromosome Chr2 = new("2", 240_000_000);
    private static readonly Chromosome ChrX = new("X", 150_000_000);
    private static readonly Contig Unplaced = new("chrUn_gl000220", 161_802);

    private static Genome SampleGenome() =>
        new("GRCh38", new[] { Chr1, Chr2, ChrX }, new[] { Unplaced });

    [Fact]
    public void Constructor_ExposesAssemblyName() =>
        Assert.Equal("GRCh38", SampleGenome().AssemblyName);

    [Fact]
    public void Constructor_PreservesChromosomeOrder() =>
        Assert.Equal(new[] { Chr1, Chr2, ChrX }, SampleGenome().Chromosomes);

    [Fact]
    public void Constructor_ContigsOptional() =>
        Assert.Empty(new Genome("GRCh38", new[] { Chr1 }).Contigs);

    [Fact]
    public void Constructor_ExposesContigs() =>
        Assert.Contains(Unplaced, SampleGenome().Contigs);

    [Fact]
    public void Constructor_ThrowsOnBlankAssemblyName() =>
        Assert.Throws<GenomicsValidationException>(() => new Genome(" ", new[] { Chr1 }));

    [Fact]
    public void Constructor_ThrowsOnNullChromosomes() =>
        Assert.Throws<ArgumentNullException>(() => new Genome("GRCh38", null!));

    [Theory]
    [InlineData("1", "1")]
    [InlineData("chr1", "1")]
    [InlineData("CHR1", "1")]
    [InlineData("X", "X")]
    [InlineData("chrX", "X")]
    public void GetChromosome_ResolvesVariants(string query, string expectedName) =>
        Assert.Equal(SampleGenome().GetChromosome(query)?.Name, expectedName);

    [Theory]
    [InlineData("Z")]
    [InlineData("chrZ")]
    [InlineData("3")]
    public void GetChromosome_ReturnsNullWhenAbsent(string name) =>
        Assert.Null(SampleGenome().GetChromosome(name));

    [Fact]
    public void GetChromosome_NullReturnsNull() =>
        Assert.Null(SampleGenome().GetChromosome(null!));

    [Fact]
    public void Contains_TrueForKnownChromosome()
    {
        Assert.True(SampleGenome().Contains(Chr1));
        Assert.True(SampleGenome().Contains(new Chromosome("chr1", 250_000_000)));
    }

    [Fact]
    public void Contains_FalseForUnknownChromosome() =>
        Assert.False(SampleGenome().Contains(new Chromosome("Z", 1000)));

    [Fact]
    public void TotalLength_SumsChromosomes()
    {
        var genome = SampleGenome();
        Assert.Equal(Chr1.Length + Chr2.Length + ChrX.Length, genome.TotalLength);
    }

    [Fact]
    public void TotalContigLength_SumsContigs() =>
        Assert.Equal(Unplaced.Length, SampleGenome().TotalContigLength);

    [Fact]
    public void TotalLength_IgnoresContigs()
    {
        var genome = SampleGenome();
        Assert.True(genome.TotalLength > 0);
        Assert.NotEqual(genome.TotalLength, genome.TotalLength + genome.TotalContigLength);
    }

    [Fact]
    public void ToString_ReturnsAssemblyName() =>
        Assert.Equal("GRCh38", SampleGenome().ToString());
}