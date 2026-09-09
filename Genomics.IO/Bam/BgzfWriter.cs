using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Bam;

/// <summary>
/// Writes BGZF blocks to a stream. Each block is a self-contained gzip
/// member with a header, compressed payload, CRC-32 trailer, and ISIZE.
/// A final empty block (the BGZF EOF marker) is written on disposal.
/// </summary>
internal sealed class BgzfWriter : IDisposable
{
    private const int MaxPayload = BgzfConstants.MaxBlockSize;

    private readonly Stream _stream;
    private readonly CompressionLevel _compressionLevel;
    private bool _disposed;
    private bool _finalized;

    /// <summary>
    /// Initializes a new <see cref="BgzfWriter"/>.
    /// </summary>
    /// <param name="stream">The output stream. The caller retains ownership.</param>
    /// <param name="compressionLevel">The DEFLATE compression level.</param>
    public BgzfWriter(Stream stream, CompressionLevel compressionLevel = CompressionLevel.Optimal)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        _compressionLevel = compressionLevel;
    }

    /// <summary>
    /// Compresses the given data into one or more BGZF blocks and writes them
    /// to the underlying stream.
    /// </summary>
    /// <param name="data">The raw data to compress.</param>
    /// <param name="offset">The read offset in <paramref name="data"/>.</param>
    /// <param name="count">The number of bytes to compress.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    public async ValueTask WriteBlockAsync(byte[] data, int offset, int count, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        var pos = offset;
        var remaining = count;
        while (remaining > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var chunk = Math.Min(remaining, MaxPayload);
            await WriteSingleBlockAsync(data, pos, chunk, cancellationToken).ConfigureAwait(false);
            pos += chunk;
            remaining -= chunk;
        }
    }

    /// <summary>
    /// Writes the empty BGZF EOF block that terminates a valid BAM file.
    /// Must be called before disposing the writer.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    public async ValueTask FinalizeAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        if (_finalized)
        {
            return;
        }

        _finalized = true;
        await WriteSingleBlockAsync(Array.Empty<byte>(), 0, 0, cancellationToken).ConfigureAwait(false);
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

    private async ValueTask WriteSingleBlockAsync(byte[] data, int offset, int count, CancellationToken cancellationToken)
    {
        var compressedData = CompressBlock(data, offset, count);
        var compressedSize = compressedData.Length;

        var bsize = (ushort)(compressedSize + 25);
        var isize = (uint)count;

        var crc = Crc32.Compute(data.AsSpan(offset, count));

        var header = new byte[BgzfConstants.BlockHeaderSize];
        BgzfConstants.GzipFixedHeader.CopyTo(header, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(10), BgzfConstants.ExtraFieldSize);
        header[12] = BgzfConstants.SubfieldId1;
        header[13] = BgzfConstants.SubfieldId2;
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(14), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(16), bsize);

        await _stream.WriteAsync(header, 0, header.Length, cancellationToken).ConfigureAwait(false);
        await _stream.WriteAsync(compressedData, 0, compressedSize, cancellationToken).ConfigureAwait(false);

        var trailer = new byte[8];
        BinaryPrimitives.WriteUInt32LittleEndian(trailer.AsSpan(0), crc);
        BinaryPrimitives.WriteUInt32LittleEndian(trailer.AsSpan(4), isize);
        await _stream.WriteAsync(trailer, 0, trailer.Length, cancellationToken).ConfigureAwait(false);
    }

    private byte[] CompressBlock(byte[] data, int offset, int count)
    {
        using var output = new MemoryStream();
        using (var deflate = new DeflateStream(output, _compressionLevel, leaveOpen: true))
        {
            deflate.Write(data, offset, count);
        }

        return output.ToArray();
    }
}
