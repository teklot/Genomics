namespace Genomics.Pipeline;

/// <summary>
/// A progress snapshot emitted after a stage processes one record.
/// </summary>
/// <param name="StageName">The name of the stage that processed the record.</param>
/// <param name="ProcessedCount">The total number of records processed so far.</param>
public sealed record PipelineProgress(string StageName, int ProcessedCount);
