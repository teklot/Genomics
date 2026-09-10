namespace Genomics.IO.Bam;

/// <summary>
/// Constants for the BGZF (Blocked GZip) format used by BAM files.
/// </summary>
internal static class BgzfConstants
{
    /// <summary>The first four bytes of every BGZF block: GZip magic (1F 8B) + CM=8 + FLG=04 (FEXTRA).</summary>
    public static readonly byte[] GzipHeader = { 0x1F, 0x8B, 0x08, 0x04 };

    /// <summary>The standard 10-byte GZip fixed header used in BGZF blocks.</summary>
    public static readonly byte[] GzipFixedHeader = { 0x1F, 0x8B, 0x08, 0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF };

    /// <summary>The minimum size of a BGZF block header (fixed gzip header + BSIZE field).</summary>
    public const int BlockHeaderSize = 18;

    /// <summary>The size of the extra field appended to BGZF block headers: XLEN(2) + SI1(1) + SI2(1) + SLEN(2) = 6 bytes.</summary>
    public const int ExtraFieldSize = 6;

    /// <summary>The maximum decompressed size of a single BGZF block (64 KiB).</summary>
    public const int MaxBlockSize = 1 << 16;

    /// <summary>The maximum intra-block offset addressable by a virtual offset (65535).</summary>
    public const int MaxIntraBlockOffset = 0xFFFF;

    /// <summary>The BGZF subfield identifiers: SI1='B', SI2='C'.</summary>
    public const byte SubfieldId1 = 0x42;

    /// <summary>The BGZF subfield identifier SI2.</summary>
    public const byte SubfieldId2 = 0x43;
}
