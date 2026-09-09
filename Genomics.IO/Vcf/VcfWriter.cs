using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Vcf;

/// <summary>
/// VCF writer. Writes a canonical header block followed by variant records as
/// UTF-8 text: one tab-separated row per record. The caller owns the target
/// stream and remains responsible for disposing it.
/// </summary>
public static class VcfWriter
{
    /// <summary>
    /// Writes just the header block to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write to; flushed but left open.</param>
    /// <param name="header">The header to write.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="header"/> is null.</exception>
    public static async Task WriteHeaderAsync(Stream stream, VcfHeader header, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        var textWriter = CreateTextWriter(stream);
        await textWriter.WriteAsync(header.ToString()).ConfigureAwait(false);
        await textWriter.FlushAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Writes a header and an asynchronous sequence of records to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write to; flushed but left open.</param>
    /// <param name="header">The header to write.</param>
    /// <param name="records">The records to write, in order.</param>
    /// <param name="cancellationToken">A token to observe while writing and enumerating.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="header"/> or <paramref name="records"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, VcfHeader header, IAsyncEnumerable<VcfRecord> records, CancellationToken cancellationToken = default)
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

        var textWriter = CreateTextWriter(stream);
        await textWriter.WriteAsync(header.ToString()).ConfigureAwait(false);
        await foreach (var record in records.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await WriteRecordAsync(textWriter, record).ConfigureAwait(false);
        }

        await textWriter.FlushAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Writes a header and a collection of records to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write to; flushed but left open.</param>
    /// <param name="header">The header to write.</param>
    /// <param name="records">The records to write, in order.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <returns>A task representing the asynchronous write operation.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="header"/> or <paramref name="records"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, VcfHeader header, IEnumerable<VcfRecord> records, CancellationToken cancellationToken = default)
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

        var textWriter = CreateTextWriter(stream);
        await textWriter.WriteAsync(header.ToString()).ConfigureAwait(false);
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await WriteRecordAsync(textWriter, record).ConfigureAwait(false);
        }

        await textWriter.FlushAsync().ConfigureAwait(false);
    }

    private static StreamWriter CreateTextWriter(Stream stream) =>
        new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 1 << 16, leaveOpen: true);

    private static Task WriteRecordAsync(StreamWriter textWriter, VcfRecord record)
    {
        if (record is null)
        {
            throw new ArgumentNullException(nameof(record));
        }

        return textWriter.WriteAsync($"{record}\n");
    }
}