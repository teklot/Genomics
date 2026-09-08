using System;

namespace Genomics.Sequencing;

/// <summary>
/// A pair of reads from the two ends of the same DNA fragment, as produced by
/// paired-end sequencing. Deliberately structural: no mate-id conventions are
/// inferred. Whether the two mates actually belong together is the caller's
/// domain; this type only guarantees both mates are present and non-null.
/// </summary>
public sealed class ReadPair : IEquatable<ReadPair>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReadPair"/> class.
    /// </summary>
    /// <param name="mate1">The first mate.</param>
    /// <param name="mate2">The second mate.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="mate1"/> or <paramref name="mate2"/> is null.</exception>
    public ReadPair(Read mate1, Read mate2)
    {
        if (mate1 is null)
        {
            throw new ArgumentNullException(nameof(mate1));
        }

        if (mate2 is null)
        {
            throw new ArgumentNullException(nameof(mate2));
        }

        Mate1 = mate1;
        Mate2 = mate2;
    }

    /// <summary>Gets the first mate.</summary>
    public Read Mate1 { get; }

    /// <summary>Gets the second mate.</summary>
    public Read Mate2 { get; }

    /// <summary>Returns both mates in FASTQ form, mate 1 first.</summary>
    /// <returns>Two four-line FASTQ records.</returns>
    public override string ToString() => $"{Mate1}{Mate2}";

    /// <summary>Determines whether the two pairs contain the same mates in the same order.</summary>
    /// <param name="other">The pair to compare with.</param>
    /// <returns>True when both pairs share the same mate order and content.</returns>
    public bool Equals(ReadPair? other)
        => other is not null
        && Mate1 == other.Mate1
        && Mate2 == other.Mate2;

    /// <summary>Determines whether the object equals this pair.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when the object is a <see cref="ReadPair"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as ReadPair);

    /// <summary>Returns a hash code for the pair.</summary>
    /// <returns>A hash code derived from both mates.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + (Mate1 is null ? 0 : Mate1.GetHashCode());
            hash = (hash * 31) + (Mate2 is null ? 0 : Mate2.GetHashCode());
            return hash;
        }
    }

    /// <summary>Determines whether two <see cref="ReadPair"/> objects are equal.</summary>
    /// <param name="left">The first pair.</param>
    /// <param name="right">The second pair.</param>
    /// <returns>True when both pairs share the same content.</returns>
    public static bool operator ==(ReadPair? left, ReadPair? right) => ReferenceEquals(left, right) || left is not null && left.Equals(right);

    /// <summary>Determines whether two <see cref="ReadPair"/> objects differ.</summary>
    /// <param name="left">The first pair.</param>
    /// <param name="right">The second pair.</param>
    /// <returns>True when both pairs do not share the same content.</returns>
    public static bool operator !=(ReadPair? left, ReadPair? right) => !(left == right);
}