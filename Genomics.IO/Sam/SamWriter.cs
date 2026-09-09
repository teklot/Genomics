using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Sam;

/// <summary>
/// Streaming SAM writer. Emits the header block followed by alignment records
/// in canonical form: the eleven fixed columns with <c>*</c>/0 for missing
/// values, then the optional fields in file order.
/// </summary>
public static class SamWriter
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Writes the header block to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write. The caller remains responsible for disposing it.</param>
    /// <param name="header">The header to write.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="header"/> is null.</exception>
    public static async Task WriteHeaderAsync(Stream stream, SamHeader header, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        using var writer = CreateTextWriter(stream);
        await WriteHeaderCore(writer, header, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes the header block followed by the given records.
    /// </summary>
    /// <param name="stream">The stream to write. The caller remains responsible for disposing it.</param>
    /// <param name="header">The header to write.</param>
    /// <param name="records">The records to write, in file order.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="header"/>, or <paramref name="records"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, SamHeader header, IEnumerable<SamRecord> records, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        if (records is null)
        {
            throw new ArgumentNullException(nameof(records));
        }

        using var writer = CreateTextWriter(stream);
        await WriteHeaderCore(writer, header, cancellationToken).ConfigureAwait(false);
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteAsync(record.ToString()).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Writes the header block followed by the records of the given asynchronous
    /// sequence.
    /// </summary>
    /// <param name="stream">The stream to write. The caller remains responsible for disposing it.</param>
    /// <param name="header">The header to write.</param>
    /// <param name="records">The records to write, as an asynchronous sequence.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="header"/>, or <paramref name="records"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, SamHeader header, IAsyncEnumerable<SamRecord> records, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        if (records is null)
        {
            throw new ArgumentNullException(nameof(records));
        }

        using var writer = CreateTextWriter(stream);
        await WriteHeaderCore(writer, header, cancellationToken).ConfigureAwait(false);
        await foreach (var record in records.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            await writer.WriteAsync(record.ToString()).ConfigureAwait(false);
        }
    }

    private static async Task WriteHeaderCore(TextWriter writer, SamHeader header, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await writer.WriteAsync(header.ToString()).ConfigureAwait(false);
    }

    private static StreamWriter CreateTextWriter(Stream stream) =>
        new(stream, Utf8NoBom, bufferSize: 1 << 16, leaveOpen: true);
}