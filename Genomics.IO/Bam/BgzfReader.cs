using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Bam;

/// <summary>
/// Reads individual BGZF blocks from a stream. Each block is an independent
/// gzip member with a trailer containing CRC-32 and ISIZE. The reader
/// decompresses each block and verifies integrity before returning it.
/// </summary>
internal sealed class BgzfReader : IDisposable
{
    private readonly Stream _stream;
    private readonly byte[] _headerBuffer = new byte[BgzfConstants.BlockHeaderSize];
    private BamVirtualOffset? _pendingSeek;
    private BamVirtualOffset _currentVirtualOffset;
    private bool _disposed;

    /// <summary>
    /// Initializes a new <see cref="BgzfReader"/> over the given stream.
    /// </summary>
    /// <param name="stream">The underlying stream to read BGZF blocks from. The caller retains ownership.</param>
    public BgzfReader(Stream stream)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
    }

    /// <summary>
    /// Gets the current byte position in the underlying stream.
    /// </summary>
    public long Position => _stream.Position;

    /// <summary>
    /// Gets the virtual offset of the first byte not yet consumed by the reader:
    /// after reading a block this is the start of the following block, and after
    /// calling <see cref="SeekAsync"/> it is the seek target.
    /// </summary>
    public BamVirtualOffset CurrentVirtualOffset => _currentVirtualOffset;

    /// <summary>
    /// Positions the reader so the next <see cref="ReadNextBlockAsync"/> returns
    /// the block at <paramref name="virtualOffset"/> with its first
    /// <see cref="BamVirtualOffset.IntraBlockOffset"/> bytes of payload already consumed.
    /// </summary>
    /// <param name="virtualOffset">The virtual offset to seek to.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    public ValueTask SeekAsync(BamVirtualOffset virtualOffset, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();
        _pendingSeek = virtualOffset;
        _currentVirtualOffset = virtualOffset;
        return default;
    }

    /// <summary>
    /// Reads the next BGZF block from the stream, decompresses it, and
    /// verifies its CRC-32 checksum. Returns null at end-of-stream.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The decompressed block, or null at end-of-stream.</returns>
    /// <exception cref="GenomicsFormatException">When the block header is malformed or the CRC-32 does not match.</exception>
    public async ValueTask<BgzfBlock?> ReadNextBlockAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        BamVirtualOffset? seek = null;
        if (_pendingSeek is not null)
        {
            seek = _pendingSeek;
            _pendingSeek = null;
            _stream.Position = seek.Value.BlockStartOffset;
        }

        var blockStart = _stream.Position;

        var headerRead = await ReadExactAsync(_headerBuffer, 0, BgzfConstants.BlockHeaderSize, cancellationToken).ConfigureAwait(false);
        if (!headerRead)
        {
            return null;
        }

        if (_headerBuffer[0] != 0x1F || _headerBuffer[1] != 0x8B)
        {
            throw new GenomicsFormatException($"Expected GZip magic bytes at offset {blockStart}.");
        }

        if (_headerBuffer[2] != 0x08 || _headerBuffer[3] != 0x04)
        {
            throw new GenomicsFormatException($"Expected BGZF block (CM=8, FLG=FEXTRA) at offset {blockStart}.");
        }

        var xlen = BinaryPrimitives.ReadUInt16LittleEndian(_headerBuffer.AsSpan(10, 2));
        if (xlen != BgzfConstants.ExtraFieldSize)
        {
            throw new GenomicsFormatException($"Expected BGZF extra field of {BgzfConstants.ExtraFieldSize} bytes, got {xlen} at offset {blockStart}.");
        }

        if (_headerBuffer[12] != BgzfConstants.SubfieldId1 || _headerBuffer[13] != BgzfConstants.SubfieldId2)
        {
            throw new GenomicsFormatException($"Expected BGZF subfield 'BC' at offset {blockStart}.");
        }

        var slen = BinaryPrimitives.ReadUInt16LittleEndian(_headerBuffer.AsSpan(14, 2));
        if (slen != 2)
        {
            throw new GenomicsFormatException($"Expected BGZF subfield length 2, got {slen} at offset {blockStart}.");
        }

        var bsize = BinaryPrimitives.ReadUInt16LittleEndian(_headerBuffer.AsSpan(16, 2));
        var compressedSize = bsize - 25;
        if (compressedSize < 0)
        {
            throw new GenomicsFormatException($"Invalid BSIZE value {bsize} at offset {blockStart}.");
        }

        var compressedData = new byte[compressedSize];
        if (!await ReadExactAsync(compressedData, 0, compressedSize, cancellationToken).ConfigureAwait(false))
        {
            throw new GenomicsFormatException($"Truncated BGZF compressed data at offset {blockStart}.");
        }

        var trailerBuffer = new byte[8];
        if (!await ReadExactAsync(trailerBuffer, 0, 8, cancellationToken).ConfigureAwait(false))
        {
            throw new GenomicsFormatException($"Truncated BGZF trailer at offset {blockStart}.");
        }

        var expectedCrc = BinaryPrimitives.ReadUInt32LittleEndian(trailerBuffer.AsSpan(0, 4));
        var isize = BinaryPrimitives.ReadUInt32LittleEndian(trailerBuffer.AsSpan(4, 4));

        if (isize > BgzfConstants.MaxBlockSize)
        {
            throw new GenomicsFormatException($"BGZF ISIZE {isize} exceeds maximum block size at offset {blockStart}.");
        }

        var decompressedData = new byte[isize];
        var decompressedSize = DecompressBlock(compressedData, 0, compressedSize, decompressedData);

        if (decompressedSize != isize)
        {
            throw new GenomicsFormatException($"BGZF decompressed size mismatch: expected {isize}, got {decompressedSize} at offset {blockStart}.");
        }

        var actualCrc = Crc32.Compute(decompressedData.AsSpan(0, decompressedSize));
        if (actualCrc != expectedCrc)
        {
            throw new GenomicsFormatException($"BGZF CRC-32 mismatch at offset {blockStart}: expected 0x{expectedCrc:X8}, got 0x{actualCrc:X8}.");
        }

        if (seek is not null)
        {
            var intraBlockOffset = seek.Value.IntraBlockOffset;
            if (intraBlockOffset > decompressedSize)
            {
                throw new GenomicsFormatException($"Seek to intra-block offset {intraBlockOffset} exceeds block payload size {decompressedSize} at offset {blockStart}.");
            }

            if (intraBlockOffset > 0)
            {
                Array.Copy(decompressedData, intraBlockOffset, decompressedData, 0, decompressedSize - intraBlockOffset);
                decompressedSize -= intraBlockOffset;
            }
        }

        _currentVirtualOffset = new BamVirtualOffset(_stream.Position, 0);
        return new BgzfBlock(blockStart, compressedData, decompressedData, decompressedSize);
    }

    /// <summary>
    /// Reads exactly <paramref name="count"/> bytes from the current position
    /// across one or more BGZF blocks, decompressing as needed.
    /// </summary>
    /// <param name="buffer">The destination buffer.</param>
    /// <param name="offset">The write offset in <paramref name="buffer"/>.</param>
    /// <param name="count">The number of bytes to read.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The number of bytes actually read (may be less than <paramref name="count"/> at end-of-stream).</returns>
    public async ValueTask<int> ReadExactlyAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        var totalRead = 0;
        while (totalRead < count)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var block = await ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
            if (block is null)
            {
                break;
            }

            var blockData = block.Value.DecompressedData;
            var blockLen = block.Value.DecompressedSize;
            var available = Math.Min(count - totalRead, blockLen);
            Array.Copy(blockData, 0, buffer, offset + totalRead, available);
            totalRead += available;
        }

        return totalRead;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(GetType().FullName);
        }
    }

    private static int DecompressBlock(byte[] compressed, int offset, int count, byte[] decompressed)
    {
        var compressedStream = new MemoryStream(compressed, offset, count);
        using (compressedStream)
        {
            using var deflateStream = new DeflateStream(compressedStream, CompressionMode.Decompress);
            return deflateStream.Read(decompressed, 0, decompressed.Length);
        }
    }

    private async ValueTask<bool> ReadExactAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        var totalRead = 0;
        while (totalRead < count)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var n = await _stream.ReadAsync(buffer, offset + totalRead, count - totalRead, cancellationToken).ConfigureAwait(false);
            if (n == 0)
            {
                return totalRead > 0 && totalRead == count;
            }

            totalRead += n;
        }

        return true;
    }
}
