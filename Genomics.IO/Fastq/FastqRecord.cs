using System;
using Genomics;

namespace Genomics.IO.Fastq;

/// <summary>
/// A single FASTQ record as it appears in a file: flat, uninterpreted id,
/// optional description, sequence, and quality strings. The sequence is kept
/// exactly as read — including IUPAC ambiguity codes such as 'N' — as opposed
/// to the typed <see cref="Genomics.Sequencing.Read"/>, which enforces strict
/// ACGT bases. Convert with <see cref="FastqRecordExtensions.ToRead"/>.
/// </summary>
public sealed record FastqRecord
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FastqRecord"/> record.
    /// </summary>
    /// <param name="id">The record id; must be non-empty.</param>
    /// <param name="description">The optional description. Defaults to an empty string.</param>
    /// <param name="sequence">The sequence characters, one per base.</param>
    /// <param name="quality">The quality characters, one per base. Must have the same length as <paramref name="sequence"/>.</param>
    /// <exception cref="ArgumentNullException">When any parameter is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> is whitespace, or <paramref name="sequence"/> and <paramref name="quality"/> lengths differ.</exception>
    public FastqRecord(string id, string description, string sequence, string quality)
    {
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        if (description is null)
        {
            throw new ArgumentNullException(nameof(description));
        }

        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        if (quality is null)
        {
            throw new ArgumentNullException(nameof(quality));
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("A FASTQ record id must be a non-empty string.", nameof(id));
        }

        if (sequence.Length != quality.Length)
        {
            throw new GenomicsValidationException("A FASTQ record must have a sequence and quality of equal length.", nameof(quality));
        }

        Id = id;
        Description = description;
        Sequence = sequence;
        Quality = quality;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FastqRecord"/> record without a description.
    /// </summary>
    /// <param name="id">The record id; must be non-empty.</param>
    /// <param name="sequence">The sequence characters, one per base.</param>
    /// <param name="quality">The quality characters, one per base. Must have the same length as <paramref name="sequence"/>.</param>
    /// <exception cref="ArgumentNullException">When any parameter is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> is whitespace, or <paramref name="sequence"/> and <paramref name="quality"/> lengths differ.</exception>
    public FastqRecord(string id, string sequence, string quality)
        : this(id, string.Empty, sequence, quality)
    {
    }

    /// <summary>Gets the record id.</summary>
    public string Id { get; }

    /// <summary>Gets the description, or an empty string when absent.</summary>
    public string Description { get; }

    /// <summary>Gets the sequence characters, one per base.</summary>
    public string Sequence { get; }

    /// <summary>Gets the quality characters, one per base.</summary>
    public string Quality { get; }

    /// <summary>Returns the record in FASTQ form.</summary>
    /// <returns>A four-line FASTQ record ending with a newline.</returns>
    public override string ToString() => $"@{Id}{(Description.Length == 0 ? string.Empty : $" {Description}")}\n{Sequence}\n+\n{Quality}\n";
}