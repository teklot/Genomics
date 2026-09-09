using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Genomics.IO.Vcf;
using Xunit;

public static class VcfArbitraries
{
    private static readonly string[] GenotypeTokens =
    {
        ".", "0", "1", "0/1", "1/0", "0|1", "1|0", "./.", ".|.", "0/1/2", "1/2", "0/0", "1/1",
    };

    public static Arbitrary<string> GenotypeText() =>
        Arb.From(Gen.Elements(GenotypeTokens));
}

public class VcfPropertyTests
{
    [Property(Arbitrary = new[] { typeof(VcfArbitraries) })]
    public void Genotype_RoundTripsThroughItsParseableForm(string gt)
    {
        var genotype = Genotype.Parse(gt);
        Assert.Equal(gt, genotype.ToString());
    }
}