using System;
using Genomics;

namespace Genomics.Sequencing;

/// <summary>
/// An ordered collection of Phred quality scores, one per base of a sequenced
/// read. Held as compact value storage over a <see cref="ReadOnlyMemory{T}"/>
/// of <see cref="QualityScore"/> cells, remembering the Phred offset used to
/// encode them so they round-trip through <see cref="ToAscii"/> losslessly.
/// </summary>
public sealed class QualityScores : IEquatable<QualityScores>
{
    /// <summary>The default Phred offset of the modern Sanger/Phred+33 encoding.</summary>
    public const int DefaultPhredOffset = 33;

    private readonly ReadOnlyMemory<QualityScore> _scores;

    /// <summary>
    /// Initializes a new instance of the <see cref="QualityScores"/> class from
    /// its printable ASCII form.
    /// </summary>
    /// <param name="quality">The printable ASCII quality string, one character per base.</param>
    /// <param name="phredOffset">The Phred offset of the encoding, 33 by default (Sanger).</param>
    /// <exception cref="ArgumentNullException">When <paramref name="quality"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When any character of <paramref name="quality"/> is outside the valid range for the given offset.</exception>
    public QualityScores(string quality, int phredOffset = DefaultPhredOffset)
    {
        if (quality is null)
        {
            throw new ArgumentNullException(nameof(quality));
        }

        PhredOffset = phredOffset;
        var scores = new QualityScore[quality.Length];
        for (var i = 0; i < quality.Length; i++)
        {
            scores[i] = QualityScore.FromAscii(quality[i], phredOffset);
        }

        _scores = scores;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="QualityScores"/> class from
    /// existing scores. The input is copied.
    /// </summary>
    /// <param name="scores">The quality scores, in order.</param>
    /// <param name="phredOffset">The Phred offset the scores were originally encoded with, 33 by default (Sanger).</param>
    /// <exception cref="ArgumentNullException">When <paramref name="scores"/> is null.</exception>
    public QualityScores(ReadOnlyMemory<QualityScore> scores, int phredOffset = DefaultPhredOffset)
    {
        _scores = scores.ToArray();
        PhredOffset = phredOffset;
    }

    /// <summary>Gets the Phred offset used to encode these scores.</summary>
    public int PhredOffset { get; }

    /// <summary>Gets the number of quality scores.</summary>
    public int Count => _scores.Length;

    /// <summary>Gets the quality score at the given index.</summary>
    /// <param name="index">The zero-based index of the score.</param>
    /// <returns>The quality score at <paramref name="index"/>.</returns>
    /// <exception cref="IndexOutOfRangeException">When <paramref name="index"/> is outside the range of the collection.</exception>
    public QualityScore this[int index] => _scores.Span[index];

    /// <summary>Gets the underlying scores as a span. Not part of the public contract.</summary>
    /// <returns>The quality scores, in order.</returns>
    internal ReadOnlySpan<QualityScore> Span => _scores.Span;

    /// <summary>
    /// Encodes the scores back into a printable ASCII quality string using the
    /// remembered Phred offset.
    /// </summary>
    /// <returns>The ASCII quality string, one character per score.</returns>
    public string ToAscii()
    {
        var chars = new char[Count];
        var span = _scores.Span;
        for (var i = 0; i < span.Length; i++)
        {
            chars[i] = span[i].ToAscii(PhredOffset);
        }

        return new string(chars);
    }

    /// <summary>Returns the ASCII quality string, a full copy of the scores.</summary>
    /// <returns>The ASCII quality string.</returns>
    public override string ToString() => ToAscii();

    /// <summary>Determines whether the two collections contain the same scores encoded with the same offset.</summary>
    /// <param name="other">The collection to compare with.</param>
    /// <returns>True when both collections share the same length, scores, and Phred offset.</returns>
    public bool Equals(QualityScores? other)
    {
        if (other is null || Count != other.Count || PhredOffset != other.PhredOffset)
        {
            return false;
        }

        var left = _scores.Span;
        var right = other._scores.Span;
        for (var i = 0; i < left.Length; i++)
        {
            if (left[i] != right[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether the object equals this collection.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when the object is a <see cref="QualityScores"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as QualityScores);

    /// <summary>Returns a hash code for the collection.</summary>
    /// <returns>A hash code derived from the scores and the Phred offset.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + PhredOffset;
            var span = _scores.Span;
            for (var i = 0; i < span.Length; i++)
            {
                hash = (hash * 31) + span[i].Score;
            }

            return hash;
        }
    }

    /// <summary>Determines whether two <see cref="QualityScores"/> collections are equal.</summary>
    /// <param name="left">The first collection.</param>
    /// <param name="right">The second collection.</param>
    /// <returns>True when both collections share the same content.</returns>
    public static bool operator ==(QualityScores? left, QualityScores? right) => ReferenceEquals(left, right) || left is not null && left.Equals(right);

    /// <summary>Determines whether two <see cref="QualityScores"/> collections differ.</summary>
    /// <param name="left">The first collection.</param>
    /// <param name="right">The second collection.</param>
    /// <returns>True when both collections do not share the same content.</returns>
    public static bool operator !=(QualityScores? left, QualityScores? right) => !(left == right);
}