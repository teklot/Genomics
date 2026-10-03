using System;
using System.Collections.Generic;

namespace Genomics.Sequences;

/// <summary>
/// Pairwise sequence alignment over DNA sequences: optimal global alignment
/// (Needleman–Wunsch), optimal local alignment (Smith–Waterman), and a seeded
/// heuristic, all with affine gap penalties and full traceback. Scoring comes
/// from <see cref="PairwiseAlignmentOptions"/>. The aligners depend only on the
/// sequence model, so CIGAR-style output is a string rather than a file-format
/// type (roadmap v1.2).
/// </summary>
public static class PairwiseAligner
{
    private const int NegativeInfinity = int.MinValue / 4;

    private const int StateMatch = 0;

    private const int StateInsertion = 1;

    private const int StateDeletion = 2;

    private const int PredInsertion = 1 << 2;

    private const int PredDeletion = 1 << 3;

    private const int StopMatch = 1 << 4;

    private const int StopInsertion = 1 << 5;

    private const int StopDeletion = 1 << 6;

    private const int SeedLength = 16;

    private const int SeedFlank = 64;

    private const int MinimumSeedLength = 32;

    /// <summary>
    /// Computes the optimal global alignment: the whole query aligned against
    /// the whole reference, end to end, gaps included.
    /// </summary>
    /// <param name="query">The query sequence.</param>
    /// <param name="reference">The reference sequence.</param>
    /// <param name="options">The scoring scheme; defaults to <see cref="PairwiseAlignmentOptions.Default"/>.</param>
    /// <returns>The alignment covering both sequences.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="query"/> or <paramref name="reference"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the sequences and the scoring scheme exceed the supported score or traceback size.</exception>
    public static PairwiseAlignment Global(
        DnaSequence query,
        DnaSequence reference,
        PairwiseAlignmentOptions? options = null)
    {
        var scheme = Validate(query, reference, options);
        return Align(query, reference, scheme, PairwiseAlignmentStrategy.Global);
    }

    /// <summary>
    /// Computes the optimal local alignment: the segment pair with the highest
    /// score under the given scheme.
    /// </summary>
    /// <param name="query">The query sequence.</param>
    /// <param name="reference">The reference sequence.</param>
    /// <param name="options">The scoring scheme; defaults to <see cref="PairwiseAlignmentOptions.Default"/>.</param>
    /// <returns>The best-scoring local alignment, possibly empty.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="query"/> or <paramref name="reference"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the sequences and the scoring scheme exceed the supported score or traceback size.</exception>
    public static PairwiseAlignment Local(
        DnaSequence query,
        DnaSequence reference,
        PairwiseAlignmentOptions? options = null)
    {
        var scheme = Validate(query, reference, options);
        return Align(query, reference, scheme, PairwiseAlignmentStrategy.Local);
    }

    /// <summary>
    /// Computes a seeded local alignment: exact query k-mers locate the most
    /// supported diagonal, and only the window around it is aligned locally.
    /// The heuristic never scores above <see cref="Local"/>, but it may return a
    /// lower score, and sequences too short to seed fall back to a full local
    /// alignment.
    /// </summary>
    /// <param name="query">The query sequence.</param>
    /// <param name="reference">The reference sequence.</param>
    /// <param name="options">The scoring scheme; defaults to <see cref="PairwiseAlignmentOptions.Default"/>.</param>
    /// <returns>The seeded local alignment, possibly empty.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="query"/> or <paramref name="reference"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the sequences and the scoring scheme exceed the supported score or traceback size.</exception>
    public static PairwiseAlignment SeedAndExtend(
        DnaSequence query,
        DnaSequence reference,
        PairwiseAlignmentOptions? options = null)
    {
        var scheme = Validate(query, reference, options);
        var queryLength = query.Length;
        var referenceLength = reference.Length;
        if (queryLength < MinimumSeedLength || referenceLength < MinimumSeedLength)
        {
            return Align(query, reference, scheme, PairwiseAlignmentStrategy.Local);
        }

        var seeds = new Dictionary<ulong, int>();
        var position = 0;
        foreach (var kmer in Kmer.Kmers(query, SeedLength))
        {
            if (!seeds.ContainsKey(kmer.Packed))
            {
                seeds.Add(kmer.Packed, position);
            }

            position++;
        }

        var diagonals = new Dictionary<int, SeedDiagonal>();
        position = 0;
        foreach (var kmer in Kmer.Kmers(reference, SeedLength))
        {
            int queryPosition;
            if (seeds.TryGetValue(kmer.Packed, out queryPosition))
            {
                var diagonal = queryPosition - position;
                SeedDiagonal? observed;
                if (diagonals.TryGetValue(diagonal, out observed))
                {
                    observed.Observe(queryPosition);
                }
                else
                {
                    diagonals.Add(diagonal, new SeedDiagonal(diagonal, queryPosition));
                }
            }

            position++;
        }

        if (diagonals.Count == 0)
        {
            return Align(query, reference, scheme, PairwiseAlignmentStrategy.Local);
        }

        SeedDiagonal? best = null;
        foreach (var diagonal in diagonals.Values)
        {
            if (best is null
                || diagonal.Count > best.Count
                || (diagonal.Count == best.Count && Math.Abs(diagonal.Offset) < Math.Abs(best.Offset)))
            {
                best = diagonal;
            }
        }

        if (best is null)
        {
            return Align(query, reference, scheme, PairwiseAlignmentStrategy.Local);
        }

        var windowQueryStart = Math.Max(0, best.FirstQuery - SeedFlank);
        var windowQueryEnd = Math.Min(queryLength, best.LastQuery + SeedLength + SeedFlank);
        var windowReferenceStart = Math.Max(0, windowQueryStart - best.Offset);
        var windowReferenceEnd = Math.Min(referenceLength, windowQueryEnd - best.Offset);
        if (windowQueryEnd <= windowQueryStart || windowReferenceEnd <= windowReferenceStart)
        {
            return Align(query, reference, scheme, PairwiseAlignmentStrategy.Local);
        }

        var window = Align(
            query.Slice(windowQueryStart, windowQueryEnd - windowQueryStart),
            reference.Slice(windowReferenceStart, windowReferenceEnd - windowReferenceStart),
            scheme,
            PairwiseAlignmentStrategy.Local);
        if (window.IsEmpty)
        {
            return Align(query, reference, scheme, PairwiseAlignmentStrategy.Local);
        }

        return new PairwiseAlignment(
            PairwiseAlignmentStrategy.SeedAndExtend,
            window.Score,
            windowQueryStart + window.QueryStart,
            windowReferenceStart + window.ReferenceStart,
            window.Operations,
            query,
            reference);
    }

    private static PairwiseAlignment Align(
        DnaSequence query,
        DnaSequence reference,
        PairwiseAlignmentOptions options,
        PairwiseAlignmentStrategy strategy)
    {
        var queryLength = query.Length;
        var referenceLength = reference.Length;
        var local = strategy != PairwiseAlignmentStrategy.Global;
        var cells = (long)(queryLength + 1) * (referenceLength + 1);
        if (cells > int.MaxValue)
        {
            throw new GenomicsValidationException(
                $"Aligning {queryLength} x {referenceLength} bases needs more than one traceback buffer.",
                "query");
        }

        var gapCost = (long)options.GapOpenPenalty + options.GapExtendPenalty;
        var worstScore = ((long)Math.Max(queryLength, referenceLength) + 1) * gapCost
            + ((long)Math.Min(queryLength, referenceLength) + 1) * Math.Max(options.MatchScore, options.MismatchPenalty);
        if (worstScore >= -NegativeInfinity)
        {
            throw new GenomicsValidationException(
                "The scoring scheme and sequence lengths exceed the supported score range.",
                "options");
        }

        var matchScore = options.MatchScore;
        var mismatchPenalty = options.MismatchPenalty;
        var gapOpenCost = options.GapOpenCost;
        var gapExtendCost = options.GapExtendPenalty;

        var stride = referenceLength + 1;
        var trace = new byte[(int)cells];
        var previousMatch = new int[stride];
        var previousInsertion = new int[stride];
        var previousDeletion = new int[stride];
        var currentMatch = new int[stride];
        var currentInsertion = new int[stride];
        var currentDeletion = new int[stride];

        if (!local)
        {
            previousMatch[0] = 0;
            previousInsertion[0] = NegativeInfinity;
            previousDeletion[0] = NegativeInfinity;
            for (var j = 1; j <= referenceLength; j++)
            {
                previousMatch[j] = NegativeInfinity;
                previousInsertion[j] = NegativeInfinity;
                previousDeletion[j] = -(gapOpenCost + (gapExtendCost * (j - 1)));
            }
        }

        var bestScore = 0;
        var bestQueryEnd = 0;
        var bestReferenceEnd = 0;
        var bestState = StateMatch;
        var querySpan = query.Span;
        var referenceSpan = reference.Span;

        for (var i = 1; i <= queryLength; i++)
        {
            if (local)
            {
                currentMatch[0] = 0;
                currentInsertion[0] = 0;
                currentDeletion[0] = 0;
            }
            else
            {
                currentMatch[0] = NegativeInfinity;
                currentInsertion[0] = -(gapOpenCost + (gapExtendCost * (i - 1)));
                currentDeletion[0] = NegativeInfinity;
            }

            var queryBase = querySpan[i - 1];
            var rowOffset = i * stride;
            for (var j = 1; j <= referenceLength; j++)
            {
                var substitution = queryBase == referenceSpan[j - 1] ? matchScore : -mismatchPenalty;

                var diagonalScore = previousMatch[j - 1];
                var diagonalState = StateMatch;
                if (previousInsertion[j - 1] > diagonalScore)
                {
                    diagonalScore = previousInsertion[j - 1];
                    diagonalState = StateInsertion;
                }

                if (previousDeletion[j - 1] > diagonalScore)
                {
                    diagonalScore = previousDeletion[j - 1];
                    diagonalState = StateDeletion;
                }

                var match = Add(diagonalScore, substitution);
                if (local && match < 0)
                {
                    match = 0;
                }

                var insertion = Add(previousMatch[j], -gapOpenCost);
                var insertionState = StateMatch;
                var extension = Add(previousInsertion[j], -gapExtendCost);
                if (extension > insertion)
                {
                    insertion = extension;
                    insertionState = StateInsertion;
                }

                if (local && insertion < 0)
                {
                    insertion = 0;
                }

                var deletion = Add(currentMatch[j - 1], -gapOpenCost);
                var deletionState = StateMatch;
                extension = Add(currentDeletion[j - 1], -gapExtendCost);
                if (extension > deletion)
                {
                    deletion = extension;
                    deletionState = StateDeletion;
                }

                if (local && deletion < 0)
                {
                    deletion = 0;
                }

                currentMatch[j] = match;
                currentInsertion[j] = insertion;
                currentDeletion[j] = deletion;

                var flags = diagonalState
                    | (insertionState == StateInsertion ? PredInsertion : 0)
                    | (deletionState == StateDeletion ? PredDeletion : 0);
                if (local)
                {
                    if (match == 0)
                    {
                        flags |= StopMatch;
                    }

                    if (insertion == 0)
                    {
                        flags |= StopInsertion;
                    }

                    if (deletion == 0)
                    {
                        flags |= StopDeletion;
                    }

                    if (match > bestScore)
                    {
                        bestScore = match;
                        bestQueryEnd = i;
                        bestReferenceEnd = j;
                        bestState = StateMatch;
                    }

                    if (insertion > bestScore)
                    {
                        bestScore = insertion;
                        bestQueryEnd = i;
                        bestReferenceEnd = j;
                        bestState = StateInsertion;
                    }

                    if (deletion > bestScore)
                    {
                        bestScore = deletion;
                        bestQueryEnd = i;
                        bestReferenceEnd = j;
                        bestState = StateDeletion;
                    }
                }

                trace[rowOffset + j] = (byte)flags;
            }

            (previousMatch, currentMatch) = (currentMatch, previousMatch);
            (previousInsertion, currentInsertion) = (currentInsertion, previousInsertion);
            (previousDeletion, currentDeletion) = (currentDeletion, previousDeletion);
        }

        int score;
        var queryEnd = queryLength;
        var referenceEnd = referenceLength;
        var state = StateMatch;
        if (local)
        {
            if (bestScore <= 0)
            {
                return new PairwiseAlignment(
                    strategy,
                    0,
                    0,
                    0,
                    Array.Empty<AlignmentOperation>(),
                    query,
                    reference);
            }

            score = bestScore;
            queryEnd = bestQueryEnd;
            referenceEnd = bestReferenceEnd;
            state = bestState;
        }
        else
        {
            score = previousMatch[referenceLength];
            if (previousInsertion[referenceLength] > score)
            {
                score = previousInsertion[referenceLength];
                state = StateInsertion;
            }

            if (previousDeletion[referenceLength] > score)
            {
                score = previousDeletion[referenceLength];
                state = StateDeletion;
            }
        }

        var operations = new List<AlignmentOperation>();
        var row = queryEnd;
        var column = referenceEnd;
        while (row > 0 && column > 0)
        {
            var flags = trace[(row * stride) + column];
            if (local)
            {
                if ((state == StateMatch && (flags & StopMatch) != 0)
                    || (state == StateInsertion && (flags & StopInsertion) != 0)
                    || (state == StateDeletion && (flags & StopDeletion) != 0))
                {
                    break;
                }
            }

            if (state == StateMatch)
            {
                operations.Add(querySpan[row - 1] == referenceSpan[column - 1]
                    ? AlignmentOperation.Match
                    : AlignmentOperation.Mismatch);
                state = flags & 0b11;
                row--;
                column--;
            }
            else if (state == StateInsertion)
            {
                operations.Add(AlignmentOperation.Insertion);
                state = (flags & PredInsertion) != 0 ? StateInsertion : StateMatch;
                row--;
            }
            else
            {
                operations.Add(AlignmentOperation.Deletion);
                state = (flags & PredDeletion) != 0 ? StateDeletion : StateMatch;
                column--;
            }
        }

        if (!local)
        {
            while (row > 0)
            {
                operations.Add(AlignmentOperation.Insertion);
                row--;
            }

            while (column > 0)
            {
                operations.Add(AlignmentOperation.Deletion);
                column--;
            }
        }

        operations.Reverse();

        return new PairwiseAlignment(
            strategy,
            score,
            local ? row : 0,
            local ? column : 0,
            operations,
            query,
            reference);
    }

    private static PairwiseAlignmentOptions Validate(
        DnaSequence query,
        DnaSequence reference,
        PairwiseAlignmentOptions? options)
    {
        if (query is null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        if (reference is null)
        {
            throw new ArgumentNullException(nameof(reference));
        }

        return options ?? PairwiseAlignmentOptions.Default;
    }

    private static int Add(int value, int delta) => value <= NegativeInfinity ? NegativeInfinity : value + delta;

    private sealed class SeedDiagonal
    {
        public SeedDiagonal(int offset, int queryPosition)
        {
            Offset = offset;
            FirstQuery = queryPosition;
            LastQuery = queryPosition;
            Count = 1;
        }

        public int Offset { get; }

        public int FirstQuery { get; private set; }

        public int LastQuery { get; private set; }

        public int Count { get; private set; }

        public void Observe(int queryPosition)
        {
            if (queryPosition < FirstQuery)
            {
                FirstQuery = queryPosition;
            }

            if (queryPosition > LastQuery)
            {
                LastQuery = queryPosition;
            }

            Count++;
        }
    }
}
