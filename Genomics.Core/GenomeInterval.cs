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

    /// <summary>
    /// Computes the number of bases strictly between this interval and the given interval.
    /// Returns 0 when the intervals overlap or are adjacent (touch at a single coordinate).
    /// </summary>
    /// <param name="other">The interval to measure against.</param>
    /// <returns>The number of bases separating the two intervals.</returns>
    /// <exception cref="GenomicsValidationException">When either interval is invalid.</exception>
    public long DistanceTo(GenomeInterval other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This interval must be valid; the default value is not a measurable interval.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The interval to measure against must be valid; the default value is not a measurable interval.", nameof(other));
        }

        if (_end < other._start)
        {
            return (long)other._start - _end - 1;
        }

        if (other._end < _start)
        {
            return (long)_start - other._end - 1;
        }

        return 0;
    }

    /// <summary>
    /// Computes the shared span of this interval and the given interval.
    /// </summary>
    /// <param name="other">The interval to intersect with.</param>
    /// <returns>The overlap, or null when the intervals share no base.</returns>
    /// <exception cref="GenomicsValidationException">When either interval is invalid.</exception>
    public GenomeInterval? Intersect(GenomeInterval other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This interval must be valid; the default value is not a measurable interval.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The interval to intersect with must be valid; the default value is not a measurable interval.", nameof(other));
        }

        if (!Overlaps(other))
        {
            return null;
        }

        return new GenomeInterval(Math.Max(_start, other._start), Math.Min(_end, other._end));
    }

    /// <summary>
    /// Computes the smallest interval that fully covers this interval and the given interval,
    /// merging them when they overlap or are adjacent (no base separates them).
    /// </summary>
    /// <param name="other">The interval to merge with.</param>
    /// <returns>The combined span, or null when the intervals are separated by at least one base.</returns>
    /// <exception cref="GenomicsValidationException">When either interval is invalid.</exception>
    public GenomeInterval? Merge(GenomeInterval other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This interval must be valid; the default value is not a measurable interval.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The interval to merge with must be valid; the default value is not a measurable interval.", nameof(other));
        }

        if ((long)_end + 1 < other._start || (long)other._end + 1 < _start)
        {
            return null;
        }

        return new GenomeInterval(Math.Min(_start, other._start), Math.Max(_end, other._end));
    }

    /// <summary>
    /// Removes the given interval from this interval, producing zero, one or two remaining pieces.
    /// </summary>
    /// <param name="other">The interval to remove.</param>
    /// <returns>The leftover pieces, ordered from left to right.</returns>
    /// <exception cref="GenomicsValidationException">When either interval is invalid.</exception>
    public GenomeIntervalSubtraction Subtract(GenomeInterval other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This interval must be valid; the default value is not a measurable interval.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The interval to remove must be valid; the default value is not a measurable interval.", nameof(other));
        }

        if (!Overlaps(other))
        {
            return new GenomeIntervalSubtraction(this, null);
        }

        GenomeInterval? left = other._start > _start ? new GenomeInterval(_start, other._start - 1) : null;
        GenomeInterval? right = other._end < _end ? new GenomeInterval(other._end + 1, _end) : null;
        return new GenomeIntervalSubtraction(left, right);
    }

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
