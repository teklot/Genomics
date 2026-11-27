using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Fastq;
using Genomics.Sequencing;

namespace Genomics.Pipeline.Stages;

/// <summary>
/// Turns FASTQ file paths into typed reads using the streaming FASTQ reader.
/// </summary>
public sealed class FastqSourceStage : IPipelineStage<string, Read>
{
    /// <summary>
    /// Reads every supplied path and yields its records as typed reads.
    /// </summary>
    /// <param name="input">The FASTQ file paths.</param>
    /// <param name="context">The shared execution context.</param>
    /// <param name="cancellationToken">The token that cancels the whole execution.</param>
    /// <returns>The typed reads in file order.</returns>
    public async IAsyncEnumerable<Read> ExecuteAsync(
        IAsyncEnumerable<string> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var path in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new GenomicsValidationException("The FASTQ path must be a non-empty string.", nameof(path));
            }

            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The FASTQ file does not exist.", path);
            }

            await foreach (var record in FastqReader.OpenAsync(path, cancellationToken).ConfigureAwait(false))
            {
                yield return record.ToRead();
            }
        }
    }
}
