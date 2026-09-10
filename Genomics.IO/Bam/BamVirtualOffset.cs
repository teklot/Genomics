using System;

namespace Genomics.IO.Bam;

/// <summary>
/// A BGZF virtual offset, addressing a single byte of the uncompressed stream:
/// the compressed offset of the containing block shifted left by 16, OR'd with
/// the byte's position within that block's uncompressed payload.
/// </summary>
public readonly record struct BamVirtualOffset
{
    /// <summary>Initializes a new <see cref="BamVirtualOffset"/>.</summary>
    /// <param name="blockStartOffset">The compressed offset of the block containing the addressed byte.</param>
    /// <param name="intraBlockOffset">The position of the addressed byte within the block's uncompressed payload.</param>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="blockStartOffset"/> is negative or <paramref name="intraBlockOffset"/> is outside 0..65535.</exception>
    public BamVirtualOffset(long blockStartOffset, int intraBlockOffset)
    {
        if (blockStartOffset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockStartOffset));
        }

        if ((uint)intraBlockOffset > BgzfConstants.MaxIntraBlockOffset)
        {
            throw new ArgumentOutOfRangeException(nameof(intraBlockOffset));
        }

        BlockStartOffset = blockStartOffset;
        IntraBlockOffset = intraBlockOffset;
    }

    /// <summary>Gets the compressed offset of the block containing the addressed byte.</summary>
    public long BlockStartOffset { get; }

    /// <summary>Gets the position of the addressed byte within the block's uncompressed payload.</summary>
    public int IntraBlockOffset { get; }

    /// <summary>Gets the packed 64-bit representation of this virtual offset.</summary>
    public ulong Value => ((ulong)BlockStartOffset << 16) | (uint)IntraBlockOffset;

    /// <summary>Reconstructs a virtual offset from its packed 64-bit representation.</summary>
    /// <param name="value">The packed virtual offset.</param>
    /// <returns>The unpacked virtual offset.</returns>
    public static BamVirtualOffset FromValue(ulong value) =>
        new((long)(value >> 16), (int)(value & 0xFFFF));
}