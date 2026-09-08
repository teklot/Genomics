namespace Genomics;

/// <summary>
/// A contiguous span on a chromosome — a locus with a length.
/// Combines a <see cref="Chromosome"/> with a <see cref="GenomeInterval"/>.
/// <para>A region always has a chromosome; the default value is an invalid sentinel.</para>
/// </summary>
/// <param name="Chromosome">The chromosome the region belongs to.</param>
/// <param name="Interval">The interval on that chromosome.</param>
public readonly record struct GenomeRegion(Chromosome Chromosome, GenomeInterval Interval)
{
    /// <summary>
    /// Creates a region from 1-based inclusive coordinates.
    /// </summary>
    /// <param name="chromosome">The chromosome.</param>
    /// <param name="start">The 1-based start coordinate.</param>
    /// <param name="end">The 1-based inclusive end coordinate.</param>
    /// <returns>The corresponding <see cref="GenomeRegion"/>.</returns>
    public static GenomeRegion FromOneBasedInclusive(Chromosome chromosome, int start, int end)
        => new(chromosome, GenomeInterval.FromOneBasedInclusive(start, end));

    /// <summary>
    /// Creates a region from 0-based half-open coordinates.
    /// </summary>
    /// <param name="chromosome">The chromosome.</param>
    /// <param name="start">The 0-based start coordinate (inclusive).</param>
    /// <param name="end">The 0-based end coordinate (exclusive).</param>
    /// <returns>The corresponding <see cref="GenomeRegion"/>.</returns>
    public static GenomeRegion FromZeroBasedHalfOpen(Chromosome chromosome, int start, int end)
        => new(chromosome, GenomeInterval.FromZeroBasedHalfOpen(start, end));

    /// <summary>Gets the region start as a <see cref="GenomePosition"/>.</summary>
    public GenomePosition Start => Interval.Start;

    /// <summary>Gets the region end as a <see cref="GenomePosition"/>.</summary>
    public GenomePosition End => Interval.End;

    /// <summary>Gets the region length in bases.</summary>
    public long Length => Interval.Length;

    /// <summary>Gets a value indicating whether the region references a valid chromosome and interval.</summary>
    public bool IsValid => Chromosome is not null && Interval.IsValid;

    /// <summary>Determines whether the region contains the given locus.</summary>
    /// <param name="locus">The locus to test.</param>
    /// <returns>True when the locus is on the same chromosome and within the region.</returns>
    public bool Contains(Locus locus) => Chromosome is not null && Chromosome == locus.Chromosome && Interval.Contains(locus.Position);

    /// <summary>Determines whether the region contains the given position.</summary>
    /// <param name="position">The position to test.</param>
    /// <returns>True when the position falls within the region interval.</returns>
    public bool Contains(GenomePosition position) => Interval.Contains(position);

    /// <summary>
    /// Determines whether the region shares at least one base with another region.
    /// Regions on different chromosomes never overlap.
    /// </summary>
    /// <param name="other">The region to test.</param>
    /// <returns>True when both regions are valid, on the same chromosome, and share at least one coordinate.</returns>
    public bool Overlaps(GenomeRegion other) => IsValid && other.IsValid && Chromosome == other.Chromosome && Interval.Overlaps(other.Interval);

    /// <summary>
    /// Computes the number of bases strictly between this region and the given region.
    /// Returns 0 when the regions overlap or are adjacent on the same chromosome.
    /// </summary>
    /// <param name="other">The region to measure against.</param>
    /// <returns>The number of bases separating the two regions, or null when they are on different chromosomes.</returns>
    /// <exception cref="GenomicsValidationException">When either region is invalid.</exception>
    public long? DistanceTo(GenomeRegion other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This region must be valid; the default value is not a measurable region.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The region to measure against must be valid; the default value is not a measurable region.", nameof(other));
        }

        if (Chromosome != other.Chromosome)
        {
            return null;
        }

        return Interval.DistanceTo(other.Interval);
    }

    /// <summary>
    /// Computes the shared span of this region and the given region.
    /// </summary>
    /// <param name="other">The region to intersect with.</param>
    /// <returns>The overlap region, or null when they are on different chromosomes or share no base.</returns>
    /// <exception cref="GenomicsValidationException">When either region is invalid.</exception>
    public GenomeRegion? Intersect(GenomeRegion other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This region must be valid; the default value is not a measurable region.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The region to intersect with must be valid; the default value is not a measurable region.", nameof(other));
        }

        if (Chromosome != other.Chromosome || Interval.Intersect(other.Interval) is not { } shared)
        {
            return null;
        }

        return new GenomeRegion(Chromosome, shared);
    }

    /// <summary>
    /// Computes the smallest region that fully covers this region and the given region,
    /// merging them when they are on the same chromosome and overlap or are adjacent.
    /// </summary>
    /// <param name="other">The region to merge with.</param>
    /// <returns>The combined region, or null when they are on different chromosomes or separated by at least one base.</returns>
    /// <exception cref="GenomicsValidationException">When either region is invalid.</exception>
    public GenomeRegion? Merge(GenomeRegion other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This region must be valid; the default value is not a measurable region.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The region to merge with must be valid; the default value is not a measurable region.", nameof(other));
        }

        if (Chromosome != other.Chromosome || Interval.Merge(other.Interval) is not { } combined)
        {
            return null;
        }

        return new GenomeRegion(Chromosome, combined);
    }

    /// <summary>
    /// Removes the given region from this region, producing zero, one or two remaining pieces.
    /// </summary>
    /// <param name="other">The region to remove.</param>
    /// <returns>The leftover pieces, ordered from left to right. Regions on different chromosomes subtract to the original region.</returns>
    /// <exception cref="GenomicsValidationException">When either region is invalid.</exception>
    public GenomeRegionSubtraction Subtract(GenomeRegion other)
    {
        if (!IsValid)
        {
            throw new GenomicsValidationException("This region must be valid; the default value is not a measurable region.");
        }

        if (!other.IsValid)
        {
            throw new GenomicsValidationException("The region to remove must be valid; the default value is not a measurable region.", nameof(other));
        }

        if (Chromosome != other.Chromosome)
        {
            return new GenomeRegionSubtraction(this, null);
        }

        var subtraction = Interval.Subtract(other.Interval);
        GenomeRegion? left = subtraction.Left is { } l ? new GenomeRegion(Chromosome, l) : null;
        GenomeRegion? right = subtraction.Right is { } r ? new GenomeRegion(Chromosome, r) : null;
        return new GenomeRegionSubtraction(left, right);
    }

    /// <inheritdoc />
    public override string ToString() => $"{Chromosome?.Name}:{Interval}";
}