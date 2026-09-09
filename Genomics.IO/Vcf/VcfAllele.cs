using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// One allele of a VCF variant record: the reference allele at the variant
/// position, or one of the alternate alleles. The sequence text is preserved
/// exactly as written in the file; symbolic alleles (<c>&lt;DEL&gt;</c> and the
/// like), the spanning-deletion allele <c>*</c>, and breakends are carried
/// faithfully and only classified.
/// </summary>
public sealed record VcfAllele
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfAllele"/> record.
    /// </summary>
    /// <param name="sequence">The allele text exactly as written in the file.</param>
    /// <param name="isReference">Whether this is the reference allele.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> is null or empty.</exception>
    public VcfAllele(string sequence, bool isReference)
    {
        if (string.IsNullOrEmpty(sequence))
        {
            throw new GenomicsValidationException("A VCF allele must not be empty.", nameof(sequence));
        }

        Sequence = sequence;
        IsReference = isReference;
    }

    /// <summary>Gets the allele text exactly as written in the file.</summary>
    public string Sequence { get; }

    /// <summary>Gets a value indicating whether this is the reference allele.</summary>
    public bool IsReference { get; }

    /// <summary>Gets a value indicating whether the allele is symbolic: an angle-bracket
    /// form such as <c>&lt;DEL&gt;</c>, the spanning-duplication allele <c>*</c>, or a breakend.</summary>
    public bool IsSymbolic =>
        (Sequence.Length >= 2 && Sequence[0] == '<' && Sequence[Sequence.Length - 1] == '>') ||
        Sequence == "*" ||
        Sequence.IndexOf('[') >= 0 ||
        Sequence.IndexOf(']') >= 0;

    /// <summary>Gets a value indicating whether the allele is a breakend
    /// (a single-breakend or mate-breakend form containing brackets).</summary>
    public bool IsBreakend => Sequence.IndexOf('[') >= 0 || Sequence.IndexOf(']') >= 0;

    /// <summary>Returns the allele text.</summary>
    /// <returns>The allele as written in the file.</returns>
    public override string ToString() => Sequence;
}