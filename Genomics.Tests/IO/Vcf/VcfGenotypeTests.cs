using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Vcf;
using Xunit;

public class VcfGenotypeTests
{
    [Theory]
    [InlineData("0/1", false, "0/1")]
    [InlineData("1|0", true, "1|0")]
    [InlineData("0", false, "0")]
    [InlineData(".", false, ".")]
    [InlineData("./.", false, "./.")]
    [InlineData(".|.", true, ".|.")]
    [InlineData("0/1/2", false, "0/1/2")]
    public void ParsesGenotypes(string text, bool phased, string canonical)
    {
        var genotype = Genotype.Parse(text);
        Assert.Equal(phased, genotype.IsPhased);
        Assert.Equal(canonical, genotype.ToString());
    }

    [Theory]
    [InlineData("0/1", new[] { 0, 1 }, false)]
    [InlineData("1|0", new[] { 1, 0 }, true)]
    [InlineData(".", new[] { -1 }, false)]
    [InlineData("0/.", new[] { 0, -1 }, false)]
    public void ParsesAlleleIndices(string text, int[] indices, bool phased)
    {
        var genotype = Genotype.Parse(text);
        Assert.Equal(indices, genotype.AlleleIndices);
        Assert.Equal(phased, genotype.IsPhased);
        Assert.Equal(indices.Length == 2, genotype.IsDiploid);
    }

    [Theory]
    [InlineData("0/1/2")]
    public void HaploidAndPolyploidAreDistinguished(string text)
    {
        var genotype = Genotype.Parse(text);
        Assert.False(genotype.IsHaploid);
        Assert.False(genotype.IsDiploid);
        Assert.False(genotype.IsMissing);
    }

    [Theory]
    [InlineData("0/|")]
    [InlineData("a/b")]
    [InlineData("0//1")]
    [InlineData("-1")]
    [InlineData("0\\1")]
    [InlineData("0/1|0")]
    public void InvalidGenotypesThrow(string text)
    {
        Assert.Throws<GenomicsValidationException>(() => Genotype.Parse(text));
    }

    [Fact]
    public void MissingGenotypeReportsMissing()
    {
        Assert.True(Genotype.Parse("./.").IsMissing);
        Assert.True(Genotype.Parse(".|.").IsMissing);
        Assert.False(Genotype.Parse("0/1").IsMissing);
    }

    [Fact]
    public async Task HeaderGenotypeDataExposesGenotype()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);

        var g0 = records[1].Genotypes[0];
        Assert.Equal("NA00001", g0.SampleName);
        Assert.True(g0.HasGenotype);
        Assert.Equal(0, g0.Genotype!.AlleleIndices[0]);
        Assert.Equal(2, g0.Genotype!.AlleleIndices[1]);
        Assert.True(g0.Genotype!.IsPhased);
    }

    [Fact]
    public async Task MissingSampleDataHasNoGenotype()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);

        var g1 = records[3].Genotypes[1];
        Assert.False(g1.HasGenotype);
        Assert.Null(g1.Genotype);
        Assert.Equal(".", g1.ToString());
    }
}

public class VcfRecordTests
{
    [Fact]
    public void RegionIsOneBasedInclusiveSpanOfRef()
    {
        var record = BuildRecord("chr1", 10, "AAA");
        Assert.Equal(10, record.Region.Start.OneBased);
        Assert.Equal(12, record.Region.End.OneBased);
    }

    [Fact]
    public void BlankChromosomeThrows()
    {
        Assert.Throws<GenomicsValidationException>(() => BuildRecord(" ", 10, "A"));
    }

    private static VcfRecord BuildRecord(string chromosome, int position, string reference) =>
        new(
            chromosome,
            Genomics.GenomePosition.FromOneBased(position),
            new[] { "id" },
            new VcfAllele(reference, isReference: true),
            new[] { new VcfAllele("T", isReference: false) },
            30.0,
            new[] { "PASS" },
            VcfInfo.Empty,
            System.Array.Empty<string>(),
            System.Array.Empty<VcfGenotypeData>());
}