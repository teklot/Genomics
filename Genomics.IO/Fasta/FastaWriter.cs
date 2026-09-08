using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Fasta;

/// <summary>
/// FASTA writer. Writes records as UTF-8 text, wrapping sequence lines at a
/// configurable width (80 by default). The caller owns the target stream and
/// remains responsible for disposing it.
/// </summary>
public static class FastaWriter
{
    private const int DefaultLineWidth = 80;

    /// <summary>
    /// Writes a single record to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write to; flushed but left open.</param>
    /// <param name="record">The record to write.</param>
    /// <param name="lineWidth">The maximum sequence line width. Must be positive.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="record"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="lineWidth"/> is zero or negative.</exception>
    public static async Task WriteAsync(Stream stream, FastaRecord record, int lineWidth = DefaultLineWidth, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (record is null)
        {
            throw new ArgumentNullException(nameof(record));
        }

        if (lineWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lineWidth), "The FASTA line width must be positive.");
        }

        var textWriter = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 1 << 16, leaveOpen: true);
        await WriteRecordAsync(textWriter, record, lineWidth, cancellationToken).ConfigureAwait(false);
        await textWriter.FlushAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Writes an asynchronous sequence of records to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write to; flushed but left open.</param>
    /// <param name="records">The records to write, in order.</param>
    /// <param name="lineWidth">The maximum sequence line width. Must be positive.</param>
    /// <param name="cancellationToken">A token to observe while writing and enumerating.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="records"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="lineWidth"/> is zero or negative.</exception>
    public static async Task WriteAllAsync(Stream stream, IAsyncEnumerable<FastaRecord> records, int lineWidth = DefaultLineWidth, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (records is null)
        {
            throw new ArgumentNullException(nameof(records));
        }

        if (lineWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lineWidth), "The FASTA line width must be positive.");
        }

        var textWriter = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 1 << 16, leaveOpen: true);
        await foreach (var record in records.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await WriteRecordAsync(textWriter, record, lineWidth, cancellationToken).ConfigureAwait(false);
        }

        await textWriter.FlushAsync().ConfigureAwait(false);
    }

    private static async Task WriteRecordAsync(StreamWriter textWriter, FastaRecord record, int lineWidth, CancellationToken cancellationToken)
    {
        await textWriter.WriteAsync('>').ConfigureAwait(false);
        await textWriter.WriteAsync(record.Header.ToString()).ConfigureAwait(false);
        await textWriter.WriteAsync('\n').ConfigureAwait(false);

        var sequence = record.Sequence;
        if (sequence.Length == 0)
        {
            return;
        }

        var buffer = new char[Math.Min(lineWidth, sequence.Length)];
        for (var i = 0; i < sequence.Length; i += lineWidth)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var count = Math.Min(lineWidth, sequence.Length - i);
            sequence.CopyTo(i, buffer, 0, count);
            await textWriter.WriteAsync(buffer, 0, count).ConfigureAwait(false);
            await textWriter.WriteAsync('\n').ConfigureAwait(false);
        }
    }
}