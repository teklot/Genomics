using System.Collections.Generic;
using System.Threading;

namespace Genomics.Pipeline;

/// <summary>
/// A configured pipeline, independent of its input and output record types.
/// </summary>
public interface IPipeline
{
    /// <summary>Gets the execution limits applied to every stage.</summary>
    PipelineExecutionOptions Options { get; }
}

/// <summary>
/// A typed, linear composition of pipeline stages.
/// </summary>
/// <typeparam name="TInput">The record type entering the pipeline.</typeparam>
/// <typeparam name="TOutput">The record type leaving the pipeline.</typeparam>
public interface IPipeline<in TInput, out TOutput> : IPipeline
{
    /// <summary>
    /// Executes the pipeline over a stream of input records.
    /// </summary>
    /// <param name="input">The source records.</param>
    /// <param name="context">The execution context to populate.</param>
    /// <param name="cancellationToken">An additional cancellation token.</param>
    /// <returns>The records produced by the final stage.</returns>
    IAsyncEnumerable<TOutput> ExecuteAsync(
        IAsyncEnumerable<TInput> input,
        PipelineContext context,
        CancellationToken cancellationToken = default);
}
