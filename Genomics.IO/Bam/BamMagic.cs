using System;

namespace Genomics.IO.Bam;

/// <summary>
/// The four-byte magic number that begins every BAM file: <c>BAM\1</c>.
/// </summary>
internal static class BamMagic
{
    /// <summary>The magic bytes: 0x42 0x41 0x4D 0x01.</summary>
    public static readonly byte[] Value = { 0x42, 0x41, 0x4D, 0x01 };

    /// <summary>
    /// Returns true when the first four bytes match the BAM magic number.
    /// </summary>
    /// <param name="data">The data to check.</param>
    /// <returns>True when the bytes match.</returns>
    public static bool IsValid(ReadOnlySpan<byte> data)
    {
        return data.Length >= 4
            && data[0] == 0x42
            && data[1] == 0x41
            && data[2] == 0x4D
            && data[3] == 0x01;
    }
}
