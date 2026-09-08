using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Fasta;
using Xunit;

public class FastaWriterTests
{
    private static async Task<string> WriteToStringAsync(FastaRecord record, int lineWidth = 80)
    {
        using var stream = new MemoryStream();
        await FastaWriter.WriteAsync(stream, record, lineWidth, TestContext.Current.CancellationToken);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [Fact]
    public async Task WritesHeaderAndSequence()
    {
        var text = await WriteToStringAsync(new FastaRecord(new FastaHeader("chr1", "GRCh38"), "ACGT"));
        Assert.Equal(">chr1 GRCh38\nACGT\n", text);
    }

    [Fact]
    public async Task WrapsAtEightyByDefault()
    {
        var sequence = new string('A', 150);
        var text = await WriteToStringAsync(new FastaRecord(new FastaHeader("a"), sequence));
        Assert.Equal(">a\n" + new string('A', 80) + "\n" + new string('A', 70) + "\n", text);
    }

    [Fact]
    public async Task WrapsAtCustomLineWidth()
    {
        var sequence = new string('C', 40);
        var text = await WriteToStringAsync(new FastaRecord(new FastaHeader("a"), sequence), lineWidth: 10);
        Assert.Equal(">a\nCCCCCCCCCC\nCCCCCCCCCC\nCCCCCCCCCC\nCCCCCCCCCC\n", text);
    }

    [Fact]
    public async Task EmptySequenceWritesHeaderOnly()
    {
        var text = await WriteToStringAsync(new FastaRecord(new FastaHeader("a"), ""));
        Assert.Equal(">a\n", text);
    }

    [Fact]
    public async Task SequenceLengthIsExactMultipleOfWidth()
    {
        var sequence = new string('G', 80);
        var text = await WriteToStringAsync(new FastaRecord(new FastaHeader("a"), sequence));
        Assert.Equal(">a\n" + sequence + "\n", text);
    }

    [Fact]
    public async Task WriteAllAsyncWritesMultipleRecords()
    {
        var records = new FastaRecord[]
        {
            new(new FastaHeader("chr1"), "ACGT"),
            new(new FastaHeader("chr2"), "TTTT"),
        };

        using var stream = new MemoryStream();
        await FastaWriter.WriteAllAsync(stream, ToAsyncEnumerable(records), cancellationToken: TestContext.Current.CancellationToken);
        var text = Encoding.UTF8.GetString(stream.ToArray());

        Assert.Equal(">chr1\nACGT\n>chr2\nTTTT\n", text);
    }

    [Fact]
    public async Task RoundTripsThroughReader()
    {
        var original = new List<FastaRecord>
        {
            new(new FastaHeader("chr1", "GRCh38 chromosome 1"), "GGCTCACTTCCACCGCTTCTCTTTCTGCACAGCTAGTTCAGAATTCG"),
            new(new FastaHeader("chrM"), ""),
            new(new FastaHeader("chr2"), new string('T', 200)),
        };

        using var stream = new MemoryStream();
        await FastaWriter.WriteAllAsync(stream, ToAsyncEnumerable(original), cancellationToken: TestContext.Current.CancellationToken);

        stream.Position = 0;
        var roundTripped = await FastaTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken);

        Assert.Equal(original, roundTripped);
    }

    [Fact]
    public async Task MultipleWritesToSameStreamConcatenate()
    {
        using var stream = new MemoryStream();
        await FastaWriter.WriteAsync(stream, new FastaRecord(new FastaHeader("a"), "ACGT"), cancellationToken: TestContext.Current.CancellationToken);
        await FastaWriter.WriteAsync(stream, new FastaRecord(new FastaHeader("bc"), "TT"), cancellationToken: TestContext.Current.CancellationToken);

        stream.Position = 0;
        var records = await FastaTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("ACGT", records[0].Sequence);
        Assert.Equal("TT", records[1].Sequence);
    }

    [Fact]
    public async Task ThrowsOnNullStream() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => FastaWriter.WriteAsync(null!, new FastaRecord(new FastaHeader("a"), "ACGT"), cancellationToken: TestContext.Current.CancellationToken));

    [Fact]
    public async Task ThrowsOnNullRecord() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => FastaWriter.WriteAsync(new MemoryStream(), null!, cancellationToken: TestContext.Current.CancellationToken));

    [Fact]
    public async Task ThrowsOnNonPositiveLineWidth()
    {
        using var stream = new MemoryStream();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => FastaWriter.WriteAsync(stream, new FastaRecord(new FastaHeader("a"), "ACGT"), 0, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => FastaWriter.WriteAsync(stream, new FastaRecord(new FastaHeader("a"), "ACGT"), -1, TestContext.Current.CancellationToken));
    }

[Fact]
    public async Task PreCancelledTokenThrows()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        using var stream = new MemoryStream();
        await AssertWriteHonoursCancellationAsync(stream, cts.Token);
    }

    [Fact]
    public async Task LongSequenceHonoursCancellation()
    {
        using var cts = new CancellationTokenSource();
        await AssertLongWriteHonoursCancellationAsync(cts);
    }

    private static async Task AssertWriteHonoursCancellationAsync(Stream stream, CancellationToken cancellationToken)
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => FastaWriter.WriteAsync(stream, new FastaRecord(new FastaHeader("a"), "ACGT"), cancellationToken: cancellationToken));
    }

    private static async Task AssertLongWriteHonoursCancellationAsync(CancellationTokenSource cts)
    {
        using var stream = new GatedWriteStream();

        var writeTask = FastaWriter.WriteAsync(
            stream,
            new FastaRecord(new FastaHeader("a"), new string('A', 20_000_000)),
            cancellationToken: cts.Token);

        await stream.Entered.WaitAsync(TimeSpan.FromSeconds(10));
        cts.Cancel();
        stream.ReleaseWrite();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => writeTask);
    }

    /// <summary>
    /// Bocks the first underlying write until <see cref="ReleaseWrite"/> is called,
    /// so a test can cancel the token at a deterministic moment mid-write.
    /// </summary>
    private sealed class GatedWriteStream : Stream
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Entered => _entered.Task;

        public void ReleaseWrite() => _release.TrySetResult();

        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value)
        {
        }

        public override void Write(byte[] buffer, int offset, int count) => GateCore().GetAwaiter().GetResult();

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => GateCore();

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => new(GateCore());

        private async Task GateCore()
        {
            _entered.TrySetResult();
            await _release.Task.ConfigureAwait(false);
        }
    }

    private static async IAsyncEnumerable<FastaRecord> ToAsyncEnumerable(IEnumerable<FastaRecord> records)
    {
        foreach (var record in records)
        {
            await Task.Yield();
            yield return record;
        }
    }
}