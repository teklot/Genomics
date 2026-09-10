using System;
using System.Collections.Generic;

namespace Genomics.IO.Bam.Indexing;

/// <summary>
/// A chunk of a BAM index: the half-open span of virtual offsets covered by a
/// group of consecutive alignments in a single bin.
/// <see cref="Begin"/> is the virtual offset of the first alignment in the
/// chunk and <see cref="End"/> the virtual offset of the first alignment
/// after the chunk.
/// </summary>
public readonly record struct BamChunk
{
    /// <summary>Initializes a new <see cref="BamChunk"/>.</summary>
    /// <param name="begin">The virtual offset of the first alignment in the chunk.</param>
    /// <param name="end">The virtual offset of the first alignment after the chunk.</param>
    public BamChunk(BamVirtualOffset begin, BamVirtualOffset end)
    {
        Begin = begin;
        End = end;
    }

    /// <summary>Gets the virtual offset of the first alignment in the chunk.</summary>
    public BamVirtualOffset Begin { get; }

    /// <summary>Gets the virtual offset of the first alignment after the chunk.</summary>
    public BamVirtualOffset End { get; }
}

/// <summary>
/// One bin of a BAM reference index: a bin number and the chunks that
/// record which file regions contain the alignments assigned to that bin.
/// </summary>
public sealed class BamBin
{
    /// <summary>Initializes a new <see cref="BamBin"/>.</summary>
    /// <param name="number">The bin number as computed by <see cref="BamEncoding.Reg2Bin"/>.</param>
    /// <param name="chunks">The ordered chunks of alignments in this bin.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="chunks"/> is null.</exception>
    public BamBin(int number, IReadOnlyList<BamChunk> chunks)
    {
        Number = number;
        Chunks = chunks ?? throw new ArgumentNullException(nameof(chunks));
    }

    /// <summary>Gets the bin number as computed by <see cref="BamEncoding.Reg2Bin"/>.</summary>
    public int Number { get; }

    /// <summary>Gets the ordered chunks of alignments in this bin.</summary>
    public IReadOnlyList<BamChunk> Chunks { get; }
}

/// <summary>
/// The indexed alignments of a single reference sequence: its bins and the
/// linear index of 16-kbp intervals.
/// </summary>
public sealed class BamReferenceIndex
{
    /// <summary>Initializes a new <see cref="BamReferenceIndex"/>.</summary>
    /// <param name="bins">The bins holding indexed alignments, ordered by bin number.</param>
    /// <param name="linearIntervals">Virtual offsets of the first alignment in each 16-kbp interval.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="bins"/> or <paramref name="linearIntervals"/> is null.</exception>
    public BamReferenceIndex(IReadOnlyList<BamBin> bins, IReadOnlyList<BamVirtualOffset> linearIntervals)
    {
        Bins = bins ?? throw new ArgumentNullException(nameof(bins));
        LinearIntervals = linearIntervals ?? throw new ArgumentNullException(nameof(linearIntervals));
    }

    /// <summary>Gets the bins holding indexed alignments, ordered by bin number.</summary>
    public IReadOnlyList<BamBin> Bins { get; }

    /// <summary>Gets the virtual offsets of the first alignment in each 16-kbp interval.</summary>
    public IReadOnlyList<BamVirtualOffset> LinearIntervals { get; }
}

/// <summary>
/// An in-memory BAM index: one <see cref="BamReferenceIndex"/> per reference
/// sequence in file order.
/// </summary>
public sealed class BamIndex
{
    /// <summary>Initializes a new <see cref="BamIndex"/>.</summary>
    /// <param name="references">The per-reference indices, in reference order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="references"/> is null.</exception>
    public BamIndex(IReadOnlyList<BamReferenceIndex> references)
    {
        References = references ?? throw new ArgumentNullException(nameof(references));
    }

    /// <summary>Gets the per-reference indices, in reference order.</summary>
    public IReadOnlyList<BamReferenceIndex> References { get; }
}