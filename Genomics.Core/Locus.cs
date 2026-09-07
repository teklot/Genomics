namespace Genomics;

/// <summary>
/// A specific position on a chromosome — the location of a feature, read,
/// or variant. Combines a <see cref="Chromosome"/> with a <see cref="GenomePosition"/>.
/// <para>A locus always has a chromosome; the default value is an invalid sentinel.</para>
/// </summary>
/// <param name="Chromosome">The chromosome the position belongs to.</param>
/// <param name="Position">The coordinate on that chromosome.</param>
public readonly record struct Locus(Chromosome Chromosome, GenomePosition Position)
{
    /// <summary>Gets a value indicating whether the locus references a valid chromosome and position.</summary>
    public bool IsValid => Chromosome is not null && Position.IsValid;

    /// <inheritdoc />
    public override string ToString() => $"{Chromosome?.Name}:{Position.OneBased}";
}