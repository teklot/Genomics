using System;
using System.IO;
using System.IO.Compression;

namespace Genomics.IO;

/// <summary>
/// Internal stream helpers shared by all format modules. Not part of the public API.
/// </summary>
internal static class Compression
{
    /// <summary>
    /// Returns the given stream, transparently unwrapped with <see cref="GZipStream"/>
    /// when it starts with the gzip magic bytes (0x1F 0x8B). Reads up to two bytes to
    /// sniff, buffering them so no input is lost.
    /// </summary>
    /// <param name="stream">The stream to inspect.</param>
    /// <returns>A stream that reads from the original source, decompressed when gzip.</returns>
    public static Stream MaybeDecompress(Stream stream)
    {
        var sniff = new byte[2];
        var read = 0;
        while (read < sniff.Length)
        {
            var n = stream.Read(sniff, read, sniff.Length - read);
            if (n == 0)
            {
                break;
            }

            read += n;
        }

        var buffered = new PrefixReadStream(sniff, read, stream);
        return read == 2 && sniff[0] == 0x1F && sniff[1] == 0x8B
            ? new GZipStream(buffered, CompressionMode.Decompress)
            : buffered;
    }
}

/// <summary>
/// A read-only forwarding stream that replays a short buffered prefix before
/// reading from the inner stream. Used to "push back" sniffed bytes after
/// format detection.
/// </summary>
internal sealed class PrefixReadStream : Stream
{
    private readonly byte[] _prefix;
    private readonly int _prefixCount;
    private readonly Stream _inner;
    private int _position;
    private bool _disposed;

    public PrefixReadStream(byte[] prefix, int count, Stream inner)
    {
        _prefix = prefix;
        _prefixCount = count;
        _inner = inner;
    }

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_position < _prefixCount)
        {
            var fromPrefix = Math.Min(count, _prefixCount - _position);
            Array.Copy(_prefix, _position, buffer, offset, fromPrefix);
            _position += fromPrefix;
            return fromPrefix;
        }

        return _inner.Read(buffer, offset, count);
    }

    public override int ReadByte()
    {
        if (_position < _prefixCount)
        {
            return _prefix[_position++];
        }

        return _inner.ReadByte();
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _disposed = true;
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }
}