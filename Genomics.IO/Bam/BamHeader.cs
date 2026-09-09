using System;
using System.Collections.Generic;
using Genomics;
using Genomics.IO.Sam;

namespace Genomics.IO.Bam;

/// <summary>
/// The BAM file header: a SAM header plus the reference sequence dictionary.
/// The SAM header carries <c>@HD</c>, <c>@SQ</c>, <c>@RG</c>, <c>@PG</c>,
/// and <c>@CO</c> lines; the reference sequence dictionary maps tid integers
/// to sequence names and lengths for binary encoding.
/// </summary>
public sealed class BamHeader : IEquatable<BamHeader>
{
    /// <summary>
    /// Initializes a new <see cref="BamHeader"/>.
    /// </summary>
    /// <param name="samHeader">The SAM text header.</param>
    /// <param name="sequences">The reference sequence dictionary in file order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="samHeader"/> or <paramref name="sequences"/> is null.</exception>
    public BamHeader(SamHeader samHeader, IReadOnlyList<ReferenceSequence> sequences)
    {
        SamHeader = samHeader ?? throw new ArgumentNullException(nameof(samHeader));
        Sequences = sequences ?? throw new ArgumentNullException(nameof(sequences));
    }

    /// <summary>The empty BAM header.</summary>
    public static BamHeader Empty { get; } = new(SamHeader.Empty, Array.Empty<ReferenceSequence>());

    /// <summary>Gets the SAM text header.</summary>
    public SamHeader SamHeader { get; }

    /// <summary>Gets the reference sequence dictionary.</summary>
    public IReadOnlyList<ReferenceSequence> Sequences { get; }

    /// <summary>Determines whether the two BAM headers hold the same content.</summary>
    /// <param name="other">The header to compare with.</param>
    /// <returns>True when both headers share the same SAM header and reference sequences.</returns>
    public bool Equals(BamHeader? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (!SamHeader.Equals(other.SamHeader))
        {
            return false;
        }

        if (Sequences.Count != other.Sequences.Count)
        {
            return false;
        }

        for (var i = 0; i < Sequences.Count; i++)
        {
            if (!Sequences[i].Equals(other.Sequences[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether the object equals this header.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="BamHeader"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as BamHeader);

    /// <summary>Returns a hash code derived from the header content.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + SamHeader.GetHashCode();
            foreach (var seq in Sequences)
            {
                hash = (hash * 31) + seq.GetHashCode();
            }

            return hash;
        }
    }
}
