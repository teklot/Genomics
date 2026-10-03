using System;
using System.Collections.Generic;
using System.Text;

namespace Genomics.Sequences;

/// <summary>The aligner that produced a <see cref="PairwiseAlignment"/>.</summary>
public enum PairwiseAlignmentStrategy
{
    /// <summary>Optimal global alignment (Needleman–Wunsch) covering both sequences end to end.</summary>
    Global,

    /// <summary>Optimal local alignment (Smith–Waterman) over the best-scoring segment pair.</summary>
    Local,

    /// <summary>Heuristic seeded local alignment: exact k-mer seeds followed by local extension.</summary>
    SeedAndExtend,
}

/// <summary>
/// The result of a pairwise alignment: the score, the coordinates of the
/// aligned segments, the aligned columns as operations, and the alignment
/// rendered as a CIGAR string and as two gapped strings. Instances are produced
/// by <see cref="PairwiseAligner"/> and are immutable.
/// </summary>
public sealed class PairwiseAlignment
{
    internal PairwiseAlignment(
        PairwiseAlignmentStrategy strategy,
        int score,
        int queryStart,
        int referenceStart,
        IReadOnlyList<AlignmentOperation> operations,
        DnaSequence query,
        DnaSequence reference)
    {
        if (query is null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        if (reference is null)
        {
            throw new ArgumentNullException(nameof(reference));
        }

        if (operations is null)
        {
            throw new ArgumentNullException(nameof(operations));
        }

        if (queryStart < 0 || queryStart > query.Length)
        {
            throw new GenomicsValidationException($"The query start must be inside [0, {query.Length}].", nameof(queryStart));
        }

        if (referenceStart < 0 || referenceStart > reference.Length)
        {
            throw new GenomicsValidationException($"The reference start must be inside [0, {reference.Length}].", nameof(referenceStart));
        }

        var queryConsumed = 0;
        var referenceConsumed = 0;
        var matches = 0;
        for (var i = 0; i < operations.Count; i++)
        {
            switch (operations[i])
            {
                case AlignmentOperation.Match:
                    queryConsumed++;
                    referenceConsumed++;
                    matches++;
                    break;
                case AlignmentOperation.Mismatch:
                    queryConsumed++;
                    referenceConsumed++;
                    break;
                case AlignmentOperation.Insertion:
                    queryConsumed++;
                    break;
                case AlignmentOperation.Deletion:
                    referenceConsumed++;
                    break;
                default:
                    throw new GenomicsValidationException($"Unknown alignment operation '{operations[i]}'.", nameof(operations));
            }
        }

        if (queryStart + queryConsumed > query.Length)
        {
            throw new GenomicsValidationException("The operations run past the end of the query.", nameof(operations));
        }

        if (referenceStart + referenceConsumed > reference.Length)
        {
            throw new GenomicsValidationException("The operations run past the end of the reference.", nameof(operations));
        }

        var cigar = new StringBuilder();
        var queryAligned = new StringBuilder(operations.Count);
        var referenceAligned = new StringBuilder(operations.Count);
        var queryIndex = queryStart;
        var referenceIndex = referenceStart;
        var runSymbol = '\0';
        var runLength = 0;
        for (var i = 0; i < operations.Count; i++)
        {
            var operation = operations[i];
            if (operation == AlignmentOperation.Deletion)
            {
                queryAligned.Append('-');
                referenceAligned.Append(reference[referenceIndex]);
                referenceIndex++;
            }
            else
            {
                queryAligned.Append(query[queryIndex]);
                queryIndex++;
                if (operation == AlignmentOperation.Insertion)
                {
                    referenceAligned.Append('-');
                }
                else
                {
                    referenceAligned.Append(reference[referenceIndex]);
                    referenceIndex++;
                }
            }

            var symbol = CigarSymbol(operation);
            if (symbol == runSymbol)
            {
                runLength++;
            }
            else
            {
                if (runLength > 0)
                {
                    cigar.Append(runLength).Append(runSymbol);
                }

                runSymbol = symbol;
                runLength = 1;
            }
        }

        if (runLength > 0)
        {
            cigar.Append(runLength).Append(runSymbol);
        }

        Strategy = strategy;
        Score = score;
        QueryStart = queryStart;
        ReferenceStart = referenceStart;
        QueryEnd = queryStart + queryConsumed;
        ReferenceEnd = referenceStart + referenceConsumed;
        Operations = operations;
        Cigar = cigar.ToString();
        QueryAligned = queryAligned.ToString();
        ReferenceAligned = referenceAligned.ToString();
        Identity = operations.Count == 0 ? 0d : matches / (double)operations.Count;
    }

    /// <summary>Gets the aligner that produced this result.</summary>
    public PairwiseAlignmentStrategy Strategy { get; }

    /// <summary>Gets the alignment score under the scheme the alignment was computed with.</summary>
    public int Score { get; }

    /// <summary>Gets the zero-based, inclusive offset of the aligned segment in the query.</summary>
    public int QueryStart { get; }

    /// <summary>Gets the zero-based, exclusive end of the aligned segment in the query.</summary>
    public int QueryEnd { get; }

    /// <summary>Gets the zero-based, inclusive offset of the aligned segment in the reference.</summary>
    public int ReferenceStart { get; }

    /// <summary>Gets the zero-based, exclusive end of the aligned segment in the reference.</summary>
    public int ReferenceEnd { get; }

    /// <summary>Gets the aligned columns in query order.</summary>
    public IReadOnlyList<AlignmentOperation> Operations { get; }

    /// <summary>Gets the alignment as a CIGAR string (<c>M</c>, <c>I</c>, <c>D</c>); empty for an empty alignment.</summary>
    public string Cigar { get; }

    /// <summary>Gets the query segment rendered with a <c>-</c> in every reference-only column.</summary>
    public string QueryAligned { get; }

    /// <summary>Gets the reference segment rendered with a <c>-</c> in every query-only column.</summary>
    public string ReferenceAligned { get; }

    /// <summary>Gets the fraction of aligned columns that are matches, in <c>[0, 1]</c>; an empty alignment is 0.</summary>
    public double Identity { get; }

    /// <summary>Gets a value indicating whether the alignment has no columns.</summary>
    public bool IsEmpty => Operations.Count == 0;

    private static char CigarSymbol(AlignmentOperation operation) => operation switch
    {
        AlignmentOperation.Match => 'M',
        AlignmentOperation.Mismatch => 'M',
        AlignmentOperation.Insertion => 'I',
        _ => 'D',
    };
}
