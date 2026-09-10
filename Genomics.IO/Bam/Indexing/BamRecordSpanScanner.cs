using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Genomics.IO.Sam;

namespace Genomics.IO.Bam.Indexing;

/// <summary>
/// The fields of a BAM alignment record needed to build an index: its
/// reference id and half-open alignment span, its mapped status, and the
/// virtual offsets of the record boundaries.
/// </summary>
internal readonly record struct BamRecordSpan
{
    public BamRecordSpan(int refId, int startPos, int endPos, bool isUnmapped, BamVirtualOffset start, BamVirtualOffset end)
    {
        RefId = refId;
        StartPos = startPos;
        EndPos = endPos;
        IsUnmapped = isUnmapped;
        Start = start;
        End = end;
    }

    public int RefId { get; }

    public int StartPos { get; }

    public int EndPos { get; }

    public bool IsUnmapped { get; }

    public BamVirtualOffset Start { get; }

    public BamVirtualOffset End { get; }
}

/// <summary>
/// Walks a BAM file block by block, exposing the minimal record information
/// needed to build an index without materializing full <see cref="SamRecord"/>s.
/// </summary>
internal static class BamRecordSpanScanner
{
    /// <summary>
    /// Scans the BAM alignment records of the given stream.
    /// </summary>
    /// <param name="stream">The stream to scan. The caller remains responsible for disposing it.</param>
    /// <param name="cancellationToken">A token to observe while scanning.</param>
    /// <returns>An asynchronous sequence of record spans in file order.</returns>
    public static async IAsyncEnumerable<BamRecordSpan> ScanAsync(Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = new BgzfReader(stream);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var block = await reader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
            if (block is null)
            {
                yield break;
            }

            var data = block.Value.DecompressedData;
            var blockSize = block.Value.DecompressedSize;
            var blockStart = block.Value.BlockStartOffset;

            var pos = 0;
            while (pos + 4 <= blockSize)
            {
                var recordSize = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(pos, 4));
                if (recordSize <= 0 || pos + 4 + recordSize > blockSize)
                {
                    break;
                }

                var record = data.AsSpan(pos + 4, recordSize);
                var flag = (SamFlag)BinaryPrimitives.ReadUInt16LittleEndian(record.Slice(14, 2));
                var startPos = BinaryPrimitives.ReadInt32LittleEndian(record.Slice(4, 4));
                var refId = BinaryPrimitives.ReadInt32LittleEndian(record.Slice(0, 4));

                var readNameLength = record[8];
                var nCigarOp = BinaryPrimitives.ReadUInt16LittleEndian(record.Slice(12, 2));
                var referenceLength = ComputeReferenceLength(record.Slice(32 + readNameLength, nCigarOp * 4));

                yield return new BamRecordSpan(
                    refId,
                    startPos,
                    startPos + Math.Max(1, referenceLength),
                    flag.IsReadUnmapped(),
                    new BamVirtualOffset(blockStart, pos),
                    new BamVirtualOffset(blockStart, pos + 4 + recordSize));

                pos += 4 + recordSize;
            }
        }
    }

    internal static int ComputeReferenceLength(ReadOnlySpan<byte> cigar)
    {
        var length = 0;
        for (var i = 0; i < cigar.Length; i += 4)
        {
            var value = BinaryPrimitives.ReadUInt32LittleEndian(cigar.Slice(i, 4));
            var op = (int)(value & 0xF);
            if (op is 0 or 2 or 3 or 5 or 8)
            {
                length += (int)(value >> 4);
            }
        }

        return length;
    }
}