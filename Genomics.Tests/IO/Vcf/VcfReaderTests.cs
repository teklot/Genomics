using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Vcf;
using Xunit;

public class VcfReaderTests
{
    [Fact]
    public async Task ReadsSingleSnvSnp()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);

        Assert.Equal(5, records.Count);

        var record = records[0];
        Assert.Equal("chr1", record.Chromosome);
        Assert.Equal(10001, record.Position.OneBased);
        Assert.Equal(new[] { "rs145" }, record.Ids);
        Assert.Equal("A", record.Reference.ToString());
        Assert.True(record.Reference.IsReference);
        var alt = Assert.Single(record.Alternates);
        Assert.Equal("G", alt.ToString());
        Assert.False(alt.IsSymbolic);
        Assert.Equal(50.0, record.Quality.GetValueOrDefault());
        Assert.Equal(new[] { "q10" }, record.Filters);
    }

    [Fact]
    public async Task ParsesTypedInfoValues()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var info = records[0].Info;

        var dp = Assert.Single(info.Entries, e => e.Key == "DP");
        Assert.Equal(25L, Assert.Single(dp.Values).GetInteger());
        var af = Assert.Single(info.Entries, e => e.Key == "AF");
        Assert.Equal(0.5, Assert.Single(af.Values).GetFloat());
        var db = Assert.Single(info.Entries, e => e.Key == "DB");
        Assert.True(db.IsFlag);
    }

    [Fact]
    public async Task ParsesMultiAltAndMultiValueInfo()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var record = records[1];

        Assert.Equal(2, record.Alternates.Count);
        Assert.Equal("A", record.Alternates[0].ToString());
        Assert.Equal("C", record.Alternates[1].ToString());
        var af = Assert.Single(record.Info.Entries, e => e.Key == "AF");
        Assert.Equal(2, af.Values.Count);
        Assert.Equal(0.3, af.Values[0].GetFloat());
        Assert.Equal(0.1, af.Values[1].GetFloat());
        Assert.Single(record.Info.Entries, e => e.Key == "SOMATIC" && e.IsFlag);
        Assert.True(record.Genotypes[0].HasGenotype);
        Assert.True(record.Genotypes[0].Genotype!.IsPhased);
        Assert.Equal(0, record.Genotypes[0].Genotype!.AlleleIndices[0]);
        Assert.Equal(2, record.Genotypes[0].Genotype!.AlleleIndices[1]);
    }

    [Fact]
    public async Task ParsesInsertionAndMissingValues()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var record = records[2];

        Assert.Equal("G", record.Reference.ToString());
        Assert.Equal("GTT", Assert.Single(record.Alternates).ToString());
        Assert.Equal(12.5, record.Quality.GetValueOrDefault());
        var dp = Assert.Single(record.Info.Entries, e => e.Key == "DP");
        Assert.True(dp.IsMissing);
        var g0 = record.Genotypes[0];
        Assert.True(g0.Genotype!.IsMissing);
        Assert.True(g0.Genotype!.IsDiploid);
        Assert.Equal(new[] { "rsX", "rsY" }, records[2].Ids);
        Assert.Equal(new[] { "LowQual" }, records[2].Filters);
        var g1 = record.Genotypes[1];
        Assert.True(g1.FieldValues[1].IsMissing);
    }

    [Fact]
    public async Task SymbolicAlleleIsClassified()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var record = records[3];

        Assert.True(Assert.Single(record.Alternates).IsSymbolic);
        Assert.False(Assert.Single(record.Alternates).IsBreakend);
        var xx = Assert.Single(record.Info.Entries, e => e.Key == "XX");
        Assert.Equal(2, xx.Values.Count);
        Assert.Equal("ab", xx.Values[0].GetString());
        Assert.Equal("cd", xx.Values[1].GetString());
    }

    [Fact]
    public async Task MissingAltAndInfoParse()
    {
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var record = records[4];

        Assert.Empty(record.Alternates);
        Assert.True(record.Info.IsEmpty);
        Assert.Equal(new[] { "PASS" }, record.Filters);
    }

    [Fact]
    public async Task ReadsGzipCompressedVcf()
    {
        var header = await VcfReader.ReadHeaderAsync(VcfTestData.ToGzipStream(VcfTestData.StandardVcf), TestContext.Current.CancellationToken);

        Assert.Equal(2, header.SampleNames.Count);
    }

    [Theory]
    [InlineData(VcfTestData.StandardHeaderNoSamples + "chr1\t10001\t.\tA\tG\t.\t.\t.\n", 0, 1)]
    [InlineData(VcfTestData.StandardHeaderNoSamples + "chr1\t10001\t.\tA\tG\t.\t.\t.\nchr1\t10002\t.\tA\tT\t.\t.\t.\n", 0, 2)]
    public async Task ReadsMultiRecordFiles(string text, int startIndex, int expectCount)
    {
        var records = await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken);
        Assert.Equal(expectCount, records.Count);
        Assert.Equal(10001, records[startIndex].Position.OneBased);
    }

    [Fact]
    public async Task EmptyFileThrows()
    {
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync("", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task IncompleteRecordThrows()
    {
        var text = VcfTestData.StandardHeaderNoSamples + "chr1\t10001\t.\tA";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TooFewColumnsThrows()
    {
        var text = VcfTestData.StandardHeaderNoSamples + "chr1\t10001\t.\tA\tG\t.\t.";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidPositionThrows()
    {
        var text = VcfTestData.StandardHeaderNoSamples + "chr1\tzzz\t.\tA\tG\t.\t.\t.\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidRefThrows()
    {
        var text = VcfTestData.StandardHeaderNoSamples + "chr1\t10001\t.\tXX\tG\t.\t.\t.\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GenotypeIndexOutOfRangeThrows()
    {
        var text = VcfTestData.StandardHeader + "chr1\t10001\t.\tA\tG\t.\t.\t.\tGT\t1/2\t0/0\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidQualThrows()
    {
        var text = VcfTestData.StandardHeaderNoSamples + "chr1\t10001\t.\tA\tG\tabc\t.\t.\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidDeclaredInfoTypeThrows()
    {
        var text = "##fileformat=VCFv4.2\n##INFO=<ID=DP,Number=1,Type=Integer,Description=\"Depth\">\n#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n" +
                   "chr1\t10001\t.\tA\tG\t.\t.\tDP=abc\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UndeclaredInfoKeyIsPreservedAsString()
    {
        var text = VcfTestData.StandardHeaderNoSamples + "chr1\t10001\t.\tA\tG\t.\t.\tXX=5\n";
        var records = await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken);

        var xx = Assert.Single(records[0].Info.Entries, e => e.Key == "XX");
        Assert.Equal("5", Assert.Single(xx.Values).GetString());
    }

    [Fact]
    public async Task RegionSpansReferenceAllele()
    {
        var text = VcfTestData.StandardHeaderNoSamples + "chr1\t20\t.\tACGT\tA\t.\t.\t.\n";
        var records = await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken);

        Assert.Equal(20, records[0].Region.Start.OneBased);
        Assert.Equal(23, records[0].Region.End.OneBased);
    }
}