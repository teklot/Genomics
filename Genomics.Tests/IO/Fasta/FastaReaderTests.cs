using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Fasta;
using Xunit;

public class FastaReaderTests
{
    [Fact]
    public void ReadAsync_NullStreamThrows() =>
        Assert.Throws<ArgumentNullException>(() => FastaReader.ReadAsync(null!, TestContext.Current.CancellationToken));

    [Fact]
    public async Task ReadsSingleMultilineRecord()
    {
        var text = ">chr1 GRCh38.p14 chromosome 1\nGGCTCACTTCCACCGCTTCTCTTTCTGCACAGCTAGTTCAGAATTCG\nAGAGCCCTCAGGTTCCTCCTCGTTTTCTAAGGGTTAACTGCTGTG\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal("chr1", record.Header.Id);
        Assert.Equal("GRCh38.p14 chromosome 1", record.Header.Description);
        Assert.Equal(
            "GGCTCACTTCCACCGCTTCTCTTTCTGCACAGCTAGTTCAGAATTCGAGAGCCCTCAGGTTCCTCCTCGTTTTCTAAGGGTTAACTGCTGTG",
            record.Sequence);
    }

    [Fact]
    public async Task ReadsProteinHeader()
    {
        var text = ">sp|P04637|P53_HUMAN Tumor suppressor p53\nMEEPQSDPSVEPPLSQETFSDLWKLLPENNVLSPLPSQAMDDLMLSPDDIEQWFTEDPGP\n>sp|Q9Y261|P53BP_HUMAN p53-binding protein 1\nMADDEE\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("sp|P04637|P53_HUMAN", records[0].Header.Id);
        Assert.Equal("Tumor suppressor p53", records[0].Header.Description);
        Assert.Equal("MEEPQSDPSVEPPLSQETFSDLWKLLPENNVLSPLPSQAMDDLMLSPDDIEQWFTEDPGP", records[0].Sequence);
        Assert.Equal("sp|Q9Y261|P53BP_HUMAN", records[1].Header.Id);
    }

    [Fact]
    public async Task ReadsMultipleRecordsWithBlankLines()
    {
        var text = ">a\nACGT\n\n>bc\nTT\nGC\n\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("a", records[0].Header.Id);
        Assert.Equal("ACGT", records[0].Sequence);
        Assert.Equal("bc", records[1].Header.Id);
        Assert.Equal("TTGC", records[1].Sequence);
    }

    [Fact]
    public async Task IgnoresWhitespaceInSequenceLines()
    {
        var text = ">a\n AC G T \t\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal("ACGT", Assert.Single(records).Sequence);
    }

    [Fact]
    public async Task PreservesLowercaseSequence()
    {
        var text = ">a\nacgtAaCg\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal("acgtAaCg", Assert.Single(records).Sequence);
    }

    [Fact]
    public async Task SupportsEmptySequences()
    {
        var text = ">first\n>second\nACGT\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("first", records[0].Header.Id);
        Assert.Equal("", records[0].Sequence);
        Assert.Equal("ACGT", records[1].Sequence);
    }

    [Fact]
    public async Task EmptyFile_YieldsNoRecords()
    {
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(""), TestContext.Current.CancellationToken);
        Assert.Empty(records);
    }

    [Fact]
    public async Task WhitespaceOnlyFile_YieldsNoRecords()
    {
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream("\n \t\n\n"), TestContext.Current.CancellationToken);
        Assert.Empty(records);
    }

    [Fact]
    public async Task ThrowsWhenSequencePrecedesHeader()
    {
        var stream = FastaTestData.ToStream("ACGT\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastaTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnEmptyHeaderId()
    {
        var stream = FastaTestData.ToStream(">\nACGT\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastaTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnNulCharacter()
    {
        var stream = FastaTestData.ToStream(">a\nAC\0GT\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastaTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnControlCharacterInHeader()
    {
        var stream = FastaTestData.ToStream(">a\x01b\nACGT\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastaTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadsHugeSingleRecord()
    {
        var expected = new StringBuilder();
        expected.Append('>').Append("chr1").Append('\n');
        var sequence = new StringBuilder();
        for (var i = 0; i < 100_000; i++)
        {
            sequence.Append("ACGT");
        }

        expected.Append(sequence);
        expected.Append('\n');

        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(expected.ToString()), TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal(400_000, record.Sequence.Length);
        Assert.Equal(sequence.ToString(), record.Sequence);
    }

    [Fact]
    public async Task ReadsGzipStream()
    {
        var text = ">chrM human mitochondrion\nGATCACAGGTCTATCACCCTATTAACCACTCACGGGAGCTCTCCATGCAT\n>chr1\nACGT\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToGzipStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("GATCACAGGTCTATCACCCTATTAACCACTCACGGGAGCTCTCCATGCAT", records[0].Sequence);
        Assert.Equal("ACGT", records[1].Sequence);
    }

    [Fact]
    public async Task ReadsCrLfLineEndings()
    {
        var text = ">a\r\nACGT\r\n>bc\r\nTT\r\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("ACGT", records[0].Sequence);
    }

    [Fact]
    public async Task HeaderMidSequenceStartsNextRecord()
    {
        var text = ">a\nACGT\n>bc\nTT\n";
        var records = await FastaTestData.ReadAllAsync(FastaTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("ACGT", records[0].Sequence);
        Assert.Equal("TT", records[1].Sequence);
    }

[Fact]
    public async Task PreCancelledTokenThrows()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await AssertReadHonoursCancellationAsync(cts.Token);
    }

    private static async Task AssertReadHonoursCancellationAsync(CancellationToken cancellationToken)
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => FastaTestData.ReadAllAsync(FastaTestData.ToStream(">a\nACGT\n"), cancellationToken));
    }

    [Fact]
    public async Task ReaderDoesNotDisposeStream()
    {
        var stream = FastaTestData.ToStream(">a\nACGT\n");
        await FastaTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void OpenAsync_NullPathThrows() =>
        Assert.Throws<ArgumentNullException>(() => FastaReader.OpenAsync(null!, TestContext.Current.CancellationToken));

    [Fact]
    public async Task OpenAsync_MissingFileThrows()
    {
        var path = NewTempFastaPath("missing");
        await Assert.ThrowsAsync<FileNotFoundException>(async () =>
        {
            await foreach (var _ in FastaReader.OpenAsync(path, TestContext.Current.CancellationToken))
            {
            }
        });
    }

    [Fact]
    public async Task OpenAsync_ReadsPlainFile()
    {
        var path = NewTempFastaPath("plain");
        try
        {
            await File.WriteAllTextAsync(path, ">chr1\nACGT\nTTGC\n", TestContext.Current.CancellationToken);

            var records = await ReadFileAsync(path, TestContext.Current.CancellationToken);
            var record = Assert.Single(records);
            Assert.Equal("chr1", record.Header.Id);
            Assert.Equal("ACGTTTGC", record.Sequence);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_ReadsGzipFile()
    {
        var path = NewTempFastaPath("gzip") + ".gz";
        try
        {
            using (var file = File.Create(path))
            using (var gzip = new GZipStream(file, CompressionMode.Compress, leaveOpen: true))
            {
                var bytes = Encoding.UTF8.GetBytes(">chrM\nGATCACAGGTCTATCACCCTATTAACCACTCACGGGAGCTCTCCATGCAT\n");
                gzip.Write(bytes, 0, bytes.Length);
            }

            var records = await ReadFileAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal("chrM", Assert.Single(records).Header.Id);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string NewTempFastaPath(string prefix)
    {
        var directory = Path.Combine(Path.GetTempPath(), "Genomics.Tests");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, prefix + "-" + Guid.NewGuid().ToString("N") + ".fa");
    }

    private static async Task<List<FastaRecord>> ReadFileAsync(string path, CancellationToken cancellationToken)
    {
        var records = new List<FastaRecord>();
        await foreach (var record in FastaReader.OpenAsync(path, cancellationToken))
        {
            records.Add(record);
        }

        return records;
    }
}