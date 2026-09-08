using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Fastq;
using Xunit;

public class FastqReaderTests
{
    [Fact]
    public void ReadAsync_NullStreamThrows() =>
        Assert.Throws<ArgumentNullException>(() => FastqReader.ReadAsync(null!, TestContext.Current.CancellationToken));

    [Fact]
    public async Task ReadsSingleRecord()
    {
        var text = "@read1 machine:lane description here\nACGTACGT\n+\nIIIIIIII\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(text), TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal("read1", record.Id);
        Assert.Equal("machine:lane description here", record.Description);
        Assert.Equal("ACGTACGT", record.Sequence);
        Assert.Equal("IIIIIIII", record.Quality);
    }

    [Fact]
    public async Task ReadsRecordWithoutDescription()
    {
        var text = "@read1\nACGT\n+\nIIII\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(text), TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal("read1", record.Id);
        Assert.Equal(string.Empty, record.Description);
        Assert.Equal("ACGT", record.Sequence);
        Assert.Equal("IIII", record.Quality);
    }

    [Fact]
    public async Task ReadsMultipleRecords()
    {
        var text = "@read1\nACGT\n+\nIIII\n@read2\nTT\n+\n!!\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("read1", records[0].Id);
        Assert.Equal("IIII", records[0].Quality);
        Assert.Equal("read2", records[1].Id);
        Assert.Equal("TT", records[1].Sequence);
    }

    [Fact]
    public async Task HeaderStopsAtFirstWhitespace()
    {
        var text = "@read xyz\tstuff\nACGT\n+\nIIII\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(text), TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal("read", record.Id);
        Assert.Equal("xyz\tstuff", record.Description);
    }

    [Fact]
    public async Task PlusLineRepeatsIdIsAccepted()
    {
        var text = "@read1\nACGT\n+read1\nIIII\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal("read1", Assert.Single(records).Id);
    }

    [Fact]
    public async Task PlusLineRepeatsFullHeaderIsAccepted()
    {
        var text = "@read1 some notes\nACGT\n+read1 some notes\nIIII\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal("read1", Assert.Single(records).Id);
    }

    [Fact]
    public async Task EmptyFile_YieldsNoRecords()
    {
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(""), TestContext.Current.CancellationToken);
        Assert.Empty(records);
    }

    [Fact]
    public async Task ThrowsWhenRecordDoesNotStartWithAt()
    {
        var stream = FastqTestData.ToStream(">read1\nACGT\n+\nIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnBlankHeaderLine()
    {
        var stream = FastqTestData.ToStream("\nACGT\n+\nIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnWhitespaceOnlyHeaderLine()
    {
        var stream = FastqTestData.ToStream("   \nACGT\n+\nIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnEmptyId()
    {
        var stream = FastqTestData.ToStream("@\nACGT\n+\nIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenRecordEndsAfterHeader()
    {
        var stream = FastqTestData.ToStream("@read1\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenRecordEndsAfterTwoLines()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenRecordEndsAfterThreeLines()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\n+\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenSequenceLineIsBlank()
    {
        var stream = FastqTestData.ToStream("@read1\n\n+\nIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenQualityLineIsBlank()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\n+\n\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenSeparatorLineIsMissing()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\nIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenSeparatorLineHasMismatchedId()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\n+other\nIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsWhenSequenceAndQualityLengthsDiffer()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\n+\nIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnNulCharacter()
    {
        var stream = FastqTestData.ToStream("@read1\nAC\0GT\n+\nIIIIII\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ThrowsOnControlCharacterInQuality()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\n+\nII\x01I\n");
        await Assert.ThrowsAsync<GenomicsFormatException>(async () => await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadsCrLfLineEndings()
    {
        var text = "@read1\r\nACGT\r\n+\r\nIIII\r\n@read2\r\nTT\r\n+\r\n!!\r\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("ACGT", records[0].Sequence);
        Assert.Equal("read2", records[1].Id);
    }

    [Fact]
    public async Task ReadsGzipStream()
    {
        var text = "@read1\nACGTACGT\n+\nIIIIIIII\n@read2\nTT\n+\n!!\n";
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToGzipStream(text), TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("ACGTACGT", records[0].Sequence);
        Assert.Equal("!!", records[1].Quality);
    }

    [Fact]
    public async Task ReadsLongSingleLineRecord()
    {
        var builder = new StringBuilder();
        for (var i = 0; i < 100_000; i++)
        {
            builder.Append(i % 2 == 0 ? 'A' : 'G');
        }

        var bases = builder.ToString();
        var quality = new string('I', bases.Length);
        var records = await FastqTestData.ReadAllAsync(FastqTestData.ToStream($"@long\n{bases}\n+\n{quality}\n"), TestContext.Current.CancellationToken);

        var record = Assert.Single(records);
        Assert.Equal(bases.Length, record.Sequence.Length);
        Assert.Equal(bases, record.Sequence);
        Assert.Equal(quality, record.Quality);
    }

    [Fact]
    public async Task ReaderDoesNotDisposeStream()
    {
        var stream = FastqTestData.ToStream("@read1\nACGT\n+\nIIII\n");
        await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void OpenAsync_NullPathThrows() =>
        Assert.Throws<ArgumentNullException>(() => FastqReader.OpenAsync(null!, TestContext.Current.CancellationToken));

    [Fact]
    public async Task OpenAsync_MissingFileThrows()
    {
        var path = NewTempFastqPath("missing");
        await Assert.ThrowsAsync<FileNotFoundException>(async () =>
        {
            await foreach (var _ in FastqReader.OpenAsync(path, TestContext.Current.CancellationToken))
            {
            }
        });
    }

    [Fact]
    public async Task OpenAsync_ReadsPlainFile()
    {
        var path = NewTempFastqPath("plain");
        try
        {
            await File.WriteAllTextAsync(path, "@read1\nACGT\n+\nIIII\n", TestContext.Current.CancellationToken);

            var records = await ReadFileAsync(path, TestContext.Current.CancellationToken);
            var record = Assert.Single(records);
            Assert.Equal("read1", record.Id);
            Assert.Equal("ACGT", record.Sequence);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpenAsync_ReadsGzipFile()
    {
        var path = NewTempFastqPath("gzip") + ".gz";
        try
        {
            using (var file = File.Create(path))
            using (var gzip = new GZipStream(file, CompressionMode.Compress, leaveOpen: true))
            {
                var bytes = Encoding.UTF8.GetBytes("@read1\nACGT\n+\nIIII\n");
                gzip.Write(bytes, 0, bytes.Length);
            }

            var records = await ReadFileAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal("ACGT", Assert.Single(records).Sequence);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string NewTempFastqPath(string prefix)
    {
        var directory = Path.Combine(Path.GetTempPath(), "Genomics.Tests");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, prefix + "-" + Guid.NewGuid().ToString("N") + ".fastq");
    }

    private static async Task<List<FastqRecord>> ReadFileAsync(string path, CancellationToken cancellationToken)
    {
        var records = new List<FastqRecord>();
        await foreach (var record in FastqReader.OpenAsync(path, cancellationToken))
        {
            records.Add(record);
        }

        return records;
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
            () => FastqTestData.ReadAllAsync(FastqTestData.ToStream("@read1\nACGT\n+\nIIII\n"), cancellationToken));
    }
}