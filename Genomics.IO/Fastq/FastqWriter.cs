using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Fastq;

/// <summary>
/// FASTQ writer. Writes records as UTF-8 text in the strict four-line profile:
/// one header, sequence, '+', and quality line each, no wrapping. The caller
/// owns the target stream and remains responsible for disposing it.
/// </summary>
public static class FastqWriter
{
    private const int ChunkSize = 1 << 16;

    /// <summary>
    /// Writes a single record to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write to; flushed but left open.</param>
    /// <param name="record">The record to write.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="record"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, FastqRecord record, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (record is null)
        {
            throw new ArgumentNullException(nameof(record));
        }

        var textWriter = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 1 << 16, leaveOpen: true);
        await WriteRecordAsync(textWriter, record, cancellationToken).ConfigureAwait(false);
        await textWriter.FlushAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Writes an asynchronous sequence of records to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write to; flushed but left open.</param>
    /// <param name="records">The records to write, in order.</param>
    /// <param name="cancellationToken">A token to observe while writing and enumerating.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="records"/> is null.</exception>
    public static async Task WriteAllAsync(Stream stream, IAsyncEnumerable<FastqRecord> records, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (records is null)
        {
            throw new ArgumentNullException(nameof(records));
        }

        var textWriter = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 1 << 16, leaveOpen: true);
        await foreach (var record in records.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await WriteRecordAsync(textWriter, record, cancellationToken).ConfigureAwait(false);
        }

        await textWriter.FlushAsync().ConfigureAwait(false);
    }

    private static async Task WriteRecordAsync(StreamWriter textWriter, FastqRecord record, CancellationToken cancellationToken)
    {
        await textWriter.WriteAsync('@').ConfigureAwait(false);
        await textWriter.WriteAsync(record.Id).ConfigureAwait(false);
        if (record.Description.Length > 0)
        {
            await textWriter.WriteAsync(' ').ConfigureAwait(false);
            await textWriter.WriteAsync(record.Description).ConfigureAwait(false);
        }

        await textWriter.WriteAsync('\n').ConfigureAwait(false);
        await WriteChunkedAsync(textWriter, record.Sequence, cancellationToken).ConfigureAwait(false);
        await textWriter.WriteAsync('\n').ConfigureAwait(false);
        await textWriter.WriteAsync('+').ConfigureAwait(false);
        await textWriter.WriteAsync('\n').ConfigureAwait(false);
        await WriteChunkedAsync(textWriter, record.Quality, cancellationToken).ConfigureAwait(false);
        await textWriter.WriteAsync('\n').ConfigureAwait(false);
    }

    private static async Task WriteChunkedAsync(StreamWriter textWriter, string text, CancellationToken cancellationToken)
    {
        var buffer = new char[Math.Min(ChunkSize, text.Length)];
        for (var i = 0; i < text.Length; i += ChunkSize)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var count = Math.Min(ChunkSize, text.Length - i);
            text.CopyTo(i, buffer, 0, count);
            await textWriter.WriteAsync(buffer, 0, count).ConfigureAwait(false);
        }
    }
}