using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Fastq;
using Genomics.Sequencing;

namespace Genomics.Pipeline.Stages;

/// <summary>
/// Writes reads to a FASTQ file and passes them downstream unchanged.
/// </summary>
public sealed class FastqSinkStage : IPipelineStage<Read, Read>
{
    private readonly string _outputPath;

    /// <summary>
    /// Initializes a new writer stage.
    /// </summary>
    /// <param name="outputPath">The FASTQ file to create.</param>
    /// <exception cref="GenomicsValidationException">When the path is empty.</exception>
    public FastqSinkStage(string outputPath)
    {
        ArgumentNullException.ThrowIfNull(outputPath);
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new GenomicsValidationException("The output path must be a non-empty string.", nameof(outputPath));
        }

        _outputPath = outputPath;
    }

    /// <summary>Gets the FASTQ file written by this stage.</summary>
    public string OutputPath => _outputPath;

    /// <summary>
    /// Writes each read and yields it unchanged.
    /// </summary>
    /// <param name="input">The incoming reads.</param>
    /// <param name="context">The shared execution context.</param>
    /// <param name="cancellationToken">The token that cancels the whole execution.</param>
    /// <returns>The written reads.</returns>
    public async IAsyncEnumerable<Read> ExecuteAsync(
        IAsyncEnumerable<Read> input,
        PipelineContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var stream = File.Create(_outputPath);
        await foreach (var read in input.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            var record = new FastqRecord(read.Name, read.Sequence.ToString(), read.Quality.ToAscii());
            await FastqWriter.WriteAsync(stream, record, cancellationToken).ConfigureAwait(false);
            yield return read;
        }
    }
}
