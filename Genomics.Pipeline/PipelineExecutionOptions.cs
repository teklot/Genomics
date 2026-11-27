using System;

namespace Genomics.Pipeline;

/// <summary>
/// Execution limits shared by every stage of a pipeline.
/// </summary>
public sealed record PipelineExecutionOptions
{
    /// <summary>
    /// Initializes a new execution configuration.
    /// </summary>
    /// <param name="maxConcurrency">The maximum number of records buffered between stages.</param>
    /// <exception cref="GenomicsValidationException">When the concurrency limit is less than one.</exception>
    public PipelineExecutionOptions(int maxConcurrency = 1)
    {
        if (maxConcurrency < 1)
        {
            throw new GenomicsValidationException("The concurrency limit must be at least one.", nameof(maxConcurrency));
        }

        MaxConcurrency = maxConcurrency;
    }

    /// <summary>Gets the default options: one record in flight between stages.</summary>
    public static PipelineExecutionOptions Default { get; } = new PipelineExecutionOptions();

    /// <summary>Gets the maximum number of records buffered between stages.</summary>
    public int MaxConcurrency { get; }
}
