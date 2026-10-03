using System;
using System.Collections.Generic;
using System.Text;
using FsCheck.Xunit;
using Genomics.Sequences;
using Xunit;

[Properties(Arbitrary = new[] { typeof(SequenceArbitraries) })]
public class PairwiseAlignerPropertyTests
{
    [Property]
    public void GlobalScore_NegatesLevenshteinUnderLinearScoring(DnaSequence a, DnaSequence b)
    {
        var linear = new PairwiseAlignmentOptions(matchScore: 0, mismatchPenalty: 1, gapOpenPenalty: 0, gapExtendPenalty: 1);

        Assert.Equal(
            -SequenceMetrics.LevenshteinDistance(a, b),
            PairwiseAligner.Global(a, b, linear).Score);
    }

    [Property]
    public void LocalScore_IsBoundedByTheShorterSequence(DnaSequence a, DnaSequence b)
    {
        var score = PairwiseAligner.Local(a, b).Score;

        Assert.InRange(score, 0, Math.Min(a.Length, b.Length));
    }

    [Property]
    public void GlobalScore_IsBoundedByTheSequences(DnaSequence a, DnaSequence b)
    {
        var score = PairwiseAligner.Global(a, b).Score;
        var lower = -7 * (a.Length + b.Length);
        var upper = Math.Min(a.Length, b.Length);

        Assert.InRange(score, lower, upper);
    }

    [Property]
    public void Identity_IsBoundedByOne(DnaSequence a, DnaSequence b)
    {
        Assert.InRange(PairwiseAligner.Global(a, b).Identity, 0.0, 1.0);
        Assert.InRange(PairwiseAligner.Local(a, b).Identity, 0.0, 1.0);
        Assert.InRange(PairwiseAligner.SeedAndExtend(a, b).Identity, 0.0, 1.0);
    }

    [Property]
    public void IdenticalSequencesAlignInFull(DnaSequence a)
    {
        Assert.Equal(a.Length, PairwiseAligner.Global(a, a).Score);
        Assert.Equal(a.Length, PairwiseAligner.Local(a, a).Score);
        Assert.Equal(a.Length, PairwiseAligner.SeedAndExtend(a, a).Score);
    }

    [Property]
    public void SeedAndExtend_NeverScoresAboveTheLocalAlignment(DnaSequence a, DnaSequence b)
    {
        Assert.True(PairwiseAligner.SeedAndExtend(a, b).Score <= PairwiseAligner.Local(a, b).Score);
    }

    [Property]
    public void LocalFindsPlantedSubstrings(DnaSequence reference)
    {
        var start = reference.Length / 4;
        var length = reference.Length / 2;
        var query = reference.Slice(start, length);

        Assert.Equal(length, PairwiseAligner.Local(query, reference).Score);
    }

    [Property]
    public void TracebackReplaysToTheReportedScore(DnaSequence a, DnaSequence b)
    {
        foreach (var alignment in Alignments(a, b))
        {
            Assert.Equal(alignment.Score, Replay(a, b, alignment));
        }
    }

    [Property]
    public void AlignedStringsMatchTheAlignedSegments(DnaSequence a, DnaSequence b)
    {
        foreach (var alignment in Alignments(a, b))
        {
            Assert.Equal(alignment.QueryAligned.Length, alignment.ReferenceAligned.Length);
            Assert.Equal(Segment(a, alignment.QueryStart, alignment.QueryEnd), alignment.QueryAligned.Replace("-", string.Empty));
            Assert.Equal(Segment(b, alignment.ReferenceStart, alignment.ReferenceEnd), alignment.ReferenceAligned.Replace("-", string.Empty));
        }
    }

    [Property]
    public void CigarDescribesTheOperations(DnaSequence a, DnaSequence b)
    {
        foreach (var alignment in Alignments(a, b))
        {
            Assert.Equal(ExpectedCigar(alignment), alignment.Cigar);
        }
    }

    private static IEnumerable<PairwiseAlignment> Alignments(DnaSequence a, DnaSequence b)
    {
        yield return PairwiseAligner.Global(a, b);
        yield return PairwiseAligner.Local(a, b);
        yield return PairwiseAligner.SeedAndExtend(a, b);
    }

    private static int Replay(DnaSequence query, DnaSequence reference, PairwiseAlignment alignment)
    {
        var options = PairwiseAlignmentOptions.Default;
        var gapOpen = options.GapOpenPenalty + options.GapExtendPenalty;
        var score = 0;
        var queryIndex = alignment.QueryStart;
        var referenceIndex = alignment.ReferenceStart;
        AlignmentOperation? previous = null;
        foreach (var operation in alignment.Operations)
        {
            switch (operation)
            {
                case AlignmentOperation.Match:
                    Assert.Equal(query[queryIndex], reference[referenceIndex]);
                    score += options.MatchScore;
                    queryIndex++;
                    referenceIndex++;
                    break;
                case AlignmentOperation.Mismatch:
                    Assert.NotEqual(query[queryIndex], reference[referenceIndex]);
                    score -= options.MismatchPenalty;
                    queryIndex++;
                    referenceIndex++;
                    break;
                case AlignmentOperation.Insertion:
                    score -= previous == AlignmentOperation.Insertion ? options.GapExtendPenalty : gapOpen;
                    queryIndex++;
                    break;
                default:
                    score -= previous == AlignmentOperation.Deletion ? options.GapExtendPenalty : gapOpen;
                    referenceIndex++;
                    break;
            }

            previous = operation;
        }

        Assert.Equal(alignment.QueryEnd, queryIndex);
        Assert.Equal(alignment.ReferenceEnd, referenceIndex);
        return score;
    }

    private static string Segment(DnaSequence sequence, int start, int end) =>
        sequence.ToString().Substring(start, end - start);

    private static string ExpectedCigar(PairwiseAlignment alignment)
    {
        var parts = new List<(char Symbol, int Count)>();
        foreach (var operation in alignment.Operations)
        {
            var symbol = operation switch
            {
                AlignmentOperation.Insertion => 'I',
                AlignmentOperation.Deletion => 'D',
                _ => 'M',
            };
            if (parts.Count > 0 && parts[parts.Count - 1].Symbol == symbol)
            {
                parts[parts.Count - 1] = (symbol, parts[parts.Count - 1].Count + 1);
            }
            else
            {
                parts.Add((symbol, 1));
            }
        }

        var cigar = new StringBuilder();
        foreach (var part in parts)
        {
            cigar.Append(part.Count).Append(part.Symbol);
        }

        return cigar.ToString();
    }
}
