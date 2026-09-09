using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Sam;
using Xunit;

public class SamReaderTests
{
    [Fact]
    public async Task ReadsHeader()
    {
        var header = await SamTestData.ReadHeaderAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);

        Assert.Equal(2, header.Sequences.Count);
        Assert.Equal("chr1", header.Sequences[0].Name);
    }

    [Fact]
    public async Task ReadsAllRecords()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);

        Assert.Equal(9, records.Count);
        Assert.Equal("READ08", records[8].QName);
        Assert.Equal(6, records[8].Tags.Count);
    }

    [Fact]
    public async Task ReadsHeaderlessRecords()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.HeaderlessRecords, TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("READ01", records[0].QName);
    }

    [Fact]
    public async Task ReadsGzipStream()
    {
        using var stream = SamTestData.ToGzipStream(SamTestData.StandardSam);

        var header = await SamReader.ReadHeaderAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var records = new List<SamRecord>();
        await foreach (var record in SamReader.ReadAsync(stream, TestContext.Current.CancellationToken))
        {
            records.Add(record);
        }

        Assert.Equal("chr1", header.FindSequence("chr1")?.Name);
        Assert.Equal(9, records.Count);
    }

    [Fact]
    public async Task ReadsEmptyFile()
    {
        var records = await SamTestData.ReadAllAsync("", TestContext.Current.CancellationToken);

        Assert.Empty(records);
    }

    [Fact]
    public async Task ReadsHeaderOnlyFile()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardHeader, TestContext.Current.CancellationToken);

        Assert.Empty(records);
    }

    [Fact]
    public async Task OpenAsyncReadsPath()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await File.WriteAllTextAsync(path, SamTestData.StandardSam, TestContext.Current.CancellationToken);

            var records = new List<SamRecord>();
            await foreach (var record in SamReader.OpenAsync(path, TestContext.Current.CancellationToken))
            {
                records.Add(record);
            }
            Assert.Equal(9, records.Count);

            var header = await SamReader.OpenHeaderAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal("sample1", header.ReadGroups[0].Id);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task PermissiveContentPreservesUnknownReferenceNames()
    {
        var text = "@HD\tVN:1.6\n" +
            "@SQ\tSN:chrMT\tLN:1000\n" +
            "R\t0\tchrMT\t100\t60\t10M\t*\t0\t0\tACGTACGTAC\tIIIIIIIIII\n";

        var records = await SamTestData.ReadAllAsync(text, TestContext.Current.CancellationToken);

        Assert.Equal("chrMT", records[0].RName);
    }

    [Fact]
    public async Task PermissiveContentPreservesUnknownHeaderKinds()
    {
        var text = "@HD\tVN:1.6\n@ZZ\tcustom\nR\t0\t*\t0\t0\t*\t*\t0\t0\t*\t*\n";

        var header = await SamTestData.ReadHeaderAsync(text, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "@ZZ\tcustom" }, header.CustomLines);

        var records = await SamTestData.ReadAllAsync(text, TestContext.Current.CancellationToken);
        Assert.Single(records);
    }

    [Theory]
    [InlineData("R\tabc\t*\t0\t0\t*\t*\t0\t0\t*\t*\n", "FLAG")]
    [InlineData("R\t0\t*\t0\t256\t*\t*\t0\t0\t*\t*\n", "MAPQ")]
    [InlineData("R\t0\t*\t0\t0\t10Q\t*\t0\t0\t*\t*\n", "CIGAR")]
    [InlineData("R\t0\t*\t0\t0\t*\t*\t0\t0\t*\t*\tNM:x:0\n", "optional field")]
    [InlineData("R\t0\t*\t0\t0\t*\t*\t0\t0\t*\n", "columns")]
    [InlineData("R\t0\t*\t-5\t0\t*\t*\t0\t0\t*\t*\n", "POS")]
    public async Task StructuralErrorsAreReportedWithLineNumbers(string record, string expected)
    {
        var text = SamTestData.StandardHeader + record;

        var ex = await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await AssertDocuments(text));

        Assert.Contains(expected, ex.Message);
        Assert.Contains("line 8", ex.Message);
    }

    [Fact]
    public async Task BlankLineInsideRecordsFails()
    {
        var text = SamTestData.StandardHeader + "R\t0\t*\t0\t0\t*\t*\t0\t0\t*\t*\n\nR\t0\t*\t0\t0\t*\t*\t0\t0\t*\t*\n";

        var ex = await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await AssertDocuments(text));

        Assert.Contains("blank line", ex.Message);
    }

    [Fact]
    public async Task HeaderLineAfterRecordsFails()
    {
        var text = SamTestData.StandardHeader + "R\t0\t*\t0\t0\t*\t*\t0\t0\t*\t*\n@HD\tVN:1.6\n";

        var ex = await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await AssertDocuments(text));

        Assert.Contains("Unexpected header line", ex.Message);
    }

    [Fact]
    public async Task ControlCharactersAreRejected()
    {
        var text = "R\t0\t*\t0\t0\t*\t*\t0\t0\tA\u0001C\t*\n";

        var ex = await Assert.ThrowsAsync<GenomicsFormatException>(
            async () => await AssertDocuments(text));

        Assert.Contains("control character", ex.Message);
    }

    [Fact]
    public async Task CancellationStopsReading()
    {
        using var cts = new System.Threading.CancellationTokenSource();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            cts.Cancel();
            await foreach (var _ in SamReader.ReadAsync(SamTestData.ToStream(SamTestData.StandardSam), cts.Token))
            {
                break;
            }
        });
    }

    private static async Task AssertDocuments(string text)
    {
        await foreach (var _ in SamReader.ReadAsync(SamTestData.ToStream(text), TestContext.Current.CancellationToken))
        {
        }
    }
}