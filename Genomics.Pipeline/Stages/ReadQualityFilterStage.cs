using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Genomics.Sequencing;

namespace Genomics.Pipeline.Stages;

/// <summary>
/// Keeps reads whose mean Phred score reaches a configured threshold.
/// </summary>
public sealed class ReadQualityFilterStage : IPipelineStage<Read, Read>
{
    private readonly int _minimumMeanQuality;

    /// <summary>
    /// Initializes a new filter stage.
    /// </summary>
    /// <param name="minimumMeanQuality">The smallest mean Phred score to keep.</param>
    /// <exception cref="GenomicsValidationException">When the threshold is negative.</exception>
    public ReadQualityFilterStage(int minimumMeanQuality)
    {
        if (minimumMeanQuality < 0)
        {
            throw new GenomicsValidationException("The mean quality threshold must be non-negative.", nameof(minimumMeanQuality));
        }

        _minimumMeanQuality = minimumMeanQuality;
    }

    /// <summary>Gets the smallest mean Phred score kept by this stage.</summary>
    public int MinimumMeanQuality => _minimumMeanQuality;

    /// <summary>
    /// Yields only the reads that meet the quality threshold.
    /// </summary>
    /// <param name="input">The incoming reads.</param>
    /// <param name="context">The shared execution context.</param>
    /// <param name="cancellationToken">The token that cancels the whole execution.</param>
    /// <returns>The kept reads.</returns>
    public async IAsyncEnumerable<Read> ExecuteAsync(
        IAsyncEnumerable<Read> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var read in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (read.Quality.Count == 0 || MeanQuality(read) >= _minimumMeanQuality)
            {
                yield return read;
            }
        }
    }

    private static int MeanQuality(Read read)
    {
        long total = 0;
        for (var i = 0; i < read.Quality.Count; i++)
        {
            total += read.Quality[i].Score;
        }

        return (int)(total / read.Quality.Count);
    }
}
