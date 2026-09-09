using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Vcf;
using Xunit;

public class VcfWriterTests
{
    private static async Task<string> WriteAllAsync(VcfHeader header, System.Collections.Generic.IEnumerable<VcfRecord> records, CancellationToken cancellationToken)
    {
        var stream = new MemoryStream();
        await VcfWriter.WriteAsync(stream, header, records, cancellationToken);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [Fact]
    public async Task RoundTripsHeaderAndRecords()
    {
        var header = await VcfReader.ReadHeaderAsync(VcfTestData.ToStream(VcfTestData.StandardHeader), TestContext.Current.CancellationToken);
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var text = await WriteAllAsync(header, records, TestContext.Current.CancellationToken);

        Assert.StartsWith("##fileformat=VCFv4.2\n", text);
        var reparsed = await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken);
        Assert.Equal(5, reparsed.Count);

        var original = records[0];
        var parsed = reparsed[0];
        Assert.Equal(original.Chromosome, parsed.Chromosome);
        Assert.Equal(original.Position, parsed.Position);
        Assert.Equal(original.Ids, parsed.Ids);
        Assert.Equal(original.Reference.ToString(), parsed.Reference.ToString());
        Assert.Equal(original.Alternates.Count, parsed.Alternates.Count);
        Assert.Equal(original.Quality, parsed.Quality);
        Assert.Equal(original.Filters, parsed.Filters);
        Assert.Equal(original.Info.ToString(), parsed.Info.ToString());
        Assert.Equal(original.FormatKeys, parsed.FormatKeys);
        Assert.Equal(original.Genotypes[0].Genotype, parsed.Genotypes[0].Genotype);
        Assert.Equal(original.Genotypes[1].Genotype, parsed.Genotypes[1].Genotype);
    }

    [Fact]
    public async Task CanonicalOutputMatchesRowFormat()
    {
        var header = await VcfReader.ReadHeaderAsync(VcfTestData.ToStream(VcfTestData.StandardHeader), TestContext.Current.CancellationToken);
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var text = await WriteAllAsync(header, records, TestContext.Current.CancellationToken);

        var lines = text.Split('\n');
        var row = lines.First(l => l.StartsWith("chr1\t10001\t"));
        Assert.Equal("chr1\t10001\trs145\tA\tG\t50\tq10\tDP=25;AF=0.5;DB;NS=2\tGT:GQ:DP\t0/1:35:25\t0/0:99:20", row);
    }

    [Fact]
    public async Task WriteHeaderOnlyWritesHeaderBlock()
    {
        var header = await VcfReader.ReadHeaderAsync(VcfTestData.ToStream(VcfTestData.StandardHeader), TestContext.Current.CancellationToken);
        var stream = new MemoryStream();
        await VcfWriter.WriteHeaderAsync(stream, header, TestContext.Current.CancellationToken);
        var text = Encoding.UTF8.GetString(stream.ToArray());

        Assert.Equal(VcfTestData.StandardHeader, text);
    }

    [Fact]
    public async Task WritesMissingAltAndInfoAsDot()
    {
        var header = await VcfReader.ReadHeaderAsync(VcfTestData.ToStream(VcfTestData.StandardHeader), TestContext.Current.CancellationToken);
        var records = await VcfTestData.ReadAllAsync(VcfTestData.StandardVcf, TestContext.Current.CancellationToken);
        var text = await WriteAllAsync(header, records, TestContext.Current.CancellationToken);

        var lines = text.Split('\n');
        Assert.Contains("\nchr1\t10005\t.\tG\t.\t.\tPASS\t.\tGT\t0/0\t0\n", text);
    }

    [Fact]
    public async Task AsyncEnumerableOverloadWritesAll()
    {
        var header = await VcfReader.ReadHeaderAsync(VcfTestData.ToStream(VcfTestData.StandardHeader), TestContext.Current.CancellationToken);
        var records = VcfReader.ReadAsync(VcfTestData.ToStream(VcfTestData.StandardVcf), TestContext.Current.CancellationToken);
        var stream = new MemoryStream();
        await VcfWriter.WriteAsync(stream, header, records, TestContext.Current.CancellationToken);
        var text = Encoding.UTF8.GetString(stream.ToArray());

        var reparsed = await VcfTestData.ReadAllAsync(text, TestContext.Current.CancellationToken);
        Assert.Equal(5, reparsed.Count);
    }

    [Fact]
    public async Task WriteNullArgumentsThrow()
    {
        var header = await VcfReader.ReadHeaderAsync(VcfTestData.ToStream(VcfTestData.StandardHeader), TestContext.Current.CancellationToken);
        var stream = new MemoryStream();

        await Assert.ThrowsAsync<System.ArgumentNullException>(async () => await VcfWriter.WriteAsync(stream, null!, System.Array.Empty<VcfRecord>(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<System.ArgumentNullException>(async () => await VcfWriter.WriteAsync(null!, header, new System.Collections.Generic.List<VcfRecord>(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<System.ArgumentNullException>(async () => await VcfWriter.WriteAsync(stream, header, (System.Collections.Generic.IEnumerable<VcfRecord>)null!, TestContext.Current.CancellationToken));
    }
}