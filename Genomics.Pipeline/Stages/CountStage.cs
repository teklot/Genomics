using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.Pipeline.Stages;

/// <summary>
/// Emits a single count after consuming all upstream records.
/// </summary>
/// <typeparam name="T">The record type being counted.</typeparam>
public sealed class CountStage<T> : IPipelineStage<T, long>
{
    /// <summary>
    /// Counts the incoming records and yields the total once.
    /// </summary>
    /// <param name="input">The incoming records.</param>
    /// <param name="context">The shared execution context.</param>
    /// <param name="cancellationToken">The token that cancels the whole execution.</param>
    /// <returns>A single record holding the number of inputs.</returns>
    public async IAsyncEnumerable<long> ExecuteAsync(
        IAsyncEnumerable<T> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        long count = 0;
        await foreach (var _ in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            count++;
        }

        yield return count;
    }
}
