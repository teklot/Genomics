using System;
using System.Collections;
using System.Collections.Generic;

namespace Genomics;

/// <summary>
/// An immutable, normalized collection of non-overlapping intervals on a single
/// reference sequence.
/// <para>
/// Spans are stored sorted by start coordinate and merged so that overlapping or
/// adjacent intervals (no base between them) collapse into a single span.
/// Construction, <see cref="Union"/> and <see cref="Subtract"/> always re-normalize;
/// the result is identical regardless of input order.
/// </para>
/// </summary>
public sealed class GenomicIntervalSet : IEnumerable<GenomeInterval>
{
    private readonly GenomeInterval[] _spans;

    /// <summary>
    /// Initializes a new instance from any sequence of intervals, normalizing the input.
    /// </summary>
    /// <param name="intervals">The intervals to include; duplicates, overlaps and adjacent spans are collapsed.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="intervals"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When any interval is invalid.</exception>
    public GenomicIntervalSet(IEnumerable<GenomeInterval> intervals)
    {
        if (intervals is null)
        {
            throw new ArgumentNullException(nameof(intervals));
        }

        _spans = Normalize(intervals);
    }

    /// <summary>Gets the number of spans in this set.</summary>
    public int Count => _spans.Length;

    /// <summary>Gets a value indicating whether this set contains no spans.</summary>
    public bool IsEmpty => _spans.Length == 0;

    /// <summary>Determines whether this set covers the given position.</summary>
    /// <param name="position">The position to test.</param>
    /// <returns>True when the position falls within any span of this set.</returns>
    public bool Contains(GenomePosition position)
    {
        if (!position.IsValid)
        {
            return false;
        }

        return ContainsSpan(position.OneBased);
    }

    /// <summary>
    /// Determines whether this set fully covers the given interval.
    /// Because spans are disjoint, a covered interval lies entirely within a single span.
    /// </summary>
    /// <param name="interval">The interval to test.</param>
    /// <returns>True when every coordinate of the interval is covered by this set.</returns>
    public bool Contains(GenomeInterval interval)
    {
        if (!interval.IsValid)
        {
            return false;
        }

        int index = FindLargestStartAtOrBefore(_spans, interval.OneBasedStart);
        return index >= 0 && _spans[index].OneBasedEndInclusive >= interval.OneBasedEndInclusive;
    }

    /// <summary>Determines whether this set shares at least one base with the given interval.</summary>
    /// <param name="interval">The interval to test.</param>
    /// <returns>True when any span of this set overlaps the interval.</returns>
    public bool Overlaps(GenomeInterval interval)
    {
        if (!interval.IsValid)
        {
            return false;
        }

        int index = FindLargestStartAtOrBefore(_spans, interval.OneBasedEndInclusive);
        return index >= 0 && _spans[index].OneBasedEndInclusive >= interval.OneBasedStart;
    }

    /// <summary>Computes the union of this set and the given set.</summary>
    /// <param name="other">The set to combine with this one.</param>
    /// <returns>A new set covering every coordinate covered by either set.</returns>
    public GenomicIntervalSet Union(GenomicIntervalSet other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        var combined = new GenomeInterval[_spans.Length + other._spans.Length];
        Array.Copy(_spans, 0, combined, 0, _spans.Length);
        Array.Copy(other._spans, 0, combined, _spans.Length, other._spans.Length);
        return new GenomicIntervalSet(combined);
    }

    /// <summary>Computes the intersection of this set and the given set.</summary>
    /// <param name="other">The set to intersect with this one.</param>
    /// <returns>A new set covering exactly the coordinates covered by both sets.</returns>
    public GenomicIntervalSet Intersect(GenomicIntervalSet other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        var result = new List<GenomeInterval>();
        int i = 0;
        int j = 0;
        while (i < _spans.Length && j < other._spans.Length)
        {
            var left = _spans[i];
            var right = other._spans[j];
            if (left.Overlaps(right) && left.Intersect(right) is { } shared)
            {
                result.Add(shared);
            }

            if (left.OneBasedEndInclusive <= right.OneBasedEndInclusive)
            {
                i++;
            }

            if (right.OneBasedEndInclusive <= left.OneBasedEndInclusive)
            {
                j++;
            }
        }

        return new GenomicIntervalSet(result);
    }

    /// <summary>Removes every coordinate of the given set from this set.</summary>
    /// <param name="other">The set to remove.</param>
    /// <returns>A new set covering exactly the coordinates of this set not covered by <paramref name="other"/>.</returns>
    public GenomicIntervalSet Subtract(GenomicIntervalSet other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        var result = new List<GenomeInterval>();
        foreach (var span in _spans)
        {
            int j = 0;
            while (j < other._spans.Length && other._spans[j].OneBasedEndInclusive < span.OneBasedStart)
            {
                j++;
            }

            GenomeInterval? remaining = span;
            while (j < other._spans.Length && remaining is { } current && other._spans[j].OneBasedStart <= current.OneBasedEndInclusive)
            {
                var subtraction = current.Subtract(other._spans[j]);
                if (subtraction.Left is { } left)
                {
                    result.Add(left);
                }

                remaining = subtraction.Right;
                j++;
            }

            if (remaining is { } rest)
            {
                result.Add(rest);
            }
        }

        return new GenomicIntervalSet(result);
    }

    /// <summary>
    /// Computes the portions of the given interval not covered by this set.
    /// This is the inverse of <see cref="Intersect"/>: the result plus the covered
    /// portions equals the span of <paramref name="within"/>.
    /// </summary>
    /// <param name="within">The bounding interval to complement within.</param>
    /// <returns>A new set covering exactly the coordinates of <paramref name="within"/> not covered by this set.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="within"/> is invalid.</exception>
    public GenomicIntervalSet Complement(GenomeInterval within)
    {
        if (!within.IsValid)
        {
            throw new GenomicsValidationException("The bounding interval must be valid; the default value cannot bound a complement.", nameof(within));
        }

        var result = new List<GenomeInterval>();
        long cursor = within.OneBasedStart;
        int i = 0;
        while (i < _spans.Length && _spans[i].OneBasedEndInclusive < cursor)
        {
            i++;
        }

        while (i < _spans.Length && _spans[i].OneBasedStart <= within.OneBasedEndInclusive)
        {
            long gapEnd = _spans[i].OneBasedStart - 1L;
            if (gapEnd >= cursor)
            {
                result.Add(GenomeInterval.FromOneBasedInclusive((int)cursor, (int)gapEnd));
            }

            cursor = _spans[i].OneBasedEndInclusive + 1L;
            if (cursor > within.OneBasedEndInclusive)
            {
                i = _spans.Length;
                break;
            }

            i++;
        }

        if (cursor <= within.OneBasedEndInclusive)
        {
            result.Add(GenomeInterval.FromOneBasedInclusive((int)cursor, within.OneBasedEndInclusive));
        }

        return new GenomicIntervalSet(result);
    }

    /// <summary>Enumerates the spans of this set, ordered by start coordinate.</summary>
    /// <returns>An enumerator over the normalized spans.</returns>
    public IEnumerator<GenomeInterval> GetEnumerator()
    {
        foreach (var span in _spans)
        {
            yield return span;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public override string ToString() => string.Join("; ", _spans);

    private bool ContainsSpan(int oneBasedPosition)
    {
        int index = FindLargestStartAtOrBefore(_spans, oneBasedPosition);
        return index >= 0 && _spans[index].OneBasedEndInclusive >= oneBasedPosition;
    }

    private static GenomeInterval[] Normalize(IEnumerable<GenomeInterval> intervals)
    {
        var sorted = new List<GenomeInterval>();
        foreach (var interval in intervals)
        {
            if (!interval.IsValid)
            {
                throw new GenomicsValidationException("An interval in a set must be valid; the default value is not a valid interval.", nameof(intervals));
            }

            sorted.Add(interval);
        }

        sorted.Sort((left, right) => left.CompareTo(right));

        var result = new List<GenomeInterval>(sorted.Count);
        foreach (var interval in sorted)
        {
            if (result.Count == 0)
            {
                result.Add(interval);
                continue;
            }

            var last = result[result.Count - 1];
            long gap = interval.OneBasedStart - (long)last.OneBasedEndInclusive;
            if (gap <= 1)
            {
                int end = Math.Max(last.OneBasedEndInclusive, interval.OneBasedEndInclusive);
                result[result.Count - 1] = GenomeInterval.FromOneBasedInclusive(last.OneBasedStart, end);
            }
            else
            {
                result.Add(interval);
            }
        }

        return result.Count == 0 ? Array.Empty<GenomeInterval>() : result.ToArray();
    }

    private static int FindLargestStartAtOrBefore(GenomeInterval[] spans, int oneBasedPosition)
    {
        int low = 0;
        int high = spans.Length - 1;
        int index = -1;
        while (low <= high)
        {
            int mid = (low + high) / 2;
            if (spans[mid].OneBasedStart <= oneBasedPosition)
            {
                index = mid;
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        return index;
    }
}