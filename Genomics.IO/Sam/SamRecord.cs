using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Genomics;
using Genomics.Sequencing;

namespace Genomics.IO.Sam;

/// <summary>
/// One alignment record of a SAM file: the eleven mandatory tab-separated
/// columns plus optional <c>TAG:TYPE:VALUE</c> fields. Missing values follow
/// the SAM conventions: RName/RNext/Sequence/Quality are <c>*</c> and Pos/
/// PNext are 0. The sequence is kept as raw text, mirroring the FASTQ reader:
/// ambiguity symbols such as <c>N</c> are preserved untouched, and converting
/// to a typed <see cref="Read"/> throws until an ambiguity-aware sequence mode
/// exists.
/// </summary>
public sealed class SamRecord : IEquatable<SamRecord>
{
    /// <summary>
    /// Initializes a new <see cref="SamRecord"/>.
    /// </summary>
    /// <param name="qName">The query name of the read.</param>
    /// <param name="flag">The alignment flag.</param>
    /// <param name="rName">The reference sequence name, or <c>*</c> when unavailable.</param>
    /// <param name="pos">The 1-based leftmost position, or 0 when unavailable.</param>
    /// <param name="mapQ">The mapping quality, 0 through 255; 255 means unavailable.</param>
    /// <param name="cigar">The CIGAR, or null for <c>*</c>.</param>
    /// <param name="rNext">The mate reference name: <c>*</c>, <c>=</c>, or a name.</param>
    /// <param name="pNext">The 1-based mate position, or 0 when unavailable.</param>
    /// <param name="tLen">The template length (insert size).</param>
    /// <param name="sequence">The raw sequence, or null for <c>*</c>.</param>
    /// <param name="quality">The Phred+33 quality string, or null for <c>*</c>.</param>
    /// <param name="tags">The optional fields, in file order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="qName"/>, <paramref name="rName"/>, <paramref name="rNext"/>, or <paramref name="tags"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When a field is structurally invalid or the sequence, quality, and CIGAR lengths disagree.</exception>
    public SamRecord(
        string qName,
        SamFlag flag,
        string rName,
        int pos,
        int mapQ,
        Cigar? cigar,
        string rNext,
        int pNext,
        int tLen,
        string? sequence,
        QualityScores? quality,
        IReadOnlyList<SamTag> tags)
    {
        if (qName is null)
        {
            throw new ArgumentNullException(nameof(qName));
        }

        if (rName is null)
        {
            throw new ArgumentNullException(nameof(rName));
        }

        if (rNext is null)
        {
            throw new ArgumentNullException(nameof(rNext));
        }

        if (tags is null)
        {
            throw new ArgumentNullException(nameof(tags));
        }

        ValidateName(qName, "QNAME", nameof(qName));

        if (pos < 0)
        {
            throw new GenomicsValidationException("A SAM POS must be non-negative (0 means unavailable).", nameof(pos));
        }

        if (mapQ < 0 || mapQ > 255)
        {
            throw new GenomicsValidationException("A SAM MAPQ must be in the range 0..255.", nameof(mapQ));
        }

        if (rName.Length != 0 && !IsValidReferenceName(rName))
        {
            throw new GenomicsValidationException($"A SAM RNAME may not contain whitespace or control characters: '{rName}'.", nameof(rName));
        }

        if (rNext.Length != 0 && !IsValidRNext(rNext))
        {
            throw new GenomicsValidationException($"A SAM RNEXT may only be '*', '=', or a name without whitespace: '{rNext}'.", nameof(rNext));
        }

        if (pNext < 0)
        {
            throw new GenomicsValidationException("A SAM PNEXT must be non-negative (0 means unavailable).", nameof(pNext));
        }

        if (quality is not null && sequence is not null && quality.Count != sequence.Length)
        {
            throw new GenomicsValidationException("A SAM record must have one quality score per base.", nameof(quality));
        }

        if (sequence is not null && cigar is not null && cigar.ReadLength != sequence.Length)
        {
            throw new GenomicsValidationException($"A SAM record CIGAR consumes {cigar.ReadLength} read bases but the sequence has {sequence.Length}.", nameof(cigar));
        }

        QName = qName;
        Flag = flag;
        RName = rName;
        Pos = pos;
        MapQ = mapQ;
        Cigar = cigar;
        RNext = rNext;
        PNext = pNext;
        TLen = tLen;
        Sequence = sequence;
        Quality = quality;
        Tags = tags;
    }

    /// <summary>Gets the query name of the read.</summary>
    public string QName { get; }

    /// <summary>Gets the alignment flag.</summary>
    public SamFlag Flag { get; }

    /// <summary>Gets the reference sequence name, or <c>*</c> when unavailable.</summary>
    public string RName { get; }

    /// <summary>Gets the 1-based leftmost position, or 0 when unavailable.</summary>
    public int Pos { get; }

    /// <summary>Gets the mapping quality, 0 through 255; 255 means unavailable.</summary>
    public int MapQ { get; }

    /// <summary>Gets the CIGAR, or null for <c>*</c>.</summary>
    public Cigar? Cigar { get; }

    /// <summary>Gets the mate reference name: <c>*</c>, <c>=</c>, or a name.</summary>
    public string RNext { get; }

    /// <summary>Gets the 1-based mate position, or 0 when unavailable.</summary>
    public int PNext { get; }

    /// <summary>Gets the template length (insert size).</summary>
    public int TLen { get; }

    /// <summary>Gets the raw sequence, or null for <c>*</c>. Ambiguity symbols are preserved.</summary>
    public string? Sequence { get; }

    /// <summary>Gets the Phred+33 quality scores, or null for <c>*</c>.</summary>
    public QualityScores? Quality { get; }

    /// <summary>Gets the optional fields, in file order.</summary>
    public IReadOnlyList<SamTag> Tags { get; }

    /// <summary>Gets a value indicating whether the read is mapped (the unmapped bit is not set).</summary>
    public bool IsMapped => !Flag.IsReadUnmapped();

    /// <summary>Gets a value indicating whether the read is on the reverse strand.</summary>
    public bool IsReverseStrand => Flag.IsReverseStrand();

    /// <summary>
    /// Gets the number of reference bases the alignment spans (from the CIGAR),
    /// or 0 when the CIGAR is absent.
    /// </summary>
    public int ReferenceLength => Cigar?.ReferenceLength ?? 0;

    /// <summary>
    /// Gets the 1-based inclusive coordinate of the rightmost aligned base,
    /// or null when no CIGAR and position are available.
    /// </summary>
    public int? AlignmentEnd
    {
        get
        {
            if (Cigar is null || Pos < 1 || RName == "*")
            {
                return null;
            }

            return Pos + ReferenceLength - 1;
        }
    }

    /// <summary>
    /// Gets the 1-based inclusive region covered by the alignment, or null
    /// when the record is unmapped or lacks a CIGAR.
    /// </summary>
    public GenomeInterval? Region
    {
        get
        {
            var end = AlignmentEnd;
            if (end is null)
            {
                return null;
            }

            return GenomeInterval.FromOneBasedInclusive(Pos, end.Value);
        }
    }

    /// <summary>
    /// Converts the record to a typed <see cref="Read"/>. Throws when the
    /// sequence or quality is missing, or when the sequence contains symbols
    /// other than A, C, G, or T.
    /// </summary>
    /// <returns>The typed read.</returns>
    /// <exception cref="InvalidOperationException">When the record has no sequence or quality.</exception>
    /// <exception cref="GenomicsValidationException">When the sequence is not strict ACGT.</exception>
    public Read ToRead()
    {
        if (Sequence is null || Quality is null)
        {
            throw new InvalidOperationException("A SAM record without sequence and quality cannot be converted to a read.");
        }

        return new Read(QName, Sequence, Quality.ToAscii());
    }

    /// <summary>
    /// Converts the record to a typed <see cref="Alignment"/> on the reference.
    /// </summary>
    /// <returns>The alignment.</returns>
    /// <exception cref="InvalidOperationException">When the record is unmapped, lacks a CIGAR, a position, a sequence, or a quality.</exception>
    /// <exception cref="GenomicsValidationException">When the sequence is not strict ACGT.</exception>
    public Alignment ToAlignment()
    {
        if (RName == "*" || !IsMapped || Cigar is null || Pos < 1)
        {
            throw new InvalidOperationException("An unmapped, position-less, or CIGAR-less SAM record cannot be converted to an alignment.");
        }

        var read = ToRead();
        return new Alignment(
            read.Name,
            RName,
            Region!.Value,
            Flag.IsReverseStrand() ? SamStrand.Reverse : SamStrand.Forward,
            Cigar,
            MapQ,
            Flag,
            read.Sequence,
            read.Quality);
    }

    /// <summary>Returns the record as a canonically formatted SAM row ending with a newline.</summary>
    /// <returns>The SAM row.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.Append(QName).Append('\t');
        sb.Append(((ushort)Flag).ToString(CultureInfo.InvariantCulture)).Append('\t');
        sb.Append(RName).Append('\t');
        sb.Append(Pos.ToString(CultureInfo.InvariantCulture)).Append('\t');
        sb.Append(MapQ.ToString(CultureInfo.InvariantCulture)).Append('\t');
        sb.Append(Cigar?.ToString() ?? "*").Append('\t');
        sb.Append(RNext).Append('\t');
        sb.Append(PNext.ToString(CultureInfo.InvariantCulture)).Append('\t');
        sb.Append(TLen.ToString(CultureInfo.InvariantCulture)).Append('\t');
        sb.Append(Sequence ?? "*").Append('\t');
        sb.Append(Quality?.ToAscii() ?? "*");
        foreach (var tag in Tags)
        {
            sb.Append('\t').Append(tag);
        }

        return sb.Append('\n').ToString();
    }

    /// <summary>Determines whether the two records are equal by content.</summary>
    /// <param name="other">The record to compare with.</param>
    /// <returns>True when both records share the same fields.</returns>
    public bool Equals(SamRecord? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return QName == other.QName
            && Flag == other.Flag
            && RName == other.RName
            && Pos == other.Pos
            && MapQ == other.MapQ
            && Cigar == other.Cigar
            && RNext == other.RNext
            && PNext == other.PNext
            && TLen == other.TLen
            && Sequence == other.Sequence
            && Quality == other.Quality
            && TagListsEqual(Tags, other.Tags);
    }

    /// <summary>Determines whether the object equals this record.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="SamRecord"/> with the same fields.</returns>
    public override bool Equals(object? obj) => Equals(obj as SamRecord);

    /// <summary>Returns a hash code derived from the record content.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + QName.GetHashCode();
            hash = (hash * 31) + (int)Flag;
            hash = (hash * 31) + RName.GetHashCode();
            hash = (hash * 31) + Pos;
            hash = (hash * 31) + MapQ;
            hash = (hash * 31) + (Cigar is null ? 0 : Cigar.GetHashCode());
            hash = (hash * 31) + RNext.GetHashCode();
            hash = (hash * 31) + PNext;
            hash = (hash * 31) + TLen;
            hash = (hash * 31) + (Sequence is null ? 0 : Sequence.GetHashCode());
            hash = (hash * 31) + (Quality is null ? 0 : Quality.GetHashCode());
            foreach (var tag in Tags)
            {
                hash = (hash * 31) + tag.GetHashCode();
            }

            return hash;
        }
    }

    private static bool TagListsEqual(IReadOnlyList<SamTag> a, IReadOnlyList<SamTag> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!a[i].Equals(b[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsValidReferenceName(string name)
    {
        foreach (var c in name)
        {
            if (char.IsWhiteSpace(c) || c < ' ')
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsValidRNext(string rNext) =>
        rNext is "*" or "=" || IsValidReferenceName(rNext);

    private static void ValidateName(string name, string label, string parameterName)
    {
        if (name.Length == 0)
        {
            throw new GenomicsValidationException($"A SAM {label} must not be empty.", parameterName);
        }

        foreach (var c in name)
        {
            if (char.IsWhiteSpace(c) || c < ' ')
            {
                throw new GenomicsValidationException($"A SAM {label} may not contain whitespace or control characters: '{name}'.", parameterName);
            }
        }
    }
}