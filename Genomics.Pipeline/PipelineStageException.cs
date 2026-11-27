using System;

namespace Genomics.Pipeline;

/// <summary>
/// Reports a stage failure with the name of the stage that caused it.
/// </summary>
public sealed class PipelineStageException : GenomicsException
{
    /// <summary>
    /// Initializes a new instance for a failed stage.
    /// </summary>
    /// <param name="stageName">The name of the stage that failed.</param>
    /// <param name="innerException">The original failure.</param>
    public PipelineStageException(string stageName, Exception innerException)
        : base($"Pipeline stage '{stageName}' failed.", innerException)
    {
        StageName = stageName;
    }

    /// <summary>Gets the name of the stage that failed.</summary>
    public string StageName { get; }
}
