using System;
using Genomics.Sequences;
using Genomics.Sequencing;

namespace Genomics.IO.Fastq;

/// <summary>
/// Conversions from flat FASTQ records to the typed sequencing domain.
/// </summary>
public static class FastqRecordExtensions
{
    /// <summary>
    /// Converts a FASTQ record to a typed <see cref="Read"/>.
    /// </summary>
    /// <param name="record">The record to convert. The description is not represented on the typed read.</param>
    /// <param name="phredOffset">The Phred offset of the record's quality encoding, 33 by default (Sanger).</param>
    /// <returns>A typed read with the record's name, sequence, and decoded quality.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="record"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the sequence contains a base other than ACGT (for example an IUPAC ambiguity code such as 'N'), a quality character is out of range for the offset, or the lengths differ.</exception>
    public static Read ToRead(this FastqRecord record, int phredOffset = QualityScores.DefaultPhredOffset)
    {
        if (record is null)
        {
            throw new ArgumentNullException(nameof(record));
        }

        return new Read(record.Id, new DnaSequence(record.Sequence), new QualityScores(record.Quality, phredOffset));
    }

    /// <summary>
    /// Converts two FASTQ records into a structural <see cref="ReadPair"/>. No
    /// mate-id conventions are checked; the records are paired exactly as the
    /// caller supplies them.
    /// </summary>
    /// <param name="mate1">The first mate.</param>
    /// <param name="mate2">The second mate.</param>
    /// <param name="phredOffset">The Phred offset of both records' quality encoding, 33 by default (Sanger).</param>
    /// <returns>A pair holding the two converted reads.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="mate1"/> or <paramref name="mate2"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When a sequence contains a base other than ACGT, a quality character is out of range for the offset, or the lengths differ.</exception>
    public static ReadPair ToReadPair(this FastqRecord mate1, FastqRecord mate2, int phredOffset = QualityScores.DefaultPhredOffset)
    {
        if (mate1 is null)
        {
            throw new ArgumentNullException(nameof(mate1));
        }

        if (mate2 is null)
        {
            throw new ArgumentNullException(nameof(mate2));
        }

        return new ReadPair(new Read(mate1.Id, new DnaSequence(mate1.Sequence), new QualityScores(mate1.Quality, phredOffset)), new Read(mate2.Id, new DnaSequence(mate2.Sequence), new QualityScores(mate2.Quality, phredOffset)));
    }
}