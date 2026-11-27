using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.Pipeline;
using Genomics.Pipeline.Stages;
using Genomics.Sequencing;
using Xunit;

public class PipelineExecutionTests
{
    [Fact]
    public void Options_RejectsConcurrencyBelowOne()
    {
        var error = Assert.Throws<GenomicsValidationException>(() => new PipelineExecutionOptions(0));
        Assert.Contains("concurrency", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Options_DefaultHasOneRecordInFlight()
    {
        Assert.Equal(1, PipelineExecutionOptions.Default.MaxConcurrency);
    }

    [Fact]
    public async Task ExecuteAsync_ComposesStagesInOrder()
    {
        var pipeline = new Pipeline<int, int>(new TestSelectStage<int, int>(value => value + 1))
            .Then(new TestWhereStage<int>(value => value % 2 == 0))
            .Then(new TestSelectStage<int, int>(value => value * 10));

        var values = Enumerable.Range(0, 8).ToArray();

        Assert.Equal(new[] { 20, 40, 60, 80 }, await CollectAsync(pipeline, values));
    }

    [Fact]
    public async Task ExecuteAsync_ReportsResultAndProgress()
    {
        var progress = new CollectProgress<PipelineProgress>();
        var context = new PipelineContext(progress: progress);
        var pipeline = new Pipeline<int, int>(new TestSelectStage<int, int>(value => value))
            .Then(new TestWhereStage<int>(value => value > 1));

        await CollectAsync(pipeline, new[] { 1, 2, 3 }, context);

        Assert.True(context.Result!.Succeeded);
        Assert.Equal(5, context.Result.ProcessedCount);
        Assert.Equal(0, context.Result.FailedCount);
        Assert.Equal(context.Result.ProcessedCount, context.ProcessedCount);
        Assert.Equal(5, progress.Items.Count);
        Assert.All(progress.Items, item => Assert.True(item.ProcessedCount > 0));
    }

    [Fact]
    public async Task ExecuteAsync_CancellationStopsExecution()
    {
        using var cancellation = new CancellationTokenSource();
        var context = new PipelineContext();
        var pipeline = new Pipeline<int, int>(new TestSelectStage<int, int>(value => value));
        var observed = new List<int>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var item in pipeline.ExecuteAsync(
                PipelineInput.FromItems(Enumerable.Range(0, 100), cancellation.Token),
                context,
                cancellation.Token))
            {
                observed.Add(item);
                cancellation.Cancel();
            }
        });

        Assert.NotEmpty(observed);
        Assert.True(observed.Count < 100);
        Assert.False(context.Result!.Succeeded);
    }

    [Fact]
    public async Task ExecuteAsync_FailurePropagatesWithStageName()
    {
        var context = new PipelineContext();
        var pipeline = new Pipeline<int, int>(new TestSelectStage<int, int>(value => value))
            .Then(new TestFailingStage<int>());

        var error = await Assert.ThrowsAsync<PipelineStageException>(async () =>
        {
            await foreach (var _ in pipeline.ExecuteAsync(PipelineInput.FromItems(new[] { 1, 2, 3 }, TestContext.Current.CancellationToken), context, TestContext.Current.CancellationToken))
            {
            }
        });

        Assert.Contains("TestFailingStage", error.StageName);
        Assert.IsType<InvalidOperationException>(error.InnerException);
        Assert.False(context.Result!.Succeeded);
        Assert.Equal(1, context.Result.FailedCount);
        Assert.Same(error, context.Result.Error);
    }

    [Fact]
    public async Task ExecuteAsync_LimitsConcurrency()
    {
        var monitor = new TestConcurrencyStage<int>();
        var pipeline = new Pipeline<int, int>(monitor, new PipelineExecutionOptions(2));
        var values = Enumerable.Range(0, 12).ToArray();

        Assert.Equal(values, await CollectAsync(pipeline, values));
        Assert.InRange(monitor.Maximum, 1, 2);
    }

    [Fact]
    public async Task ExecuteAsync_RunsStagesConcurrently()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            timeout.Token,
            TestContext.Current.CancellationToken);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pipeline = new Pipeline<int, int>(new TestHandshakeSourceStage(started.Task))
            .Then(new TestHandshakeSinkStage(started));
        var results = new List<int>();

        await foreach (var item in pipeline.ExecuteAsync(
            PipelineInput.FromItems(Array.Empty<int>(), linked.Token),
            new PipelineContext(),
            linked.Token))
        {
            results.Add(item);
        }

        Assert.Equal(new[] { 1, 2 }, results);
    }

    [Fact]
    public async Task ExecuteAsync_AppliesBackpressureToTheSource()
    {
        using var cancellation = new CancellationTokenSource();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var produced = new TestCountingStage<string>();
        var pipeline = new Pipeline<string, string>(produced, new PipelineExecutionOptions(2))
            .Then(new TestBlockingStage<string>(gate.Task))
            .Then(new TestSelectStage<string, string>(value => value));

        await using var enumerator = pipeline.ExecuteAsync(
            PipelineInput.FromItems(new[] { "a", "b", "c", "d", "e" }, cancellation.Token),
            new PipelineContext(),
            cancellation.Token).GetAsyncEnumerator(cancellation.Token);

        var first = enumerator.MoveNextAsync().AsTask();
        try
        {
            await Task.Delay(50, cancellation.Token);
            Assert.True(produced.Count <= 4, $"the source produced {produced.Count} records before the sink drained");
        }
        finally
        {
            gate.TrySetResult();
        }

        Assert.True(await first);
    }

    [Fact]
    public async Task FastqPipeline_ReadsFiltersWritesAndCounts()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"genomics-pipeline-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var input = Path.Combine(directory, "reads.fastq");
            var output = Path.Combine(directory, "kept.fastq");
            await File.WriteAllTextAsync(input, Fastq, TestContext.Current.CancellationToken);

            var options = new PipelineExecutionOptions(2);
            var context = new PipelineContext(options, TestContext.Current.CancellationToken);
            var pipeline = new Pipeline<string, Read>(new FastqSourceStage(), options)
                .Then(new ReadQualityFilterStage(20))
                .Then(new FastqSinkStage(output))
                .Then(new CountStage<Read>());

            var counts = new List<long>();
            await foreach (var count in pipeline.ExecuteAsync(
                PipelineInput.FromItems(new[] { input }, TestContext.Current.CancellationToken),
                context,
                TestContext.Current.CancellationToken))
            {
                counts.Add(count);
            }

            Assert.Equal(new long[] { 3 }, counts);
            Assert.True(context.Result!.Succeeded);

            var written = await File.ReadAllTextAsync(output, TestContext.Current.CancellationToken);
            Assert.Contains("@r1", written, StringComparison.Ordinal);
            Assert.Contains("@r3", written, StringComparison.Ordinal);
            Assert.Contains("@r4", written, StringComparison.Ordinal);
            Assert.DoesNotContain("@r2", written, StringComparison.Ordinal);
            Assert.Equal(3, written.Split('\n').Count(line => line.StartsWith("@r", StringComparison.Ordinal)));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task FastqSourceStage_MissingFileReportsStageFailure()
    {
        var context = new PipelineContext();
        var pipeline = new Pipeline<string, Read>(new FastqSourceStage());

        var error = await Assert.ThrowsAsync<PipelineStageException>(async () =>
        {
            await foreach (var _ in pipeline.ExecuteAsync(
                PipelineInput.FromItems(new[] { Path.Combine(Path.GetTempPath(), "missing.fastq") }, TestContext.Current.CancellationToken),
                context,
                TestContext.Current.CancellationToken))
            {
            }
        });

        Assert.Contains(nameof(FastqSourceStage), error.StageName);
        Assert.IsType<FileNotFoundException>(error.InnerException);
    }

    [Fact]
    public void QualityFilter_RejectsNegativeThreshold() =>
        Assert.Throws<GenomicsValidationException>(() => new ReadQualityFilterStage(-1));

    [Fact]
    public void Sink_RejectsEmptyPath() =>
        Assert.Throws<GenomicsValidationException>(() => new FastqSinkStage("  "));

    [Fact]
    public async Task PipelineInput_StreamsItemsInOrder()
    {
        var values = new[] { 3, 1, 2 };
        Assert.Equal(values, await CollectAsync(new Pipeline<int, int>(new TestSelectStage<int, int>(value => value)), values));
    }

    private const string Fastq =
        "@r1\nACGT\n+\nIIII\n" +
        "@r2\nACGT\n+\n++++\n" +
        "@r3\nAAAA\n+\nIIII\n" +
        "@r4\nCCCC\n+\n5555\n";

    private static async Task<List<TOutput>> CollectAsync<TInput, TOutput>(
        Pipeline<TInput, TOutput> pipeline,
        IEnumerable<TInput> values,
        PipelineContext? context = null)
    {
        var results = new List<TOutput>();
        await foreach (var item in pipeline.ExecuteAsync(
            PipelineInput.FromItems(values, TestContext.Current.CancellationToken),
            context ?? new PipelineContext(),
            TestContext.Current.CancellationToken))
        {
            results.Add(item);
        }

        return results;
    }
}

internal sealed class TestSelectStage<TInput, TOutput> : IPipelineStage<TInput, TOutput>
{
    private readonly Func<TInput, TOutput> _selector;

    internal TestSelectStage(Func<TInput, TOutput> selector) => _selector = selector;

    public async IAsyncEnumerable<TOutput> ExecuteAsync(
        IAsyncEnumerable<TInput> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            yield return _selector(item);
        }
    }
}

internal sealed class TestWhereStage<T> : IPipelineStage<T, T>
{
    private readonly Func<T, bool> _predicate;

    internal TestWhereStage(Func<T, bool> predicate) => _predicate = predicate;

    public async IAsyncEnumerable<T> ExecuteAsync(
        IAsyncEnumerable<T> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (_predicate(item))
            {
                yield return item;
            }
        }
    }
}

internal sealed class TestFailingStage<T> : IPipelineStage<T, T>
{
    public async IAsyncEnumerable<T> ExecuteAsync(
        IAsyncEnumerable<T> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            yield return item;
            throw new InvalidOperationException("deliberate stage failure");
        }
    }
}

internal sealed class TestConcurrencyStage<T> : IPipelineStage<T, T>
{
    private int _current;
    private int _maximum;

    internal int Maximum => Volatile.Read(ref _maximum);

    public async IAsyncEnumerable<T> ExecuteAsync(
        IAsyncEnumerable<T> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            var active = Interlocked.Increment(ref _current);
            if (active > Volatile.Read(ref _maximum))
            {
                Volatile.Write(ref _maximum, active);
            }

            try
            {
                await Task.Delay(5, cancellationToken).ConfigureAwait(false);
                yield return item;
            }
            finally
            {
                Interlocked.Decrement(ref _current);
            }
        }
    }
}

internal sealed class TestHandshakeSourceStage : IPipelineStage<int, int>
{
    private readonly Task _downstreamStarted;

    internal TestHandshakeSourceStage(Task downstreamStarted) => _downstreamStarted = downstreamStarted;

    public async IAsyncEnumerable<int> ExecuteAsync(
        IAsyncEnumerable<int> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var _ in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
        }

        yield return 1;
        await _downstreamStarted.WaitAsync(cancellationToken).ConfigureAwait(false);
        yield return 2;
    }
}

internal sealed class TestHandshakeSinkStage : IPipelineStage<int, int>
{
    private readonly TaskCompletionSource _started;

    internal TestHandshakeSinkStage(TaskCompletionSource started) => _started = started;

    public async IAsyncEnumerable<int> ExecuteAsync(
        IAsyncEnumerable<int> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (item == 1)
            {
                _started.TrySetResult();
            }

            yield return item;
        }
    }
}

internal sealed class TestCountingStage<T> : IPipelineStage<T, T>
{
    private int _count;

    internal int Count => Volatile.Read(ref _count);

    public async IAsyncEnumerable<T> ExecuteAsync(
        IAsyncEnumerable<T> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            Interlocked.Increment(ref _count);
            yield return item;
        }
    }
}

internal sealed class TestBlockingStage<T> : IPipelineStage<T, T>
{
    private readonly Task _gate;

    internal TestBlockingStage(Task gate) => _gate = gate;

    public async IAsyncEnumerable<T> ExecuteAsync(
        IAsyncEnumerable<T> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            yield return item;
        }
    }
}

internal sealed class CollectProgress<T> : IProgress<T>
{
    internal List<T> Items { get; } = new();

    public void Report(T value) => Items.Add(value);
}
