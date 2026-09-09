using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Sam;

namespace Genomics.IO.Bam;

/// <summary>
/// Streaming BAM reader. Reads BGZF blocks, decodes the binary header and
/// alignment records, and returns <see cref="SamRecord"/> instances through
/// the same model used by <see cref="SamReader"/>.
/// </summary>
public static class BamReader
{
    /// <summary>
    /// Reads the BAM header from the given stream.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>The parsed BAM header.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When the BAM header is malformed.</exception>
    public static async Task<BamHeader> ReadHeaderAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        using var bgzfReader = new BgzfReader(stream);
        var firstBlock = await bgzfReader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
        if (firstBlock is null)
        {
            throw new GenomicsFormatException("BAM file is empty.");
        }

        using var blockStream = new MemoryStream(
            firstBlock.Value.DecompressedData,
            0,
            firstBlock.Value.DecompressedSize);

        var (samHeader, sequences) = await BamHeaderCodec.DecodeAsync(blockStream, cancellationToken).ConfigureAwait(false);
        return new BamHeader(samHeader, sequences);
    }

    /// <summary>
    /// Reads the BAM header from the file at the given path.
    /// </summary>
    /// <param name="path">The path of the BAM file.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>The parsed BAM header.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When the BAM header is malformed.</exception>
    public static async Task<BamHeader> OpenHeaderAsync(string path, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        using var stream = OpenFile(path);
        return await ReadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads BAM alignment records from the given stream as an asynchronous sequence.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When a record is malformed.</exception>
    public static IAsyncEnumerable<SamRecord> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        return ReadCore(stream, cancellationToken);
    }

    /// <summary>
    /// Reads BAM alignment records from the file at the given path as an asynchronous sequence.
    /// </summary>
    /// <param name="path">The path of the BAM file.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>An asynchronous enumerable of the records in file order.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When a record is malformed.</exception>
    public static IAsyncEnumerable<SamRecord> OpenAsync(string path, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        return OpenCore(path, cancellationToken);
    }

    private static async IAsyncEnumerable<SamRecord> OpenCore(string path, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stream = OpenFile(path);
        await foreach (var record in ReadAsync(stream, cancellationToken).ConfigureAwait(false))
        {
            yield return record;
        }
    }

    private static async IAsyncEnumerable<SamRecord> ReadCore(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var bgzfReader = new BgzfReader(stream);
        var firstBlock = await bgzfReader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
        if (firstBlock is null)
        {
            yield break;
        }

        using var blockStream = new MemoryStream(
            firstBlock.Value.DecompressedData,
            0,
            firstBlock.Value.DecompressedSize);

        var (samHeader, sequences) = await BamHeaderCodec.DecodeAsync(blockStream, cancellationToken).ConfigureAwait(false);
        var refMap = new ReferenceNameMap(sequences);

        var buffer = new byte[BgzfConstants.MaxBlockSize + 256];
        var bufferPos = 0;
        var bufferLen = 0;

        BgzfBlock? currentBlock = firstBlock;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (bufferLen - bufferPos < 4)
            {
                var shift = bufferPos;
                if (shift > 0 && bufferLen > shift)
                {
                    Array.Copy(buffer, shift, buffer, 0, bufferLen - shift);
                }

                bufferLen -= shift;
                bufferPos = 0;

                while (bufferLen < 4)
                {
                    currentBlock = await bgzfReader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
                    if (currentBlock is null)
                    {
                        yield break;
                    }

                    var bd = currentBlock.Value.DecompressedData;
                    var bl = currentBlock.Value.DecompressedSize;
                    var space = buffer.Length - bufferLen;
                    var toCopy = Math.Min(bl, space);
                    Array.Copy(bd, 0, buffer, bufferLen, toCopy);
                    bufferLen += toCopy;
                }
            }

            var blockSize = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(bufferPos, 4));
            if (blockSize <= 0)
            {
                yield break;
            }

            var totalNeeded = 4 + blockSize;
            while (bufferLen - bufferPos < totalNeeded)
            {
                var shift = bufferPos;
                if (shift > 0 && bufferLen > shift)
                {
                    Array.Copy(buffer, shift, buffer, 0, bufferLen - shift);
                }

                bufferLen -= shift;
                bufferPos = 0;

                currentBlock = await bgzfReader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
                if (currentBlock is null)
                {
                    yield break;
                }

                var bd = currentBlock.Value.DecompressedData;
                var bl = currentBlock.Value.DecompressedData.Length;
                var space = buffer.Length - bufferLen;
                var toCopy = Math.Min(bl, space);
                Array.Copy(bd, 0, buffer, bufferLen, toCopy);
                bufferLen += toCopy;
            }

            var recordBytes = new byte[totalNeeded];
            Array.Copy(buffer, bufferPos, recordBytes, 0, totalNeeded);
            bufferPos += totalNeeded;

            yield return BamRecordCodec.Decode(recordBytes.AsSpan(4), refMap);
        }
    }

    private static FileStream OpenFile(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan);
}
