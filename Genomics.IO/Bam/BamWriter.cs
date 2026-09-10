using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Sam;

namespace Genomics.IO.Bam;

/// <summary>
/// Streaming BAM writer. Encodes the header and alignment records into
/// BGZF-compressed binary BAM format.
/// </summary>
public static class BamWriter
{
    /// <summary>
    /// Buffers encoded records into BGZF blocks of up to the maximum block
    /// payload, so that many small records share one compressed block instead
    /// of each occupying its own block.
    /// </summary>
    private sealed class RecordBlockWriter
    {
        private const int MaxPayload = BgzfConstants.MaxBlockSize;

        private readonly BgzfWriter _bgzf;
        private readonly byte[] _buffer = new byte[MaxPayload];
        private int _length;

        public RecordBlockWriter(BgzfWriter bgzf)
        {
            _bgzf = bgzf;
        }

        public async ValueTask WriteAsync(byte[] encoded, CancellationToken cancellationToken)
        {
            if (_length != 0 && _length + encoded.Length > MaxPayload)
            {
                await FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            if (encoded.Length > MaxPayload)
            {
                await _bgzf.WriteBlockAsync(encoded, 0, encoded.Length, cancellationToken).ConfigureAwait(false);
                return;
            }

            Array.Copy(encoded, 0, _buffer, _length, encoded.Length);
            _length += encoded.Length;
        }

        public async ValueTask FlushAsync(CancellationToken cancellationToken)
        {
            if (_length == 0)
            {
                return;
            }

            await _bgzf.WriteBlockAsync(_buffer, 0, _length, cancellationToken).ConfigureAwait(false);
            _length = 0;
        }
    }
    /// <summary>
    /// Writes just the BAM header block to the given stream.
    /// </summary>
    /// <param name="stream">The stream to write. The caller remains responsible for disposing it.</param>
    /// <param name="header">The BAM header to write.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="header"/> is null.</exception>
    public static async Task WriteHeaderAsync(Stream stream, BamHeader header, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        using var bgzfWriter = new BgzfWriter(stream);
        var headerBytes = BamHeaderCodec.Encode(header.SamHeader, header.Sequences);
        await bgzfWriter.WriteBlockAsync(headerBytes, 0, headerBytes.Length, cancellationToken).ConfigureAwait(false);
        await bgzfWriter.FinalizeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes the BAM header followed by the given records.
    /// </summary>
    /// <param name="stream">The stream to write. The caller remains responsible for disposing it.</param>
    /// <param name="header">The BAM header to write.</param>
    /// <param name="records">The records to write, in file order.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="header"/>, or <paramref name="records"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, BamHeader header, IEnumerable<SamRecord> records, CancellationToken cancellationToken = default)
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

        using var bgzfWriter = new BgzfWriter(stream);
        var refMap = new ReferenceNameMap(header.Sequences);

        var headerBytes = BamHeaderCodec.Encode(header.SamHeader, header.Sequences);
        await bgzfWriter.WriteBlockAsync(headerBytes, 0, headerBytes.Length, cancellationToken).ConfigureAwait(false);

        var blockWriter = new RecordBlockWriter(bgzfWriter);
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var encoded = BamRecordCodec.Encode(record, refMap);
            await blockWriter.WriteAsync(encoded, cancellationToken).ConfigureAwait(false);
        }

        await blockWriter.FlushAsync(cancellationToken).ConfigureAwait(false);
        await bgzfWriter.FinalizeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes the BAM header followed by the records of the given asynchronous sequence.
    /// </summary>
    /// <param name="stream">The stream to write. The caller remains responsible for disposing it.</param>
    /// <param name="header">The BAM header to write.</param>
    /// <param name="records">The records to write, as an asynchronous sequence.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="header"/>, or <paramref name="records"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, BamHeader header, IAsyncEnumerable<SamRecord> records, CancellationToken cancellationToken = default)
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

        using var bgzfWriter = new BgzfWriter(stream);
        var refMap = new ReferenceNameMap(header.Sequences);

        var headerBytes = BamHeaderCodec.Encode(header.SamHeader, header.Sequences);
        await bgzfWriter.WriteBlockAsync(headerBytes, 0, headerBytes.Length, cancellationToken).ConfigureAwait(false);

        var blockWriter = new RecordBlockWriter(bgzfWriter);
        await foreach (var record in records.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            var encoded = BamRecordCodec.Encode(record, refMap);
            await blockWriter.WriteAsync(encoded, cancellationToken).ConfigureAwait(false);
        }

        await blockWriter.FlushAsync(cancellationToken).ConfigureAwait(false);
        await bgzfWriter.FinalizeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes a SAM header as a BAM file. The reference sequence dictionary
    /// is built automatically from the SAM header's <c>@SQ</c> lines.
    /// </summary>
    /// <param name="stream">The stream to write. The caller remains responsible for disposing it.</param>
    /// <param name="samHeader">The SAM header to encode.</param>
    /// <param name="records">The records to write, as an asynchronous sequence.</param>
    /// <param name="cancellationToken">A token to observe while writing.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="samHeader"/>, or <paramref name="records"/> is null.</exception>
    public static async Task WriteAsync(Stream stream, SamHeader samHeader, IAsyncEnumerable<SamRecord> records, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (samHeader is null)
        {
            throw new ArgumentNullException(nameof(samHeader));
        }

        if (records is null)
        {
            throw new ArgumentNullException(nameof(records));
        }

        var sequences = new List<ReferenceSequence>(samHeader.Sequences.Count);
        foreach (var seq in samHeader.Sequences)
        {
            sequences.Add(new ReferenceSequence(seq.Name, (int)seq.Length));
        }

        var bamHeader = new BamHeader(samHeader, sequences);
        await WriteAsync(stream, bamHeader, records, cancellationToken).ConfigureAwait(false);
    }
}
