using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Vcf;
using Xunit;

public class VcfHeaderTests
{
    [Fact]
    public async Task ParsesFileFormat()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(4, header.FileFormat.Major);
        Assert.Equal(2, header.FileFormat.Minor);
    }

    [Fact]
    public async Task ParsesSampleNames()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(new[] { "NA00001", "NA00002" }, header.SampleNames);
    }

    [Fact]
    public async Task HeaderWithoutSamplesHasNoSampleNames()
    {
        var text = "##fileformat=VCFv4.2\n#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n";
        var header = await VcfTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken);

        Assert.Empty(header.SampleNames);
    }

    [Fact]
    public async Task ParsesInfoMetas()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(VcfValueType.Integer, header.FindInfo("DP")?.Type);
        Assert.Equal("1", header.FindInfo("DP")?.Number);
        Assert.Equal(VcfValueType.Float, header.FindInfo("AF")?.Type);
        Assert.Equal("A", header.FindInfo("AF")?.Number);
        Assert.Equal(VcfValueType.Flag, header.FindInfo("DB")?.Type);
        Assert.Null(header.FindInfo("MISSING"));
        Assert.Equal(5, header.InfoMetas.Count);
    }

    [Fact]
    public async Task ParsesFormatMetas()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(VcfValueType.String, header.FindFormat("GT")?.Type);
        Assert.Equal(VcfValueType.Integer, header.FindFormat("DP")?.Type);
        Assert.Equal(VcfValueType.Integer, header.FindFormat("AD")?.Type);
        Assert.Equal("R", header.FindFormat("AD")?.Number);
        Assert.Null(header.FindFormat("MISSING"));
    }

    [Fact]
    public async Task ParsesFilterMetas()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);

        var filter = header.FindFilter("LowQual");
        Assert.NotNull(filter);
        Assert.Equal("Low quality", filter!.Description);
        Assert.Null(header.FindFilter("MISSING"));
    }

    [Fact]
    public async Task ParsesContigMetas()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Equal(2, header.Contigs.Count);
        Assert.Equal("chr1", header.Contigs[0].Id);
        Assert.Equal(249250621L, header.Contigs[0].Length);
        Assert.Equal("chr2", header.Contigs[1].Id);
    }

    [Fact]
    public async Task PreservesUntypedMetaLinesVerbatim()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);

        var custom = Assert.Single(header.MetaLines, m => m.Key == "custom");
        Assert.Equal("An untyped meta line with = signs and \"quotes\"", custom.RawValue);
    }

    [Fact]
    public async Task DescriptionWithCommasAndAnglesIsPreserved()
    {
        var text = "##fileformat=VCFv4.2\n##INFO=<ID=DB,Number=0,Type=Flag,Description=\"dbSNP membership, may be multiple entries, separated by ','\">\n#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n";
        var header = await VcfTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken);

        Assert.Equal("dbSNP membership, may be multiple entries, separated by ','", header.FindInfo("DB")?.Description);
    }

    [Fact]
    public async Task RoundTripsHeaderToString()
    {
        var header = await VcfTestData.ReadHeaderAsync(VcfTestData.StandardHeader, TestContext.Current.CancellationToken);
        var reparsed = await VcfHeader.ParseAsync(header.ToString(), TestContext.Current.CancellationToken);

        Assert.Equal(header.FileFormat, reparsed.FileFormat);
        Assert.Equal(header.SampleNames, reparsed.SampleNames);
        Assert.Equal(header.MetaLines.Count, reparsed.MetaLines.Count);
        Assert.Equal(header.InfoMetas.Count, reparsed.InfoMetas.Count);
        Assert.Equal(header.FormatMetas.Count, reparsed.FormatMetas.Count);
        Assert.Equal(header.FilterMetas.Count, reparsed.FilterMetas.Count);
        Assert.Equal(header.Contigs.Count, reparsed.Contigs.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#CHROM\tPOS\n")]
    [InlineData("##INFO=<ID=X,Number=1,Type=Integer,Description=\"x\">\n#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n")]
    public async Task MissingFileformatLineThrows(string text)
    {
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidFileformatLineThrows()
    {
        var text = "##fileformat=VCFv4\n#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DataBeforeColumnLineThrows()
    {
        var text = "##fileformat=VCFv4.2\nchr1\t1\t.\tA\tG\t.\t.\t.\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WrongColumnNameThrows()
    {
        var text = "##fileformat=VCFv4.2\n#CHR\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task EmptySampleNameThrows()
    {
        var text = "##fileformat=VCFv4.2\n#CHROM\tPOS\tID\tREF\tALT\tQUAL\tFILTER\tINFO\tFORMAT\tNA00001\t\n";
        await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await VcfTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken));
    }
}

public class VcfVersionTests
{
    [Theory]
    [InlineData("VCFv4.0", 4, 0)]
    [InlineData("VCFv4.1", 4, 1)]
    [InlineData("VCFv4.2", 4, 2)]
    [InlineData("VCFv4.3", 4, 3)]
    [InlineData("VCFv4.10", 4, 10)]
    public void ParsesValidVersions(string text, int major, int minor)
    {
        var version = VcfVersion.Parse(text);
        Assert.Equal(major, version.Major);
        Assert.Equal(minor, version.Minor);
        Assert.Equal(text, version.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("VCF")]
    [InlineData("VCFv")]
    [InlineData("VCFv4")]
    [InlineData("VCFv4.")]
    [InlineData("VCFv.2")]
    [InlineData("VCFv0.2")]
    [InlineData("4.2")]
    [InlineData("BAMv4.2")]
    public void RejectsInvalidVersions(string text)
    {
        Assert.False(VcfVersion.TryParse(text, out _));
    }

    [Fact]
    public void ConstructingFromPartsRoundTrips()
    {
        var version = VcfVersion.Create(4, 2);
        Assert.Equal("VCFv4.2", version.ToString());
    }
}