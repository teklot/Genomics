using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;
using Genomics.IO.Sam;
using Genomics.Sequencing;
using Xunit;

public class BamRegionQueryTests
{
    private static BamIndex EmptyIndex(BamHeader header) =>
        new(Enumerable.Range(0, header.Sequences.Count)
            .Select(_ => new BamReferenceIndex(Array.Empty<BamBin>(), Array.Empty<BamVirtualOffset>()))
            .ToArray());
    [Theory]
    [InlineData(0, 16384, new int[] { 0, 1, 9, 73, 585, 4681 })]
    [InlineData(1 << 26, (1 << 26) + 1, new int[] { 0, 2, 17, 137, 1097, 8777 })]
    [InlineData(16384, 16385, new int[] { 0, 1, 9, 73, 585, 4682 })]
    [InlineData(1000, 1001, new int[] { 0, 1, 9, 73, 585, 4681 })]
    public void Reg2BinsReturnsSpecCandidates(int start, int end, int[] expected)
    {
        Assert.Equal(expected, BamEncoding.Reg2Bins(start, end));
    }

    [Fact]
    public void Reg2BinsWholeChromosomeIncludesAllLevels()
    {
        const int start = 0;
        const int end = 1 << 29;

        var expected = new List<int> { 0 };
        int[] shifts = { 26, 23, 20, 17, 14 };
        int[] bases = { 1, 9, 73, 585, 4681 };
        for (var i = 0; i < shifts.Length; i++)
        {
            for (var k = bases[i] + (start >> shifts[i]); k <= bases[i] + ((end - 1) >> shifts[i]); k++)
            {
                expected.Add(k);
            }
        }

        Assert.Equal(expected, BamEncoding.Reg2Bins(start, end));
    }

    [Fact]
    public async Task ReadRegionAsyncReturnsOverlappingRecords()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var header = await BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(stream, header, TestContext.Current.CancellationToken);

        using var query = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var records = await BamReader
            .ReadRegionAsync(query, header, index, "chr1", 9950, 10205, TestContext.Current.CancellationToken)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.All(records, r => Assert.Equal("READ01", r.QName));
        Assert.Equal(10000, records[0].Pos);
        Assert.Equal(10200, records[1].Pos);
        Assert.Distinct(records);
    }

    [Fact]
    public async Task ReadRegionAsyncSingleBaseRegionMatchesOneRecord()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var header = await BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(stream, header, TestContext.Current.CancellationToken);

        using var query = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var records = await BamReader
            .ReadRegionAsync(query, header, index, "chr1", 10000, 10000, TestContext.Current.CancellationToken)
            .ToListAsync(TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal("READ01", record.QName);
    }

    [Fact]
    public async Task ReadRegionAsyncOnSecondReferenceFindsRecords()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var header = await BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(stream, header, TestContext.Current.CancellationToken);

        using var query = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var records = await BamReader
            .ReadRegionAsync(query, header, index, "chr2", 49990, 50030, TestContext.Current.CancellationToken)
            .ToListAsync(TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal("READ06", record.QName);
    }

    [Fact]
    public async Task ReadRegionAsyncSkipsFlankingRecords()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var header = await BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(stream, header, TestContext.Current.CancellationToken);

        using var query = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var records = await BamReader
            .ReadRegionAsync(query, header, index, "chr1", 1, 9999, TestContext.Current.CancellationToken)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Empty(records);
    }

    [Fact]
    public async Task ReadRegionAsyncUnknownReferenceYieldsNoRecords()
    {
        using var stream = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var header = await BamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(stream, header, TestContext.Current.CancellationToken);

        using var query = await BamTestData.CreateSyntheticBamAsync(TestContext.Current.CancellationToken);
        var records = await BamReader
            .ReadRegionAsync(query, header, index, "chrX", 1, 1000, TestContext.Current.CancellationToken)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Empty(records);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ReadRegionAsyncRejectsNonOneBasedStart(int start)
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(TestContext.Current.CancellationToken);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BamReader.ReadRegionAsync(Stream.Null, header, EmptyIndex(header), "chr1", start, 1000, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadRegionAsyncRejectsInvertedCoordinates()
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(TestContext.Current.CancellationToken);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BamReader.ReadRegionAsync(Stream.Null, header, EmptyIndex(header), "chr1", 200, 100, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadRegionAsyncValidatesIndexAgainstHeader()
    {
        var header = await BamTestData.CreateStandardBamHeaderAsync(TestContext.Current.CancellationToken);
        var mismatched = new BamIndex(new[] { new BamReferenceIndex(Array.Empty<BamBin>(), Array.Empty<BamVirtualOffset>()) });

        Assert.Throws<GenomicsIndexException>(() =>
            BamReader.ReadRegionAsync(Stream.Null, header, mismatched, "chr1", 1, 10, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadRegionAsyncIgnoresOtherReferenceRecordsPastQueryEnd()
    {
        var ct = TestContext.Current.CancellationToken;
        var header = await BamTestData.CreateStandardBamHeaderAsync(ct);
        var records = new System.Collections.Generic.List<SamRecord>
        {
            CreateRecord("OVR", "chr1", 100000),
            CreateRecord("QRY", "chr2", 50000),
        };

        using var bam = new MemoryStream();
        await BamWriter.WriteAsync(bam, header, records, ct);
        bam.Position = 0;
        var index = await BamIndexBuilder.BuildAsync(bam, header, ct);
        bam.Position = 0;

        var results = await BamReader
            .ReadRegionAsync(bam, header, index, "chr2", 50000, 50009, ct)
            .ToListAsync(ct);

        var record = Assert.Single(results);
        Assert.Equal("QRY", record.QName);
    }

    private static SamRecord CreateRecord(string qName, string rName, int pos)
    {
        return new SamRecord(
            qName,
            SamFlag.None,
            rName,
            pos,
            60,
            Cigar.Parse("10M"),
            "*",
            0,
            0,
            SamTestData.Sequence10,
            new QualityScores(SamTestData.Quality10),
            Array.Empty<SamTag>());
    }
}