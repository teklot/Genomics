using System;
using Genomics;

namespace Genomics.Sequencing;

/// <summary>
/// A single Phred quality score as a byte in the range 0–93, the numeric form
/// used in FASTQ and SAM quality strings. The printable ASCII form is derived
/// from an explicit Phred offset — 33 for the modern Sanger/Phred+33 encoding,
/// 64 for the legacy Solexa/Phred+64 encoding.
/// </summary>
public readonly struct QualityScore : IEquatable<QualityScore>
{
    /// <summary>The highest representable Phred score.</summary>
    public const byte MaxScore = 93;

    private readonly byte _value;

    /// <summary>
    /// Initializes a new instance of the <see cref="QualityScore"/> struct.
    /// </summary>
    /// <param name="score">The numeric Phred score, in the range 0–93.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="score"/> is outside the range 0–93.</exception>
    public QualityScore(byte score)
    {
        if (score > MaxScore)
        {
            throw new GenomicsValidationException($"A Phred score must be in the range 0–{MaxScore}.", nameof(score));
        }

        _value = score;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="QualityScore"/> struct.
    /// </summary>
    /// <param name="score">The numeric Phred score, in the range 0–93.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="score"/> is outside the range 0–93.</exception>
    public QualityScore(int score)
        : this((byte)score)
    {
    }

    /// <summary>
    /// Creates a quality score from its printable ASCII form.
    /// </summary>
    /// <param name="ascii">The printable ASCII character encoding the score.</param>
    /// <param name="phredOffset">The Phred offset of the encoding, 33 by default (Phred+33 / Sanger).</param>
    /// <returns>The decoded quality score.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="ascii"/> is outside the valid range for the given offset.</exception>
    public static QualityScore FromAscii(char ascii, int phredOffset = 33)
    {
        var score = ascii - phredOffset;
        if (score < 0 || score > MaxScore)
        {
            throw new GenomicsValidationException("A quality score must decode to a Phred score in the range 0–93.", nameof(ascii));
        }

        return new QualityScore((byte)score);
    }

    /// <summary>Gets the numeric Phred score (0–93).</summary>
    public byte Score => _value;

    /// <summary>
    /// Encodes the score as its printable ASCII character.
    /// </summary>
    /// <param name="phredOffset">The Phred offset of the encoding, 33 by default (Phred+33 / Sanger).</param>
    /// <returns>The printable ASCII character encoding the score.</returns>
    public char ToAscii(int phredOffset = 33) => (char)(phredOffset + _value);

    /// <summary>Returns the numeric Phred score as a string.</summary>
    /// <returns>The numeric Phred score.</returns>
    public override string ToString() => _value.ToString();

    /// <summary>Determines whether the two scores are equal.</summary>
    /// <param name="other">The score to compare with.</param>
    /// <returns>True when both scores share the same numeric value.</returns>
    public bool Equals(QualityScore other) => _value == other._value;

    /// <summary>Determines whether the two scores are equal.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when the object is a <see cref="QualityScore"/> with the same numeric value.</returns>
    public override bool Equals(object? obj) => obj is QualityScore other && Equals(other);

    /// <summary>Returns a hash code for the score.</summary>
    /// <returns>The numeric Phred score as the hash code.</returns>
    public override int GetHashCode() => _value;

    /// <summary>Determines whether two <see cref="QualityScore"/> values are equal.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>True when both values share the same numeric Phred score.</returns>
    public static bool operator ==(QualityScore left, QualityScore right) => left.Equals(right);

    /// <summary>Determines whether two <see cref="QualityScore"/> values differ.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>True when both values do not share the same numeric Phred score.</returns>
    public static bool operator !=(QualityScore left, QualityScore right) => !left.Equals(right);
}