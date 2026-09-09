using System;
using System.Collections.Generic;
using System.Globalization;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// One variant record of a VCF file, parsed from a tab-separated row. The CHROM
/// name, alleles and ids are preserved exactly as written; the position is
/// 1-based per the VCF specification, and missing (<c>.</c>) values map to
/// empty lists, null quality and an empty <see cref="VcfInfo"/>.
/// </summary>
public sealed record VcfRecord
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfRecord"/> record.
    /// </summary>
    /// <param name="chromosome">The CHROM value.</param>
    /// <param name="position">The 1-based POS value.</param>
    /// <param name="ids">The ID tokens; empty when the column is <c>.</c>.</param>
    /// <param name="reference">The reference allele.</param>
    /// <param name="alternates">The alternate alleles; empty when the column is <c>.</c>.</param>
    /// <param name="quality">The QUAL value, or null when missing.</param>
    /// <param name="filters">The FILTER tokens; empty when the column is <c>.</c>.</param>
    /// <param name="info">The INFO column; use <see cref="VcfInfo.Empty"/> for <c>.</c>.</param>
    /// <param name="formatKeys">The FORMAT keys; empty when the column is absent.</param>
    /// <param name="genotypes">The per-sample genotype data.</param>
    /// <exception cref="ArgumentNullException">When any list parameter is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="chromosome"/> is blank or contains whitespace, or <paramref name="position"/> is not valid, or <paramref name="reference"/> is null.</exception>
    public VcfRecord(
        string chromosome,
        GenomePosition position,
        IReadOnlyList<string> ids,
        VcfAllele? reference,
        IReadOnlyList<VcfAllele> alternates,
        double? quality,
        IReadOnlyList<string> filters,
        VcfInfo info,
        IReadOnlyList<string> formatKeys,
        IReadOnlyList<VcfGenotypeData> genotypes)
    {
        if (chromosome is null)
        {
            throw new ArgumentNullException(nameof(chromosome));
        }

        if (string.IsNullOrWhiteSpace(chromosome) || chromosome.IndexOf(' ') >= 0 || chromosome.IndexOf('\t') >= 0)
        {
            throw new GenomicsValidationException("A VCF CHROM must be a non-empty string without whitespace.", nameof(chromosome));
        }

        if (!position.IsValid)
        {
            throw new GenomicsValidationException("A VCF record requires a valid 1-based position.", nameof(position));
        }

        if (reference is null)
        {
            throw new ArgumentNullException(nameof(reference));
        }

        if (ids is null)
        {
            throw new ArgumentNullException(nameof(ids));
        }

        if (alternates is null)
        {
            throw new ArgumentNullException(nameof(alternates));
        }

        if (filters is null)
        {
            throw new ArgumentNullException(nameof(filters));
        }

        if (info is null)
        {
            throw new ArgumentNullException(nameof(info));
        }

        if (formatKeys is null)
        {
            throw new ArgumentNullException(nameof(formatKeys));
        }

        if (genotypes is null)
        {
            throw new ArgumentNullException(nameof(genotypes));
        }

        Chromosome = chromosome;
        Position = position;
        Ids = ids;
        Reference = reference;
        Alternates = alternates;
        Quality = quality;
        Filters = filters;
        Info = info;
        FormatKeys = formatKeys;
        Genotypes = genotypes;
    }

    /// <summary>Gets the CHROM value exactly as written.</summary>
    public string Chromosome { get; }

    /// <summary>Gets the 1-based POS value.</summary>
    public GenomePosition Position { get; }

    /// <summary>Gets the ID tokens; empty when the column is <c>.</c>.</summary>
    public IReadOnlyList<string> Ids { get; }

    /// <summary>Gets the reference allele.</summary>
    public VcfAllele Reference { get; }

    /// <summary>Gets the alternate alleles; empty when the column is <c>.</c>.</summary>
    public IReadOnlyList<VcfAllele> Alternates { get; }

    /// <summary>Gets the QUAL value, or null when missing.</summary>
    public double? Quality { get; }

    /// <summary>Gets the FILTER tokens; empty when the column is <c>.</c>.</summary>
    public IReadOnlyList<string> Filters { get; }

    /// <summary>Gets the INFO column.</summary>
    public VcfInfo Info { get; }

    /// <summary>Gets the FORMAT keys; empty when the column is absent.</summary>
    public IReadOnlyList<string> FormatKeys { get; }

    /// <summary>Gets the per-sample genotype data.</summary>
    public IReadOnlyList<VcfGenotypeData> Genotypes { get; }

    /// <summary>Gets the 1-based inclusive interval spanned by the reference allele.</summary>
    public GenomeInterval Region =>
        GenomeInterval.FromOneBasedInclusive(Position.OneBased, Position.OneBased + Reference.Sequence.Length - 1);

    /// <summary>Looks up the genotype data for a sample.</summary>
    /// <param name="sampleName">The sample name.</param>
    /// <returns>The genotype data, or null when the sample is not present.</returns>
    public VcfGenotypeData? GenotypeFor(string sampleName)
    {
        foreach (var genotype in Genotypes)
        {
            if (genotype.SampleName == sampleName)
            {
                return genotype;
            }
        }

        return null;
    }

    /// <summary>Returns the record as a canonically formatted VCF row.</summary>
    /// <returns>A single tab-separated line without a trailing newline.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(Chromosome)
            .Append('\t')
            .Append(Position.OneBased.ToString(CultureInfo.InvariantCulture))
            .Append('\t');

        AppendIdColumn(sb);
        sb.Append('\t').Append(Reference.ToString());
        sb.Append('\t');
        AppendAlleles(sb);

        sb.Append('\t');
        if (Quality is null)
        {
            sb.Append('.');
        }
        else
        {
            sb.Append(Quality.Value.ToString("R", CultureInfo.InvariantCulture));
        }

        sb.Append('\t');
        AppendFilters(sb);

        sb.Append('\t').Append(Info.ToString());

        if (FormatKeys.Count > 0)
        {
            sb.Append('\t').Append(string.Join(":", FormatKeys));
            foreach (var genotype in Genotypes)
            {
                sb.Append('\t').Append(genotype.ToString());
            }
        }

        return sb.ToString();
    }

    private void AppendIdColumn(System.Text.StringBuilder sb)
    {
        if (Ids.Count == 0)
        {
            sb.Append('.');
            return;
        }

        sb.Append(Ids[0]);
        for (var i = 1; i < Ids.Count; i++)
        {
            sb.Append(';').Append(Ids[i]);
        }
    }

    private void AppendAlleles(System.Text.StringBuilder sb)
    {
        if (Alternates.Count == 0)
        {
            sb.Append('.');
            return;
        }

        sb.Append(Alternates[0].ToString());
        for (var i = 1; i < Alternates.Count; i++)
        {
            sb.Append(',').Append(Alternates[i].ToString());
        }
    }

    private void AppendFilters(System.Text.StringBuilder sb)
    {
        if (Filters.Count == 0)
        {
            sb.Append('.');
            return;
        }

        sb.Append(Filters[0]);
        for (var i = 1; i < Filters.Count; i++)
        {
            sb.Append(';').Append(Filters[i]);
        }
    }
}