namespace Genomics;

/// <summary>
/// One allele of a variant — the sequence present at a given <see cref="Locus"/>,
/// marked either as the reference allele or an alternate allele.
/// </summary>
public sealed record Allele
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Allele"/> record, validating the sequence.
    /// </summary>
    /// <param name="locus">The locus this allele occupies.</param>
    /// <param name="sequence">The nucleotide sequence of the allele.</param>
    /// <param name="isReference">Whether this is the reference allele. Defaults to false.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> is not a valid allele sequence.</exception>
    public Allele(Locus locus, string sequence, bool isReference = false)
    {
        if (!IsValidSequence(sequence))
        {
            throw new GenomicsValidationException("An allele sequence must be non-empty and contain only A, C, G, T or N (case-insensitive).", nameof(sequence));
        }

        Locus = locus;
        Sequence = sequence;
        IsReference = isReference;
    }

    /// <summary>Gets the locus this allele occupies.</summary>
    public Locus Locus { get; }

    /// <summary>Gets the nucleotide sequence of the allele.</summary>
    public string Sequence { get; }

    /// <summary>Gets a value indicating whether this is the reference allele.</summary>
    public bool IsReference { get; }

    /// <summary>
    /// Gets a value indicating whether the given text is a valid allele sequence:
    /// non-empty and composed only of the bases A, C, G, T, N (upper or lower case).
    /// </summary>
    /// <param name="sequence">The sequence to validate.</param>
    /// <returns>True when the sequence is valid.</returns>
    public static bool IsValidSequence(string sequence)
    {
        if (string.IsNullOrEmpty(sequence))
        {
            return false;
        }

        foreach (var c in sequence)
        {
            switch (char.ToUpper(c))
            {
                case 'A':
                case 'C':
                case 'G':
                case 'T':
                case 'N':
                    continue;
                default:
                    return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString() => $"{(IsReference ? "ref" : "alt")}:{Sequence}";
}