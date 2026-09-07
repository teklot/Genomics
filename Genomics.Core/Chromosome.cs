using System;

namespace Genomics;
/// <summary>
/// A chromosome of a reference genome assembly — a named reference sequence
/// with a known length.
/// <para>
/// Two chromosomes are equal when their names refer to the same sequence and
/// their lengths agree. Names compared following <see cref="ChromosomeName.Equals(string, string)"/>:
/// the optional <c>chr</c> prefix is ignored and matching is case-insensitive.
/// </para>
/// </summary>
public sealed class Chromosome : IEquatable<Chromosome>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Chromosome"/> class, validating the definition.
    /// </summary>
    /// <param name="name">The chromosome name, for example <c>"1"</c>, <c>"chr1"</c>, <c>"X"</c> or <c>"MT"</c>.</param>
    /// <param name="length">The length of the chromosome in bases.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="name"/> is blank or <paramref name="length"/> is not positive.</exception>
    public Chromosome(string name, long length)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new GenomicsValidationException("A chromosome name must not be null or whitespace.", nameof(name));
        }

        if (length <= 0)
        {
            throw new GenomicsValidationException("A chromosome length must be greater than zero.", nameof(length));
        }

        Name = name;
        Length = length;
    }

    /// <summary>Gets the chromosome name.</summary>
    public string Name { get; }

    /// <summary>Gets the length of the chromosome in bases.</summary>
    public long Length { get; }

    /// <summary>Gets a value indicating whether this chromosome holds a valid definition.</summary>
    public bool IsValid => !string.IsNullOrWhiteSpace(Name) && Length > 0;

    /// <summary>Determines whether two chromosome names resolve to the same chromosome.</summary>
    /// <param name="other">The chromosome to compare with this instance.</param>
    /// <returns>True when both chromosomes share a name (prefix- and case-insensitive) and length.</returns>
    public bool Equals(Chromosome? other)
        => other is not null && Length == other.Length && ChromosomeName.Equals(Name, other.Name);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Chromosome other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            return ((ChromosomeName.Normalize(Name) ?? string.Empty).ToUpperInvariant().GetHashCode() * 397) ^ Length.GetHashCode();
        }
    }

    /// <summary>Checks value equality between two chromosomes.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>True when the chromosomes are equal.</returns>
    public static bool operator ==(Chromosome? left, Chromosome? right)
        => ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    /// <summary>Checks value inequality between two chromosomes.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>True when the chromosomes are not equal.</returns>
    public static bool operator !=(Chromosome? left, Chromosome? right) => !(left == right);

    /// <inheritdoc />
    public override string ToString() => Name;
}
