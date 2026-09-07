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

    /// <inheritdoc />
    public override string ToString() => $"{Chromosome?.Name}:{Interval}";
}