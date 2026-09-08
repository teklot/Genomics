using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Genomics;

/// <summary>
/// An immutable, normalized collection of non-overlapping regions on multiple
/// chromosomes.
/// <para>
/// Regions are grouped by chromosome (compared via <see cref="Chromosome"/> value
/// semantics); within each chromosome the spans are sorted by start and merged so
/// that overlapping or adjacent spans collapse into one. Operations are
/// chromosome-aware: they never combine regions on different chromosomes.
/// Enumeration is deterministic, ordered by chromosome name then start coordinate.
/// </para>
/// </summary>
public sealed class GenomeRegionSet : IEnumerable<GenomeRegion>
{
    private readonly Dictionary<Chromosome, GenomicIntervalSet> _byChromosome;

    /// <summary>
    /// Initializes a new instance from any sequence of regions, normalizing the input.
    /// </summary>
    /// <param name="regions">The regions to include; duplicates, overlaps and adjacent spans are collapsed.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="regions"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When any region is invalid.</exception>
    public GenomeRegionSet(IEnumerable<GenomeRegion> regions)
    {
        if (regions is null)
        {
            throw new ArgumentNullException(nameof(regions));
        }

        var raw = new Dictionary<Chromosome, List<GenomeInterval>>();
        foreach (var region in regions)
        {
            if (!region.IsValid)
            {
                throw new GenomicsValidationException("A region in a set must be valid; the default value is not a valid region.", nameof(regions));
            }

            if (!raw.TryGetValue(region.Chromosome, out var intervals))
            {
                intervals = new List<GenomeInterval>();
                raw.Add(region.Chromosome, intervals);
            }

            intervals.Add(region.Interval);
        }

        _byChromosome = new Dictionary<Chromosome, GenomicIntervalSet>(raw.Count);
        foreach (var group in raw)
        {
            _byChromosome.Add(group.Key, new GenomicIntervalSet(group.Value));
        }
    }

    private GenomeRegionSet(Dictionary<Chromosome, GenomicIntervalSet> byChromosome) => _byChromosome = byChromosome;

    /// <summary>Gets a value indicating whether this set contains no regions on any chromosome.</summary>
    public bool IsEmpty => _byChromosome.Count == 0;

    /// <summary>Gets the number of chromosomes with at least one span in this set.</summary>
    public int ChromosomeCount => _byChromosome.Count;

    /// <summary>Gets the total number of spans across all chromosomes.</summary>
    public long Count
    {
        get
        {
            long total = 0;
            foreach (var set in _byChromosome.Values)
            {
                total += set.Count;
            }

            return total;
        }
    }

    /// <summary>
    /// Determines whether this set fully covers the given region.
    /// Because spans are disjoint, a covered region lies entirely within a single span.
    /// </summary>
    /// <param name="region">The region to test.</param>
    /// <returns>True when every coordinate of the region is covered by this set.</returns>
    public bool Contains(GenomeRegion region)
    {
        if (!region.IsValid)
        {
            return false;
        }

        return _byChromosome.TryGetValue(region.Chromosome, out var set) && set.Contains(region.Interval);
    }

    /// <summary>Determines whether this set shares at least one base with the given region.</summary>
    /// <param name="region">The region to test.</param>
    /// <returns>True when any span of this set on the same chromosome overlaps the region.</returns>
    public bool Overlaps(GenomeRegion region)
    {
        if (!region.IsValid)
        {
            return false;
        }

        return _byChromosome.TryGetValue(region.Chromosome, out var set) && set.Overlaps(region.Interval);
    }

    /// <summary>Computes the union of this set and the given set.</summary>
    /// <param name="other">The set to combine with this one.</param>
    /// <returns>A new set covering every coordinate covered by either set.</returns>
    public GenomeRegionSet Union(GenomeRegionSet other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        var result = new Dictionary<Chromosome, GenomicIntervalSet>(_byChromosome.Count + other._byChromosome.Count);
        foreach (var group in _byChromosome)
        {
            result.Add(group.Key, group.Value);
        }

        foreach (var group in other._byChromosome)
        {
            if (result.TryGetValue(group.Key, out var existing))
            {
                result[group.Key] = existing.Union(group.Value);
            }
            else
            {
                result.Add(group.Key, group.Value);
            }
        }

        return new GenomeRegionSet(result);
    }

    /// <summary>Computes the intersection of this set and the given set.</summary>
    /// <param name="other">The set to intersect with this one.</param>
    /// <returns>A new set covering exactly the coordinates covered by both sets.</returns>
    public GenomeRegionSet Intersect(GenomeRegionSet other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        var result = new Dictionary<Chromosome, GenomicIntervalSet>();
        foreach (var group in _byChromosome)
        {
            if (other._byChromosome.TryGetValue(group.Key, out var otherSet))
            {
                result.Add(group.Key, group.Value.Intersect(otherSet));
            }
        }

        return new GenomeRegionSet(result);
    }

    /// <summary>Removes every coordinate of the given set from this set.</summary>
    /// <param name="other">The set to remove.</param>
    /// <returns>A new set covering exactly the coordinates of this set not covered by <paramref name="other"/>.</returns>
    public GenomeRegionSet Subtract(GenomeRegionSet other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        var result = new Dictionary<Chromosome, GenomicIntervalSet>(_byChromosome.Count);
        foreach (var group in _byChromosome)
        {
            var remaining = other._byChromosome.TryGetValue(group.Key, out var otherSet) ? group.Value.Subtract(otherSet) : group.Value;
            result.Add(group.Key, remaining);
        }

        return new GenomeRegionSet(result);
    }

    /// <summary>
    /// Computes the portions of the given region not covered by this set.
    /// This is the inverse of <see cref="Intersect"/>: the result plus the covered
    /// portions equals the span of <paramref name="within"/>.
    /// </summary>
    /// <param name="within">The bounding region to complement within.</param>
    /// <returns>A new set covering exactly the coordinates of <paramref name="within"/> not covered by this set.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="within"/> is invalid.</exception>
    public GenomeRegionSet Complement(GenomeRegion within)
    {
        if (!within.IsValid)
        {
            throw new GenomicsValidationException("The bounding region must be valid; the default value cannot bound a complement.", nameof(within));
        }

        if (!_byChromosome.TryGetValue(within.Chromosome, out var set))
        {
            return new GenomeRegionSet(new[] { within });
        }

        var complements = set.Complement(within.Interval);
        var result = new List<GenomeRegion>();
        foreach (var span in complements)
        {
            result.Add(new GenomeRegion(within.Chromosome, span));
        }

        return new GenomeRegionSet(result);
    }

    /// <summary>Enumerates the spans of this set, ordered by chromosome name then start coordinate.</summary>
    /// <returns>An enumerator over the normalized regions.</returns>
    public IEnumerator<GenomeRegion> GetEnumerator()
    {
        foreach (var chromosome in _byChromosome.Keys.OrderBy(c => c.Name, StringComparer.Ordinal))
        {
            foreach (var span in _byChromosome[chromosome])
            {
                yield return new GenomeRegion(chromosome, span);
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public override string ToString() => $"GenomeRegionSet: {Count} spans across {ChromosomeCount} chromosome(s)";
}