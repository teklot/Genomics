using System;

namespace Genomics.IO.Bam;

/// <summary>
/// A single decompressed BGZF block: its physical position in the file,
/// the raw compressed bytes, and the decompressed payload.
/// </summary>
internal readonly record struct BgzfBlock
{
    /// <summary>
    /// Initializes a new <see cref="BgzfBlock"/>.
    /// </summary>
    /// <param name="blockStartOffset">The byte offset of this block's start in the stream.</param>
    /// <param name="compressedData">The raw compressed bytes of this block.</param>
    /// <param name="decompressedData">The decompressed payload.</param>
    /// <param name="decompressedSize">The number of valid bytes in <paramref name="decompressedData"/>.</param>
    public BgzfBlock(long blockStartOffset, byte[] compressedData, byte[] decompressedData, int decompressedSize)
    {
        BlockStartOffset = blockStartOffset;
        CompressedData = compressedData;
        DecompressedData = decompressedData;
        DecompressedSize = decompressedSize;
    }

    /// <summary>The byte offset of this block's start in the stream.</summary>
    public long BlockStartOffset { get; }

    /// <summary>The raw compressed bytes of this block.</summary>
    public byte[] CompressedData { get; }

    /// <summary>The decompressed payload (may be larger than <see cref="DecompressedSize"/>).</summary>
    public byte[] DecompressedData { get; }

    /// <summary>The number of valid bytes in <see cref="DecompressedData"/>.</summary>
    public int DecompressedSize { get; }
}
