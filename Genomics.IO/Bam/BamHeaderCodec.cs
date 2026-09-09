using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Sam;

namespace Genomics.IO.Bam;

/// <summary>
/// Encodes and decodes the BAM file header: magic number, text header
/// block, and reference sequence dictionary.
/// </summary>
internal static class BamHeaderCodec
{
    /// <summary>
    /// Encodes a SAM header and reference sequence dictionary into BAM header bytes.
    /// </summary>
    /// <param name="header">The SAM header.</param>
    /// <param name="sequences">The reference sequence dictionary.</param>
    /// <returns>The encoded header bytes.</returns>
    public static byte[] Encode(SamHeader header, IReadOnlyList<ReferenceSequence> sequences)
    {
        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        if (sequences is null)
        {
            throw new ArgumentNullException(nameof(sequences));
        }

        var headerText = header.ToString();
        var headerBytes = Encoding.UTF8.GetBytes(headerText);
        var nRef = sequences.Count;

        var result = new byte[4 + 4 + headerBytes.Length + 4];
        var p = 0;

        BamMagic.Value.CopyTo(result, p);
        p += 4;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), headerBytes.Length);
        p += 4;

        Array.Copy(headerBytes, 0, result, p, headerBytes.Length);
        p += headerBytes.Length;

        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(p), nRef);

        using var output = new MemoryStream();
        output.Write(result, 0, result.Length);

        foreach (var seq in sequences)
        {
            var nameBytes = Encoding.UTF8.GetBytes(seq.Name);
            var seqEntry = new byte[4 + nameBytes.Length + 1 + 4];
            BinaryPrimitives.WriteInt32LittleEndian(seqEntry.AsSpan(0), nameBytes.Length + 1);
            Array.Copy(nameBytes, 0, seqEntry, 4, nameBytes.Length);
            seqEntry[4 + nameBytes.Length] = 0;
            BinaryPrimitives.WriteInt32LittleEndian(seqEntry.AsSpan(4 + nameBytes.Length + 1), seq.Length);
            output.Write(seqEntry, 0, seqEntry.Length);
        }

        return output.ToArray();
    }

    /// <summary>
    /// Reads and decodes a BAM header from a stream.
    /// </summary>
    /// <param name="stream">The stream positioned after the BGZF decompression (raw decompressed bytes).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The parsed SAM header and reference sequence dictionary.</returns>
    public static async Task<(SamHeader SamHeader, List<ReferenceSequence> Sequences)> DecodeAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        var magic = new byte[4];
        if (!await ReadExactAsync(stream, magic, 0, 4, cancellationToken).ConfigureAwait(false))
        {
            throw new GenomicsFormatException("BAM file is too short to contain a magic number.");
        }

        if (!BamMagic.IsValid(magic))
        {
            throw new GenomicsFormatException($"Invalid BAM magic number: 0x{magic[0]:X2} 0x{magic[1]:X2} 0x{magic[2]:X2} 0x{magic[3]:X2}.");
        }

        var lText = await ReadInt32Async(stream, cancellationToken).ConfigureAwait(false);
        if (lText < 0)
        {
            throw new GenomicsFormatException($"Invalid header text length: {lText}.");
        }

        var headerTextBytes = new byte[lText];
        if (!await ReadExactAsync(stream, headerTextBytes, 0, lText, cancellationToken).ConfigureAwait(false))
        {
            throw new GenomicsFormatException("Truncated BAM header text.");
        }

        var headerText = Encoding.UTF8.GetString(headerTextBytes);
        SamHeader samHeader;
        if (string.IsNullOrWhiteSpace(headerText))
        {
            samHeader = SamHeader.Empty;
        }
        else
        {
            var textReader = new StringReader(headerText);
            var lineReader = new SamLineReader(textReader);
            var parsed = await SamHeaderParser.ParseAsync(lineReader, cancellationToken).ConfigureAwait(false);
            samHeader = parsed.Header;
        }

        var nRef = await ReadInt32Async(stream, cancellationToken).ConfigureAwait(false);
        if (nRef < 0)
        {
            throw new GenomicsFormatException($"Invalid reference sequence count: {nRef}.");
        }

        var sequences = new List<ReferenceSequence>(nRef);
        for (var i = 0; i < nRef; i++)
        {
            var lName = await ReadInt32Async(stream, cancellationToken).ConfigureAwait(false);
            if (lName < 1)
            {
                throw new GenomicsFormatException($"Invalid reference sequence name length: {lName} at index {i}.");
            }

            var nameBytes = new byte[lName];
            if (!await ReadExactAsync(stream, nameBytes, 0, lName, cancellationToken).ConfigureAwait(false))
            {
                throw new GenomicsFormatException($"Truncated reference sequence name at index {i}.");
            }

            var name = Encoding.UTF8.GetString(nameBytes, 0, lName - 1);

            var lRef = await ReadInt32Async(stream, cancellationToken).ConfigureAwait(false);
            if (lRef < 0)
            {
                throw new GenomicsFormatException($"Invalid reference sequence length at index {i}.");
            }

            sequences.Add(new ReferenceSequence(name, lRef));
        }

        return (samHeader, sequences);
    }

    private static async Task<bool> ReadExactAsync(Stream stream, byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        var totalRead = 0;
        while (totalRead < count)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var n = await stream.ReadAsync(buffer, offset + totalRead, count - totalRead, cancellationToken).ConfigureAwait(false);
            if (n == 0)
            {
                return false;
            }

            totalRead += n;
        }

        return true;
    }

    private static async Task<int> ReadInt32Async(Stream stream, CancellationToken cancellationToken)
    {
        var buf = new byte[4];
        if (!await ReadExactAsync(stream, buf, 0, 4, cancellationToken).ConfigureAwait(false))
        {
            throw new GenomicsFormatException("Unexpected end of BAM header.");
        }

        return BinaryPrimitives.ReadInt32LittleEndian(buf);
    }
}
