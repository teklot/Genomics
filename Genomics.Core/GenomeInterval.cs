using System;

namespace Genomics;
/// <summary>
/// A contiguous span on a reference sequence.
/// <para>
/// The canonical coordinate frame is <b>1-based inclusive</b> (<c>[Start, End]</c>),
/// matching VCF, SAM and GFF. The factory methods make conversions explicit:
/// <see cref="FromOneBasedInclusive(int, int)"/> and <see cref="FromZeroBasedHalfOpen(int, int)"/>.
/// </para>
/// <para>Intervals are never empty: the inclusive end must be at least the start.</para>
/// <para>The default value of <see cref="GenomeInterval"/> is an invalid sentinel.</para>
/// </summary>
public readonly record struct GenomeInterval : IComparable<GenomeInterval>
{
    private readonly int _start;
    private readonly int _end;

    private GenomeInterval(int start, int end)
    {
        _start = start;
        _end = end;
    }

    /// <summary>
    /// Creates an interval from 1-based inclusive coordinates.
    /// </summary>
    /// <param name="start">The 1-based start coordinate.</param>
    /// <param name="end">The 1-based inclusive end coordinate.</param>
    /// <returns>The corresponding <see cref="GenomeInterval"/>.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="start"/> is below 1 or <paramref name="end"/> is below <paramref name="start"/>.</exception>
    public static GenomeInterval FromOneBasedInclusive(int start, int end)
    {
        if (start < 1)
        {
            throw new GenomicsValidationException("An interval start must be greater than or equal to 1.", nameof(start));
        }

        if (end < start)
        {
            throw new GenomicsValidationException("An inclusive interval end must be greater than or equal to its start.", nameof(end));
        }

        return new GenomeInterval(start, end);
    }

    /// <summary>
    /// Creates an interval from 0-based half-open coordinates (<c>[Start, End)</c>),
    /// the convention used by BED.
    /// </summary>
    /// <param name="start">The 0-based start coordinate (inclusive).</param>
    /// <param name="end">The 0-based end coordinate (exclusive).</param>
    /// <returns>The corresponding <see cref="GenomeInterval"/>.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="start"/> is negative or the span is empty.</exception>
    public static GenomeInterval FromZeroBasedHalfOpen(int start, int end)
    {
        if (start < 0)
        {
            throw new GenomicsValidationException("A half-open interval start must be greater than or equal to 0.", nameof(start));
        }

        if (end <= start)
        {
            throw new GenomicsValidationException("A half-open interval end must be greater than its start.", nameof(end));
        }

        return FromOneBasedInclusive(start + 1, end);
    }

    /// <summary>Gets the 1-based inclusive start coordinate.</summary>
    public int OneBasedStart => _start;

    /// <summary>Gets the 1-based inclusive end coordinate.</summary>
    public int OneBasedEndInclusive => _end;

    /// <summary>Gets the 0-based start coordinate.</summary>
    public int ZeroBasedStart => _start - 1;

    /// <summary>Gets the 0-based exclusive end coordinate.</summary>
    public int ZeroBasedEndExclusive => _end;

    /// <summary>Gets the interval length in bases.</summary>
    public long Length => (long)_end - _start + 1;

    /// <summary>Gets the interval start as a <see cref="GenomePosition"/>.</summary>
    public GenomePosition Start => GenomePosition.FromOneBased(_start);

    /// <summary>Gets the interval end as a <see cref="GenomePosition"/>.</summary>
    public GenomePosition End => GenomePosition.FromOneBased(_end);

    /// <summary>Gets a value indicating whether this is a valid, non-sentinel interval.</summary>
    public bool IsValid => _start >= 1 && _end >= _start;

    /// <summary>Determines whether this interval contains the given position, inclusive of both endpoints.</summary>
    /// <param name="position">The position to test.</param>
    /// <returns>True when the position lies within the interval.</returns>
    public bool Contains(GenomePosition position) => position.IsValid && _start <= position.OneBased && position.OneBased <= _end;

    /// <summary>Determines whether this interval fully contains the given interval.</summary>
    /// <param name="other">The interval to test.</param>
    /// <returns>True when the other interval is fully contained within this one.</returns>
    public bool Contains(GenomeInterval other) => other.IsValid && _start <= other._start && other._end <= _end;

    /// <summary>
    /// Determines whether this interval shares at least one base with the given interval.
    /// Under inclusive semantics, two intervals that touch at a single coordinate overlap.
    /// </summary>
    /// <param name="other">The interval to test.</param>
    /// <returns>True when the intervals share at least one coordinate.</returns>
    public bool Overlaps(GenomeInterval other) => other.IsValid && _start <= other._end && other._start <= _end;

    /// <inheritdoc />
    public int CompareTo(GenomeInterval other)
    {
        var startComparison = _start.CompareTo(other._start);
        return startComparison != 0 ? startComparison : _end.CompareTo(other._end);
    }

    /// <summary>Determines whether one interval starts before another.</summary>
    public static bool operator <(GenomeInterval left, GenomeInterval right) => left.CompareTo(right) < 0;

    /// <summary>Determines whether one interval starts after another.</summary>
    public static bool operator >(GenomeInterval left, GenomeInterval right) => left.CompareTo(right) > 0;

    /// <summary>Determines whether one interval starts before or at the same coordinate as another.</summary>
    public static bool operator <=(GenomeInterval left, GenomeInterval right) => left.CompareTo(right) <= 0;

    /// <summary>Determines whether one interval starts after or at the same coordinate as another.</summary>
    public static bool operator >=(GenomeInterval left, GenomeInterval right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString() => $"{_start}-{_end}";
}
