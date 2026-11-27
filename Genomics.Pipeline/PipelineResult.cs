using System;

namespace Genomics.Pipeline;

/// <summary>
/// The terminal outcome of a pipeline execution.
/// </summary>
public sealed record PipelineResult
{
    internal PipelineResult(bool succeeded, int processedCount, int failedCount, TimeSpan elapsed, Exception? error)
    {
        Succeeded = succeeded;
        ProcessedCount = processedCount;
        FailedCount = failedCount;
        Elapsed = elapsed;
        Error = error;
    }

    /// <summary>Gets whether every stage completed successfully.</summary>
    public bool Succeeded { get; }

    /// <summary>Gets the number of records emitted by pipeline stages.</summary>
    public int ProcessedCount { get; }

    /// <summary>Gets the number of stage failures recorded during execution.</summary>
    public int FailedCount { get; }

    /// <summary>Gets the wall-clock duration of the execution.</summary>
    public TimeSpan Elapsed { get; }

    /// <summary>Gets the failure that ended the execution, if any.</summary>
    public Exception? Error { get; }
}
