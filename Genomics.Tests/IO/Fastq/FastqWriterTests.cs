using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Fastq;
using Xunit;

public class FastqWriterTests
{
    private static async Task<string> WriteToStringAsync(FastqRecord record)
    {
        using var stream = new MemoryStream();
        await FastqWriter.WriteAsync(stream, record, TestContext.Current.CancellationToken);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [Fact]
    public async Task WritesFourLines()
    {
        var text = await WriteToStringAsync(new FastqRecord("read1", "desc", "ACGT", "IIII"));
        Assert.Equal("@read1 desc\nACGT\n+\nIIII\n", text);
    }

    [Fact]
    public async Task OmitsDescriptionWhenEmpty()
    {
        var text = await WriteToStringAsync(new FastqRecord("read1", "ACGT", "IIII"));
        Assert.Equal("@read1\nACGT\n+\nIIII\n", text);
    }

    [Fact]
    public async Task DoesNotWrapLongLines()
    {
        var sequence = new string('A', 200);
        var quality = new string('I', 200);
        var text = await WriteToStringAsync(new FastqRecord("long", sequence, quality));
        Assert.Equal("@long\n" + sequence + "\n+\n" + quality + "\n", text);
    }

    [Fact]
    public async Task WriteAllAsyncWritesMultipleRecords()
    {
        var records = new FastqRecord[]
        {
            new("read1", "ACGT", "IIII"),
            new("read2", "TT", "!!"),
        };

        using var stream = new MemoryStream();
        await FastqWriter.WriteAllAsync(stream, ToAsyncEnumerable(records), TestContext.Current.CancellationToken);
        var text = Encoding.UTF8.GetString(stream.ToArray());

        Assert.Equal("@read1\nACGT\n+\nIIII\n@read2\nTT\n+\n!!\n", text);
    }

    [Fact]
    public async Task RoundTripsThroughReader()
    {
        var original = new List<FastqRecord>
        {
            new("read1", "machine:lane 1", "GGCTCACTTCCACCGCTTCT", "IIIIIIIIIIIIIIIIIIII"),
            new("read2", new string('A', 500), new string('!', 500)),
        };

        using var stream = new MemoryStream();
        await FastqWriter.WriteAllAsync(stream, ToAsyncEnumerable(original), TestContext.Current.CancellationToken);

        stream.Position = 0;
        var roundTripped = await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken);

        Assert.Equal(original, roundTripped);
    }

    [Fact]
    public async Task MultipleWritesToSameStreamConcatenate()
    {
        using var stream = new MemoryStream();
        await FastqWriter.WriteAsync(stream, new FastqRecord("read1", "ACGT", "IIII"), TestContext.Current.CancellationToken);
        await FastqWriter.WriteAsync(stream, new FastqRecord("read2", "TT", "!!"), TestContext.Current.CancellationToken);

        stream.Position = 0;
        var records = await FastqTestData.ReadAllAsync(stream, TestContext.Current.CancellationToken);

        Assert.Equal(2, records.Count);
        Assert.Equal("ACGT", records[0].Sequence);
        Assert.Equal("TT", records[1].Sequence);
    }

    [Fact]
    public async Task ThrowsOnNullStream() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => FastqWriter.WriteAsync(null!, new FastqRecord("read1", "ACGT", "IIII"), TestContext.Current.CancellationToken));

    [Fact]
    public async Task ThrowsOnNullRecord() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => FastqWriter.WriteAsync(new MemoryStream(), null!, TestContext.Current.CancellationToken));

    [Fact]
    public async Task ThrowsOnNullRecordSequence() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => FastqWriter.WriteAllAsync(new MemoryStream(), null!, TestContext.Current.CancellationToken));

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
            () => FastqWriter.WriteAsync(stream, new FastqRecord("read1", "ACGT", "IIII"), cancellationToken));
    }

    private static async Task AssertLongWriteHonoursCancellationAsync(CancellationTokenSource cts)
    {
        using var stream = new GatedWriteStream();

        var writeTask = FastqWriter.WriteAsync(
            stream,
            new FastqRecord("read1", new string('A', 20_000_000), new string('I', 20_000_000)),
            cts.Token);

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

    private static async IAsyncEnumerable<FastqRecord> ToAsyncEnumerable(IEnumerable<FastqRecord> records)
    {
        foreach (var record in records)
        {
            await Task.Yield();
            yield return record;
        }
    }
}