using System;

namespace Genomics.IO;

/// <summary>
/// Software CRC-32 (IEEE 802.3 polynomial) used by BGZF blocks.
/// </summary>
internal static class Crc32
{
    private static readonly uint[] Table = GenerateTable();

    /// <summary>
    /// Computes the CRC-32 checksum of the given byte span.
    /// </summary>
    /// <param name="data">The data to checksum.</param>
    /// <returns>The CRC-32 value.</returns>
    public static uint Compute(ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc = (crc >> 8) ^ Table[(crc ^ b) & 0xFF];
        }

        return crc ^ 0xFFFFFFFFu;
    }

    private static uint[] GenerateTable()
    {
        var table = new uint[256];
        for (var i = 0u; i < 256; i++)
        {
            var crc = i;
            for (var j = 0; j < 8; j++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }

            table[i] = crc;
        }

        return table;
    }
}
