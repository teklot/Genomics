using System.Collections.Generic;
using System.Threading;

namespace Genomics.Pipeline;

/// <summary>
/// A typed streaming transformation from one record sequence to another.
/// </summary>
/// <typeparam name="TInput">The record type consumed by the stage.</typeparam>
/// <typeparam name="TOutput">The record type produced by the stage.</typeparam>
public interface IPipelineStage<in TInput, out TOutput>
{
    /// <summary>
    /// Transforms the input stream. Implementations must stream lazily and honor
    /// the cancellation token carried by the context.
    /// </summary>
    /// <param name="input">The upstream records.</param>
    /// <param name="context">The shared execution context.</param>
    /// <param name="cancellationToken">The token that cancels the whole execution.</param>
    /// <returns>The downstream records.</returns>
    IAsyncEnumerable<TOutput> ExecuteAsync(
        IAsyncEnumerable<TInput> input,
        PipelineContext context,
        CancellationToken cancellationToken = default);
}
