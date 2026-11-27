using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.Pipeline;

/// <summary>
/// Creates source streams for pipelines that do not read from a file.
/// </summary>
public static class PipelineInput
{
    /// <summary>
    /// Yields the supplied items in order.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The items to yield.</param>
    /// <param name="cancellationToken">A token that stops the stream.</param>
    /// <returns>A stream over the supplied items.</returns>
    public static async IAsyncEnumerable<T> FromItems<T>(
        IEnumerable<T> items,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return item;
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }
}
