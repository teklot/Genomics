using System;
using System.Diagnostics;
using System.Threading;

namespace Genomics.Pipeline;

/// <summary>
/// Per-execution state shared by every stage: cancellation, progress reporting,
/// counters, and the terminal result.
/// </summary>
public sealed class PipelineContext
{
    private int _processedCount;
    private int _failedCount;
    private Exception? _error;
    private readonly Stopwatch _stopwatch;

    /// <summary>
    /// Initializes a new execution context.
    /// </summary>
    /// <param name="options">The execution limits; defaults to <see cref="PipelineExecutionOptions.Default"/>.</param>
    /// <param name="cancellationToken">The token that cancels the whole execution.</param>
    /// <param name="progress">An optional progress sink called after each processed record.</param>
    public PipelineContext(
        PipelineExecutionOptions? options = null,
        CancellationToken cancellationToken = default,
        IProgress<PipelineProgress>? progress = null)
    {
        Options = options ?? PipelineExecutionOptions.Default;
        CancellationToken = cancellationToken;
        Progress = progress;
        _stopwatch = Stopwatch.StartNew();
    }

    /// <summary>Gets the execution limits.</summary>
    public PipelineExecutionOptions Options { get; }

    /// <summary>Gets the token that cancels the whole execution.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Gets the optional progress sink.</summary>
    public IProgress<PipelineProgress>? Progress { get; }

    /// <summary>Gets the number of records emitted by pipeline stages so far.</summary>
    public int ProcessedCount => Volatile.Read(ref _processedCount);

    /// <summary>Gets the number of stage failures recorded so far.</summary>
    public int FailedCount => Volatile.Read(ref _failedCount);

    /// <summary>Gets the terminal result, or <see langword="null"/> while execution is still running.</summary>
    public PipelineResult? Result { get; private set; }

    internal void RecordProcessed(string stageName)
    {
        var count = Interlocked.Increment(ref _processedCount);
        Progress?.Report(new PipelineProgress(stageName, count));
    }

    internal void RecordFailure(PipelineStageException error)
    {
        Interlocked.Increment(ref _failedCount);
        Interlocked.CompareExchange(ref _error, error, null);
    }

    internal void Complete(bool succeeded)
    {
        if (Result is not null)
        {
            return;
        }

        Result = new PipelineResult(succeeded && _error is null, ProcessedCount, FailedCount, _stopwatch.Elapsed, succeeded ? null : _error);
    }
}
