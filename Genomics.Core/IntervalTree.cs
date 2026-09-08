using System;
using System.Collections.Generic;

namespace Genomics;

/// <summary>
/// A settled (built once, query-only) interval index mapping intervals to values,
/// supporting fast overlap, containment and point-stabbing queries.
/// <para>
/// Entries are stored sorted by start coordinate alongside a running maximum end
/// coordinate, giving typical O(log n + k) queries where k is the result size.
/// The tree is value-bearing: the same interval may map to many values, which
/// supports overlapping features such as regions, variants or read alignments.
/// </para>
/// </summary>
/// <typeparam name="TValue">The type of value associated with each interval.</typeparam>
public sealed class IntervalTree<TValue>
{
    private readonly int[] _starts;
    private readonly int[] _ends;
    private readonly int[] _maxEnds;
    private readonly int[] _ordinals;
    private readonly TValue[] _values;

    /// <summary>
    /// Initializes a new instance from a sequence of interval/value pairs.
    /// </summary>
    /// <param name="entries">The interval/value pairs to index; duplicates are retained.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="entries"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When any interval is invalid.</exception>
    public IntervalTree(IEnumerable<KeyValuePair<GenomeInterval, TValue>> entries)
    {
        if (entries is null)
        {
            throw new ArgumentNullException(nameof(entries));
        }

        var collected = new List<(GenomeInterval Interval, TValue Value, int Ordinal)>();
        int ordinal = 0;
        foreach (var entry in entries)
        {
            if (!entry.Key.IsValid)
            {
                throw new GenomicsValidationException("An entry interval must be valid; the default value is not a valid interval.", nameof(entries));
            }

            collected.Add((entry.Key, entry.Value, ordinal++));
        }

        (_starts, _ends, _maxEnds, _ordinals, _values) = Build(collected);
    }

    /// <summary>
    /// Initializes a new instance from a sequence of intervals and a value factory.
    /// </summary>
    /// <param name="intervals">The intervals to index; duplicates are retained.</param>
    /// <param name="valueFactory">A function producing the value for each interval.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="intervals"/> or <paramref name="valueFactory"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When any interval is invalid.</exception>
    public IntervalTree(IEnumerable<GenomeInterval> intervals, Func<GenomeInterval, TValue> valueFactory)
    {
        if (intervals is null)
        {
            throw new ArgumentNullException(nameof(intervals));
        }

        if (valueFactory is null)
        {
            throw new ArgumentNullException(nameof(valueFactory));
        }

        var collected = new List<(GenomeInterval Interval, TValue Value, int Ordinal)>();
        int ordinal = 0;
        foreach (var interval in intervals)
        {
            if (!interval.IsValid)
            {
                throw new GenomicsValidationException("An interval to index must be valid; the default value is not a valid interval.", nameof(intervals));
            }

            collected.Add((interval, valueFactory(interval), ordinal++));
        }

        (_starts, _ends, _maxEnds, _ordinals, _values) = Build(collected);
    }

    /// <summary>Gets the number of entries in this tree.</summary>
    public int Count => _values.Length;

    /// <summary>Gets a value indicating whether this tree contains no entries.</summary>
    public bool IsEmpty => _values.Length == 0;

    /// <summary>
    /// Finds every value whose interval shares at least one base with the query interval.
    /// </summary>
    /// <param name="query">The interval to test against.</param>
    /// <returns>The matching values, ordered by interval start (then end, then input order).</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="query"/> is invalid.</exception>
    public IEnumerable<TValue> FindOverlaps(GenomeInterval query)
    {
        ValidateQuery(query);
        int upper = UpperBound(_starts, query.OneBasedEndInclusive);
        var matches = new List<(int Start, int End, int Ordinal, TValue Value)>();
        for (int i = upper - 1; i >= 0 && _maxEnds[i] >= query.OneBasedStart; i--)
        {
            if (_ends[i] >= query.OneBasedStart)
            {
                matches.Add((_starts[i], _ends[i], _ordinals[i], _values[i]));
            }
        }

        return SortAndProject(matches);
    }

    /// <summary>
    /// Finds every value whose interval contains the given position (inclusive of both endpoints).
    /// Equivalent to <see cref="FindOverlaps(GenomeInterval)"/> with a single-base interval.
    /// </summary>
    /// <param name="position">The position to test.</param>
    /// <returns>The matching values, ordered by interval start (then end, then input order).</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="position"/> is invalid.</exception>
    public IEnumerable<TValue> FindOverlaps(GenomePosition position)
    {
        if (!position.IsValid)
        {
            throw new GenomicsValidationException("The query position must be valid; the default value is not a valid position.", nameof(position));
        }

        return FindOverlaps(GenomeInterval.FromOneBasedInclusive(position.OneBased, position.OneBased));
    }

    /// <summary>
    /// Finds every value whose interval lies entirely within the query interval.
    /// </summary>
    /// <param name="query">The containing interval.</param>
    /// <returns>The matching values, ordered by interval start (then end, then input order).</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="query"/> is invalid.</exception>
    public IEnumerable<TValue> FindContainedBy(GenomeInterval query)
    {
        ValidateQuery(query);
        int lower = LowerBound(_starts, query.OneBasedStart);
        int upper = UpperBound(_starts, query.OneBasedEndInclusive);
        var matches = new List<(int Start, int End, int Ordinal, TValue Value)>();
        for (int i = lower; i < upper; i++)
        {
            if (_ends[i] <= query.OneBasedEndInclusive)
            {
                matches.Add((_starts[i], _ends[i], _ordinals[i], _values[i]));
            }
        }

        return SortAndProject(matches);
    }

    /// <summary>
    /// Finds every value whose interval fully contains the query interval.
    /// When the query is a single position this reports every interval covering that position.
    /// </summary>
    /// <param name="query">The interval to be contained.</param>
    /// <returns>The matching values, ordered by interval start (then end, then input order).</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="query"/> is invalid.</exception>
    public IEnumerable<TValue> FindContaining(GenomeInterval query)
    {
        ValidateQuery(query);
        int upper = UpperBound(_starts, query.OneBasedStart);
        var matches = new List<(int Start, int End, int Ordinal, TValue Value)>();
        for (int i = 0; i < upper; i++)
        {
            if (_ends[i] >= query.OneBasedEndInclusive)
            {
                matches.Add((_starts[i], _ends[i], _ordinals[i], _values[i]));
            }
        }

        return SortAndProject(matches);
    }

    private static (int[] Starts, int[] Ends, int[] MaxEnds, int[] Ordinals, TValue[] Values) Build(
        List<(GenomeInterval Interval, TValue Value, int Ordinal)> collected)
    {
        collected.Sort((left, right) =>
        {
            int comparison = left.Interval.CompareTo(right.Interval);
            return comparison != 0 ? comparison : left.Ordinal.CompareTo(right.Ordinal);
        });

        int count = collected.Count;
        var starts = new int[count];
        var ends = new int[count];
        var maxEnds = new int[count];
        var ordinals = new int[count];
        var values = new TValue[count];

        int runningMaxEnd = 0;
        for (int i = 0; i < count; i++)
        {
            var entry = collected[i];
            starts[i] = entry.Interval.OneBasedStart;
            ends[i] = entry.Interval.OneBasedEndInclusive;
            maxEnds[i] = Math.Max(runningMaxEnd, ends[i]);
            runningMaxEnd = maxEnds[i];
            ordinals[i] = entry.Ordinal;
            values[i] = entry.Value;
        }

        return (starts, ends, maxEnds, ordinals, values);
    }

    private static IEnumerable<TValue> SortAndProject(List<(int Start, int End, int Ordinal, TValue Value)> matches)
    {
        matches.Sort((left, right) =>
        {
            int comparison = left.Start.CompareTo(right.Start);
            if (comparison != 0)
            {
                return comparison;
            }

            comparison = left.End.CompareTo(right.End);
            return comparison != 0 ? comparison : left.Ordinal.CompareTo(right.Ordinal);
        });

        var values = new TValue[matches.Count];
        for (int i = 0; i < matches.Count; i++)
        {
            values[i] = matches[i].Value;
        }

        return values;
    }

    private static void ValidateQuery(GenomeInterval query)
    {
        if (!query.IsValid)
        {
            throw new GenomicsValidationException("The query interval must be valid; the default value is not a valid interval.", nameof(query));
        }
    }

    private static int LowerBound(int[] values, int key)
    {
        int low = 0;
        int high = values.Length;
        while (low < high)
        {
            int mid = (low + high) / 2;
            if (values[mid] < key)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        return low;
    }

    private static int UpperBound(int[] values, int key)
    {
        int low = 0;
        int high = values.Length;
        while (low < high)
        {
            int mid = (low + high) / 2;
            if (values[mid] <= key)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        return low;
    }
}