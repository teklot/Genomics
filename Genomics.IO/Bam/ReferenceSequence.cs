using System;

namespace Genomics.IO.Bam;

/// <summary>
/// A reference sequence dictionary entry from the BAM header: the sequence
/// name and its length in bases.
/// </summary>
public sealed record ReferenceSequence
{
    /// <summary>
    /// Initializes a new <see cref="ReferenceSequence"/>.
    /// </summary>
    /// <param name="name">The reference sequence name.</param>
    /// <param name="length">The reference sequence length in bases.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="name"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="name"/> is empty or <paramref name="length"/> is negative.</exception>
    public ReferenceSequence(string name, int length)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (name.Length == 0)
        {
            throw new GenomicsValidationException("A BAM reference sequence name must not be empty.", nameof(name));
        }

        if (length < 0)
        {
            throw new GenomicsValidationException("A BAM reference sequence length must be non-negative.", nameof(length));
        }

        Name = name;
        Length = length;
    }

    /// <summary>Gets the reference sequence name.</summary>
    public string Name { get; }

    /// <summary>Gets the reference sequence length in bases.</summary>
    public int Length { get; }
}
