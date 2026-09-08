using System;
using Genomics;
using Genomics.Sequences;

namespace Genomics.Sequencing;

/// <summary>
/// A single sequenced read: a DNA sequence with one quality score per base.
/// The typed form of a FASTQ record — the domain object downstream algorithm
/// code works with, in contrast to the raw, uninterpreted <c>FastqRecord</c>.
/// </summary>
public sealed class Read : IEquatable<Read>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Read"/> class.
    /// </summary>
    /// <param name="name">The read name (the FASTQ id).</param>
    /// <param name="sequence">The sequenced DNA bases.</param>
    /// <param name="quality">The per-base quality scores.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="name"/>, <paramref name="sequence"/>, or <paramref name="quality"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the sequence and quality lengths differ.</exception>
    public Read(string name, DnaSequence sequence, QualityScores quality)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        if (quality is null)
        {
            throw new ArgumentNullException(nameof(quality));
        }

        if (quality.Count != sequence.Length)
        {
            throw new GenomicsValidationException("A read must have exactly one quality score per base.", nameof(quality));
        }

        Name = name;
        Sequence = sequence;
        Quality = quality;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Read"/> class from raw
    /// strings, decoding the quality through the given Phred offset.
    /// </summary>
    /// <param name="name">The read name.</param>
    /// <param name="sequence">The sequenced DNA bases (ACGT, case-insensitive).</param>
    /// <param name="quality">The printable ASCII quality string, one character per base.</param>
    /// <param name="phredOffset">The Phred offset of the quality encoding, 33 by default (Sanger).</param>
    /// <exception cref="ArgumentNullException">When <paramref name="name"/>, <paramref name="sequence"/>, or <paramref name="quality"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When a base is not ACGT, a quality char is out of range, or the lengths differ.</exception>
    public Read(string name, string sequence, string quality, int phredOffset = QualityScores.DefaultPhredOffset)
        : this(name, new DnaSequence(sequence), new QualityScores(quality, phredOffset))
    {
    }

    /// <summary>Gets the read name.</summary>
    public string Name { get; }

    /// <summary>Gets the sequenced DNA bases.</summary>
    public DnaSequence Sequence { get; }

    /// <summary>Gets the per-base quality scores.</summary>
    public QualityScores Quality { get; }

    /// <summary>Gets the number of bases in the read.</summary>
    public int Length => Sequence.Length;

    /// <summary>Returns the read in FASTQ form.</summary>
    /// <returns>A four-line FASTQ record ending with a newline.</returns>
    public override string ToString() => $"@{Name}\n{Sequence}\n+\n{Quality.ToAscii()}\n";

    /// <summary>Determines whether the two reads are equal by name, sequence, and quality.</summary>
    /// <param name="other">The read to compare with.</param>
    /// <returns>True when both reads share the same content.</returns>
    public bool Equals(Read? other)
        => other is not null
        && Name == other.Name
        && Sequence == other.Sequence
        && Quality == other.Quality;

    /// <summary>Determines whether the object equals this read.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when the object is a <see cref="Read"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as Read);

    /// <summary>Returns a hash code for the read.</summary>
    /// <returns>A hash code derived from the name, sequence, and quality.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + (Name is null ? 0 : Name.GetHashCode());
            hash = (hash * 31) + (Sequence is null ? 0 : Sequence.GetHashCode());
            hash = (hash * 31) + (Quality is null ? 0 : Quality.GetHashCode());
            return hash;
        }
    }

    /// <summary>Determines whether two <see cref="Read"/> objects are equal.</summary>
    /// <param name="left">The first read.</param>
    /// <param name="right">The second read.</param>
    /// <returns>True when both reads share the same content.</returns>
    public static bool operator ==(Read? left, Read? right) => ReferenceEquals(left, right) || left is not null && left.Equals(right);

    /// <summary>Determines whether two <see cref="Read"/> objects differ.</summary>
    /// <param name="left">The first read.</param>
    /// <param name="right">The second read.</param>
    /// <returns>True when both reads do not share the same content.</returns>
    public static bool operator !=(Read? left, Read? right) => !(left == right);
}