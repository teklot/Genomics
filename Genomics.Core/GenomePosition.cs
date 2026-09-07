using System;

namespace Genomics;
/// <summary>
/// A single position on a reference sequence.
/// <para>
/// Coordinates are stored canonically as <b>1-based inclusive</b>, matching the
/// conventions of VCF, SAM and GFF. Factory methods expose explicit conversion
/// from 0-based coordinates; the value is never silently reinterpreted.
/// </para>
/// <para>The default value of <see cref="GenomePosition"/> is an invalid sentinel.</para>
/// </summary>
public readonly record struct GenomePosition : IComparable<GenomePosition>
{
    private readonly int _oneBased;

    private GenomePosition(int oneBasedValue) => _oneBased = oneBasedValue;

    /// <summary>
    /// Creates a position from a 1-based coordinate.
    /// </summary>
    /// <param name="oneBased">A 1-based coordinate, valid at 1 and above.</param>
    /// <returns>The corresponding <see cref="GenomePosition"/>.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="oneBased"/> is less than 1.</exception>
    public static GenomePosition FromOneBased(int oneBased)
    {
        if (oneBased < 1)
        {
            throw new GenomicsValidationException("A 1-based genome position must be greater than or equal to 1.", nameof(oneBased));
        }

        return new GenomePosition(oneBased);
    }

    /// <summary>
    /// Creates a position from a 0-based coordinate.
    /// </summary>
    /// <param name="zeroBased">A 0-based coordinate, valid at 0 and above.</param>
    /// <returns>The corresponding <see cref="GenomePosition"/>.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="zeroBased"/> is negative or cannot be represented as 1-based.</exception>
    public static GenomePosition FromZeroBased(int zeroBased)
    {
        if (zeroBased < 0)
        {
            throw new GenomicsValidationException("A 0-based genome position must be greater than or equal to 0.", nameof(zeroBased));
        }

        if (zeroBased == int.MaxValue)
        {
            throw new GenomicsValidationException("The zero-based position is too large to represent as a 1-based coordinate.", nameof(zeroBased));
        }

        return new GenomePosition(zeroBased + 1);
    }

    /// <summary>
    /// Gets the coordinate as 1-based (the canonical representation).
    /// </summary>
    public int OneBased => _oneBased;

    /// <summary>
    /// Gets the coordinate as 0-based.
    /// </summary>
    public int ZeroBased => _oneBased - 1;

    /// <summary>
    /// Gets a value indicating whether this is a valid, non-sentinel coordinate.
    /// </summary>
    public bool IsValid => _oneBased >= 1;

    /// <inheritdoc />
    public int CompareTo(GenomePosition other) => _oneBased.CompareTo(other._oneBased);

    /// <summary>Determines whether one position is earlier than another.</summary>
    public static bool operator <(GenomePosition left, GenomePosition right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether one position is later than another.</summary>
    public static bool operator >(GenomePosition left, GenomePosition right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether one position is earlier than or equal to another.</summary>
    public static bool operator <=(GenomePosition left, GenomePosition right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether one position is later than or equal to another.</summary>
    public static bool operator >=(GenomePosition left, GenomePosition right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString() => _oneBased.ToString();
}
