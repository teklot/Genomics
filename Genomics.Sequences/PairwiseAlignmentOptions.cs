using System;

namespace Genomics.Sequences;

/// <summary>
/// Scoring parameters for a pairwise alignment: a reward for every matching
/// column, a penalty for every mismatching column, and an affine penalty over
/// gaps, where a gap of length L costs <c>GapOpenPenalty + L * GapExtendPenalty</c>.
/// Instances are immutable and validated when they are constructed
/// (roadmap v1.2).
/// </summary>
public sealed record PairwiseAlignmentOptions
{
    /// <summary>
    /// Initializes a new scoring scheme.
    /// </summary>
    /// <param name="matchScore">The reward for a matching column.</param>
    /// <param name="mismatchPenalty">The penalty for a mismatching column.</param>
    /// <param name="gapOpenPenalty">The one-off penalty paid when a gap opens.</param>
    /// <param name="gapExtendPenalty">The penalty paid for every base inside a gap.</param>
    /// <exception cref="GenomicsValidationException">When a parameter is negative, or when every parameter is zero.</exception>
    public PairwiseAlignmentOptions(
        int matchScore = 1,
        int mismatchPenalty = 1,
        int gapOpenPenalty = 5,
        int gapExtendPenalty = 2)
    {
        if (matchScore < 0)
        {
            throw new GenomicsValidationException("The match score must be non-negative.", nameof(matchScore));
        }

        if (mismatchPenalty < 0)
        {
            throw new GenomicsValidationException("The mismatch penalty must be non-negative.", nameof(mismatchPenalty));
        }

        if (gapOpenPenalty < 0)
        {
            throw new GenomicsValidationException("The gap-open penalty must be non-negative.", nameof(gapOpenPenalty));
        }

        if (gapExtendPenalty < 0)
        {
            throw new GenomicsValidationException("The gap-extend penalty must be non-negative.", nameof(gapExtendPenalty));
        }

        if (matchScore == 0 && mismatchPenalty == 0 && gapOpenPenalty == 0 && gapExtendPenalty == 0)
        {
            throw new GenomicsValidationException("A scoring scheme must reward or penalize at least one column.", nameof(matchScore));
        }

        MatchScore = matchScore;
        MismatchPenalty = mismatchPenalty;
        GapOpenPenalty = gapOpenPenalty;
        GapExtendPenalty = gapExtendPenalty;
    }

    /// <summary>Gets the default scoring scheme: match 1, mismatch 1, gap open 5, gap extend 2.</summary>
    public static PairwiseAlignmentOptions Default { get; } = new PairwiseAlignmentOptions();

    /// <summary>Gets the reward awarded to a matching column.</summary>
    public int MatchScore { get; }

    /// <summary>Gets the penalty charged to a mismatching column.</summary>
    public int MismatchPenalty { get; }

    /// <summary>Gets the one-off penalty paid when a gap opens.</summary>
    public int GapOpenPenalty { get; }

    /// <summary>Gets the penalty paid for every base inside a gap.</summary>
    public int GapExtendPenalty { get; }

    /// <summary>Gets the cost of the first base of a gap: open plus one extension.</summary>
    internal int GapOpenCost => GapOpenPenalty + GapExtendPenalty;
}
