using System;
using System.Collections.Generic;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// The per-sample genotype data of a VCF record: the sample name and the values
/// for each FORMAT key, in file order. The genotype is provided as a strongly
/// typed <see cref="Genotype"/> when the first FORMAT key is <c>GT</c>, and the
/// raw FORMAT values are preserved for round trips.
/// </summary>
public sealed record VcfGenotypeData
{
    private readonly bool _hasGenotype;
    private readonly Genotype? _genotype;

    /// <summary>
    /// Initializes a new instance of the <see cref="VcfGenotypeData"/> record.
    /// </summary>
    /// <param name="sampleName">The sample name, matching a header sample column.</param>
    /// <param name="formatKeys">The FORMAT keys for this record, in file order. The genotype is parsed when the first key is <c>GT</c>.</param>
    /// <param name="fieldValues">The per-sample values, one per <paramref name="formatKeys"/> entry.</param>
    /// <exception cref="ArgumentNullException">When any parameter is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sampleName"/> is blank, or <paramref name="fieldValues"/> count differs from <paramref name="formatKeys"/> count.</exception>
    public VcfGenotypeData(string sampleName, IReadOnlyList<string> formatKeys, IReadOnlyList<VcfFieldValue> fieldValues)
    {
        if (sampleName is null)
        {
            throw new ArgumentNullException(nameof(sampleName));
        }

        if (formatKeys is null)
        {
            throw new ArgumentNullException(nameof(formatKeys));
        }

        if (fieldValues is null)
        {
            throw new ArgumentNullException(nameof(fieldValues));
        }

        if (string.IsNullOrWhiteSpace(sampleName))
        {
            throw new GenomicsValidationException("A sample name must not be null or whitespace.", nameof(sampleName));
        }

        if (formatKeys.Count != fieldValues.Count)
        {
            throw new GenomicsValidationException("Each FORMAT key must have exactly one per-sample value.", nameof(fieldValues));
        }

        SampleName = sampleName;
        FormatKeys = formatKeys;
        FieldValues = fieldValues;

        _hasGenotype = formatKeys.Count > 0 && formatKeys[0] == "GT" && !fieldValues[0].IsMissing;
        if (_hasGenotype)
        {
            _genotype = Genotype.Parse(fieldValues[0].Values[0].ToString());
        }
    }

    /// <summary>Gets the sample name.</summary>
    public string SampleName { get; }

    /// <summary>Gets the FORMAT keys for this record, in file order.</summary>
    public IReadOnlyList<string> FormatKeys { get; }

    /// <summary>Gets the per-sample values, one per FORMAT key, in file order.</summary>
    public IReadOnlyList<VcfFieldValue> FieldValues { get; }

    /// <summary>Gets a value indicating whether the FORMAT fields start with <c>GT</c> and carry a genotype.</summary>
    public bool HasGenotype => _hasGenotype;

    /// <summary>Gets the parsed genotype when the first FORMAT key is <c>GT</c> and the value is not missing; otherwise null.</summary>
    public Genotype? Genotype => _genotype;

    /// <summary>Returns the sample's FORMAT column payload.</summary>
    /// <returns>The colon-joined field values.</returns>
    public override string ToString() => string.Join(":", FieldValues);
}