using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Genomics.Pipeline;

internal static class PipelineStreams
{
    internal static async IAsyncEnumerable<T> ReadAsync<T>(
        ChannelReader<object> reader,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (await reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
        {
            while (reader.TryRead(out var item))
            {
                yield return (T)item!;
            }
        }
    }
}
