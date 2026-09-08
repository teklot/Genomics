using System;
using Genomics;

namespace Genomics.IO.Fasta;

/// <summary>
/// One FASTA record: a header plus the raw sequence text that followed it. The
/// sequence is stored verbatim (case and any unambiguous symbols preserved); no
/// alphabet validation is applied, so protein, RNA, and ambiguity-containing
/// sequences flow through unchanged.
/// </summary>
public sealed record FastaRecord
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FastaRecord"/> record.
    /// </summary>
    /// <param name="header">The record header.</param>
    /// <param name="sequence">The sequence text; may be empty.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="header"/> or <paramref name="sequence"/> is null.</exception>
    public FastaRecord(FastaHeader header, string sequence)
    {
        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        Header = header;
        Sequence = sequence;
    }

    /// <summary>Gets the record header.</summary>
    public FastaHeader Header { get; }

    /// <summary>Gets the raw sequence text.</summary>
    public string Sequence { get; }

    /// <summary>
    /// Returns the record as FASTA text: the header line preceded by <c>&gt;</c>,
    /// then the sequence.
    /// </summary>
    /// <returns>The record rendered as FASTA text.</returns>
    public override string ToString() => $">{Header}\n{Sequence}";
}