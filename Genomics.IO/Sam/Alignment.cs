using System;
using Genomics;
using Genomics.Sequences;
using Genomics.Sequencing;

namespace Genomics.IO.Sam;

/// <summary>
/// The strand of a read relative to the reference.
/// </summary>
public enum SamStrand
{
    /// <summary>The read aligns to the forward strand.</summary>
    Forward,

    /// <summary>The read aligns to the reverse strand.</summary>
    Reverse,
}

/// <summary>
/// A typed alignment: a read placed on a reference sequence. Combines the read
/// content, the reference name, the 1-based inclusive region it covers, the
/// strand, the CIGAR, the mapping quality, and the flag. The region length is
/// required to equal the CIGAR's reference span.
/// </summary>
public sealed record Alignment
{
    /// <summary>
    /// Initializes a new <see cref="Alignment"/>.
    /// </summary>
    /// <param name="name">The query name of the read.</param>
    /// <param name="referenceName">The reference sequence name.</param>
    /// <param name="region">The 1-based inclusive region the alignment covers.</param>
    /// <param name="strand">The strand of the read.</param>
    /// <param name="cigar">The CIGAR describing the alignment.</param>
    /// <param name="mappingQuality">The mapping quality, 0 through 255.</param>
    /// <param name="flag">The alignment flag.</param>
    /// <param name="sequence">The typed DNA sequence of the read.</param>
    /// <param name="quality">The per-base quality scores.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="name"/>, <paramref name="referenceName"/>, <paramref name="cigar"/>, <paramref name="sequence"/>, or <paramref name="quality"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the region is invalid, the CIGAR reference span does not match the region length, or the sequence and quality lengths disagree.</exception>
    public Alignment(
        string name,
        string referenceName,
        GenomeInterval region,
        SamStrand strand,
        Cigar cigar,
        int mappingQuality,
        SamFlag flag,
        DnaSequence sequence,
        QualityScores quality)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (referenceName is null)
        {
            throw new ArgumentNullException(nameof(referenceName));
        }

        if (cigar is null)
        {
            throw new ArgumentNullException(nameof(cigar));
        }

        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        if (quality is null)
        {
            throw new ArgumentNullException(nameof(quality));
        }

        if (!region.IsValid)
        {
            throw new GenomicsValidationException("An alignment region must be a valid interval.", nameof(region));
        }

        if (cigar.ReferenceLength != region.Length)
        {
            throw new GenomicsValidationException($"The alignment CIGAR covers {cigar.ReferenceLength} reference bases but the region spans {region.Length}.", nameof(cigar));
        }

        if (mappingQuality < 0 || mappingQuality > 255)
        {
            throw new GenomicsValidationException("A SAM MAPQ must be in the range 0..255.", nameof(mappingQuality));
        }

        if (quality.Count != sequence.Length)
        {
            throw new GenomicsValidationException("An alignment must have one quality score per base.", nameof(quality));
        }

        Name = name;
        ReferenceName = referenceName;
        Region = region;
        Strand = strand;
        Cigar = cigar;
        MappingQuality = mappingQuality;
        Flag = flag;
        Sequence = sequence;
        Quality = quality;
    }

    /// <summary>Gets the query name of the read.</summary>
    public string Name { get; }

    /// <summary>Gets the reference sequence name.</summary>
    public string ReferenceName { get; }

    /// <summary>Gets the 1-based inclusive region the alignment covers.</summary>
    public GenomeInterval Region { get; }

    /// <summary>Gets the strand of the read.</summary>
    public SamStrand Strand { get; }

    /// <summary>Gets the CIGAR describing the alignment.</summary>
    public Cigar Cigar { get; }

    /// <summary>Gets the mapping quality, 0 through 255.</summary>
    public int MappingQuality { get; }

    /// <summary>Gets the alignment flag.</summary>
    public SamFlag Flag { get; }

    /// <summary>Gets the typed DNA sequence of the read.</summary>
    public DnaSequence Sequence { get; }

    /// <summary>Gets the per-base quality scores.</summary>
    public QualityScores Quality { get; }

    /// <summary>
    /// Returns the alignment as a SAM record, combining the strand into the
    /// flag and using the region start as the position.
    /// </summary>
    /// <returns>The corresponding <see cref="SamRecord"/>.</returns>
    public SamRecord ToSamRecord()
    {
        var flag = Strand == SamStrand.Reverse ? Flag | SamFlag.ReverseStrand : Flag & ~SamFlag.ReverseStrand;
        return new SamRecord(
            Name,
            flag,
            ReferenceName,
            Region.OneBasedStart,
            MappingQuality,
            Cigar,
            "*",
            0,
            0,
            Sequence.ToString(),
            Quality,
            Array.Empty<SamTag>());
    }
}