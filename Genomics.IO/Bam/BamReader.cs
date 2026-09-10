using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Bam.Indexing;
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

        return RecordsOnly(ReadRecordsAsync(stream, null, null, null, cancellationToken));
    }

    /// <summary>
    /// Reads BAM alignment records from the given stream starting at a virtual offset.
    /// The header must have been read separately (for example via <see cref="ReadHeaderAsync"/>)
    /// and is required to resolve reference ids in records that follow the offset.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="header">The BAM header for the file being read.</param>
    /// <param name="start">The virtual offset of the first record to read.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>An asynchronous enumerable of the records at and after <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="header"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When a record is malformed or the seek offset is invalid.</exception>
    public static IAsyncEnumerable<SamRecord> ReadAsync(Stream stream, BamHeader header, BamVirtualOffset start, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        return RecordsOnly(ReadRecordsAsync(stream, header, start, null, cancellationToken));
    }

    /// <summary>
    /// Reads the alignment records that overlap the given region on the given
    /// reference. The region is expressed in 1-based inclusive SAM coordinates;
    /// records whose alignment spans any base of the region are returned in
    /// file order. The BAM file must be coordinate-sorted for the result to be
    /// complete, as candidate chunks are read lazily and scanning stops once the
    /// records pass the region end.
    /// </summary>
    /// <param name="stream">The stream to read. The caller remains responsible for disposing it.</param>
    /// <param name="header">The BAM header for the file being read.</param>
    /// <param name="index">The BAI index for the file being read.</param>
    /// <param name="reference">The reference name; unknown references yield no records.</param>
    /// <param name="start">The 1-based inclusive region start.</param>
    /// <param name="end">The 1-based inclusive region end.</param>
    /// <param name="cancellationToken">A token to observe while reading.</param>
    /// <returns>An asynchronous enumerable of the overlapping records.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/>, <paramref name="header"/>, <paramref name="index"/>, or <paramref name="reference"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="start"/> is less than 1 or <paramref name="end"/> is less than <paramref name="start"/>.</exception>
    /// <exception cref="GenomicsIndexException">When the index does not match the header.</exception>
    /// <exception cref="GenomicsFormatException">When a record is malformed or a seek offset is invalid.</exception>
    public static IAsyncEnumerable<SamRecord> ReadRegionAsync(
        Stream stream,
        BamHeader header,
        BamIndex index,
        string reference,
        int start,
        int end,
        CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        if (index is null)
        {
            throw new ArgumentNullException(nameof(index));
        }

        if (reference is null)
        {
            throw new ArgumentNullException(nameof(reference));
        }

        if (start < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(start), "Region start must be 1-based.");
        }

        if (end < start)
        {
            throw new ArgumentOutOfRangeException(nameof(end), "Region end must not precede the region start.");
        }

        if (index.References.Count != header.Sequences.Count)
        {
            throw new GenomicsIndexException(
                $"Index reference count {index.References.Count} does not match header reference count {header.Sequences.Count}.");
        }

        var start0 = start - 1;
        var end0 = end;

        var tid = -1;
        for (var i = 0; i < header.Sequences.Count; i++)
        {
            if (string.Equals(header.Sequences[i].Name, reference, StringComparison.Ordinal))
            {
                tid = i;
                break;
            }
        }

        if (tid < 0)
        {
            return ReadRegionCore(stream, header, -1, start0, end0, Array.Empty<BamChunk>(), cancellationToken);
        }

        var chunks = FoldCandidateChunks(index.References[tid], start0, end0);
        return ReadRegionCore(stream, header, tid, start0, end0, chunks, cancellationToken);
    }

    private static async IAsyncEnumerable<SamRecord> ReadRegionCore(
        Stream stream,
        BamHeader header,
        int tid,
        int start0,
        int end0,
        IReadOnlyList<BamChunk> chunks,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (tid < 0)
        {
            yield break;
        }

        var refMap = new ReferenceNameMap(header.Sequences);
        foreach (var chunk in chunks)
        {
            using var bgzfReader = new BgzfReader(stream);
            await bgzfReader.SeekAsync(chunk.Begin, cancellationToken).ConfigureAwait(false);

            var regionDone = false;
            var chunkDone = false;
            var seededBlockSeen = false;
            while (!regionDone && !chunkDone)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var block = await bgzfReader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
                if (block is null)
                {
                    break;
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

                    var intraOffset = seededBlockSeen ? pos : pos + chunk.Begin.IntraBlockOffset;
                    var recordStartOffset = new BamVirtualOffset(blockStart, intraOffset);
                    if (recordStartOffset.Value >= chunk.End.Value)
                    {
                        chunkDone = true;
                        break;
                    }

                    var record = data.AsSpan(pos + 4, recordSize);
                    pos += 4 + recordSize;

                    var refId = BinaryPrimitives.ReadInt32LittleEndian(record.Slice(0, 4));
                    if (refId != tid)
                    {
                        continue;
                    }

                    var pos0 = BinaryPrimitives.ReadInt32LittleEndian(record.Slice(4, 4));
                    if (pos0 >= end0)
                    {
                        regionDone = true;
                        break;
                    }

                    var readNameLength = record[8];
                    var nCigarOp = BinaryPrimitives.ReadUInt16LittleEndian(record.Slice(12, 2));
                    var referenceLength = BamRecordSpanScanner.ComputeReferenceLength(record.Slice(32 + readNameLength, nCigarOp * 4));
                    if (pos0 + Math.Max(1, referenceLength) <= start0)
                    {
                        continue;
                    }

                    yield return BamRecordCodec.Decode(record, refMap);
                }

                seededBlockSeen = true;
            }
        }
    }

    private static List<BamChunk> FoldCandidateChunks(BamReferenceIndex reference, int start0, int end0)
    {
        var binLookup = new Dictionary<int, BamBin>(reference.Bins.Count);
        foreach (var bin in reference.Bins)
        {
            binLookup[bin.Number] = bin;
        }

        var candidates = new List<BamChunk>();
        foreach (var binNumber in BamEncoding.Reg2Bins(start0, end0))
        {
            if (binLookup.TryGetValue(binNumber, out var bin))
            {
                candidates.AddRange(bin.Chunks);
            }
        }

        candidates.Sort((a, b) => a.Begin.Value.CompareTo(b.Begin.Value));

        var folded = new List<BamChunk>(candidates.Count);
        foreach (var chunk in candidates)
        {
            if (folded.Count > 0 && chunk.Begin.Value <= folded[folded.Count - 1].End.Value)
            {
                var last = folded[folded.Count - 1];
                var mergedEnd = last.End.Value > chunk.End.Value ? last.End : chunk.End;
                folded[folded.Count - 1] = new BamChunk(last.Begin, mergedEnd);
            }
            else
            {
                folded.Add(chunk);
            }
        }

        return folded;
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

        return OpenCore(path, null, null, cancellationToken);
    }

    /// <summary>
    /// Reads BAM alignment records from the file at the given path starting at a virtual offset.
    /// The header must have been read separately (for example via <see cref="OpenHeaderAsync"/>).
    /// </summary>
    /// <param name="path">The path of the BAM file.</param>
    /// <param name="header">The BAM header for the file being read.</param>
    /// <param name="start">The virtual offset of the first record to read.</param>
    /// <param name="cancellationToken">A token to observe while opening and reading.</param>
    /// <returns>An asynchronous enumerable of the records at and after <paramref name="start"/>.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> or <paramref name="header"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When a record is malformed or the seek offset is invalid.</exception>
    public static IAsyncEnumerable<SamRecord> OpenAsync(string path, BamHeader header, BamVirtualOffset start, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        return OpenCore(path, header, start, cancellationToken);
    }

    private static async IAsyncEnumerable<SamRecord> OpenCore(string path, BamHeader? header, BamVirtualOffset? start, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stream = OpenFile(path);
        await foreach (var record in ReadRecordsAsync(stream, header, start, null, cancellationToken).ConfigureAwait(false))
        {
            yield return record.Record;
        }
    }

    /// <summary>
    /// A decoded BAM alignment record together with the virtual offset of its
    /// first byte in the file.
    /// </summary>
    internal readonly record struct BamRecordWithOffset
    {
        public BamRecordWithOffset(SamRecord record, BamVirtualOffset offset)
        {
            Record = record;
            Offset = offset;
        }

        public SamRecord Record { get; }

        public BamVirtualOffset Offset { get; }
    }

    private static async IAsyncEnumerable<SamRecord> RecordsOnly(IAsyncEnumerable<BamRecordWithOffset> source)
    {
        await foreach (var item in source.ConfigureAwait(false))
        {
            yield return item.Record;
        }
    }

    private static async IAsyncEnumerable<BamRecordWithOffset> ReadRecordsAsync(
        Stream stream,
        BamHeader? header,
        BamVirtualOffset? start,
        BamVirtualOffset? stopExclusive,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var bgzfReader = new BgzfReader(stream);
        var intraOffsetBase = 0;
        if (start is not null)
        {
            if (header is null)
            {
                throw new ArgumentException("Reading from a virtual offset requires a BAM header.", nameof(header));
            }

            await bgzfReader.SeekAsync(start.Value, cancellationToken).ConfigureAwait(false);
            intraOffsetBase = start.Value.IntraBlockOffset;
        }

        var firstBlock = await bgzfReader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
        if (firstBlock is null)
        {
            yield break;
        }

        ReferenceNameMap refMap;
        if (header is not null)
        {
            refMap = new ReferenceNameMap(header.Sequences);
        }
        else
        {
            using var blockStream = new MemoryStream(
                firstBlock.Value.DecompressedData,
                0,
                firstBlock.Value.DecompressedSize);

            var (_, sequences) = await BamHeaderCodec.DecodeAsync(blockStream, cancellationToken).ConfigureAwait(false);
            refMap = new ReferenceNameMap(sequences);
            firstBlock = null;
        }

        BgzfBlock? currentBlock = firstBlock;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (currentBlock is null)
            {
                intraOffsetBase = 0;
                currentBlock = await bgzfReader.ReadNextBlockAsync(cancellationToken).ConfigureAwait(false);
                if (currentBlock is null)
                {
                    yield break;
                }
            }

            var blockData = currentBlock.Value.DecompressedData;
            var blockLen = currentBlock.Value.DecompressedSize;
            var blockStart = currentBlock.Value.BlockStartOffset;

            var pos = 0;
            while (pos + 4 <= blockLen)
            {
                var recordSize = BinaryPrimitives.ReadInt32LittleEndian(blockData.AsSpan(pos, 4));
                if (recordSize <= 0 || pos + 4 + recordSize > blockLen)
                {
                    break;
                }

                var recordStartOffset = new BamVirtualOffset(blockStart, pos + intraOffsetBase);
                if (stopExclusive is not null && recordStartOffset.Value >= stopExclusive.Value.Value)
                {
                    yield break;
                }

                var recordBegin = pos + 4;
                pos += 4 + recordSize;

                yield return new BamRecordWithOffset(
                    BamRecordCodec.Decode(blockData.AsSpan(recordBegin, recordSize), refMap),
                    recordStartOffset);
            }

            currentBlock = null;
        }
    }

    private static FileStream OpenFile(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan);
}
