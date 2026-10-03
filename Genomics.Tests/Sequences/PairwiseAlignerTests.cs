using System;
using System.Linq;
using Genomics;
using Genomics.Sequences;
using Xunit;

public class PairwiseAlignerTests
{
    [Fact]
    public void Options_DefaultHasTheDocumentedScoring()
    {
        Assert.Equal(1, PairwiseAlignmentOptions.Default.MatchScore);
        Assert.Equal(1, PairwiseAlignmentOptions.Default.MismatchPenalty);
        Assert.Equal(5, PairwiseAlignmentOptions.Default.GapOpenPenalty);
        Assert.Equal(2, PairwiseAlignmentOptions.Default.GapExtendPenalty);
    }

    [Fact]
    public void Options_NegativeMatchThrows() =>
        Assert.Throws<GenomicsValidationException>(() => new PairwiseAlignmentOptions(-1, 1, 5, 2));

    [Fact]
    public void Options_NegativeMismatchThrows() =>
        Assert.Throws<GenomicsValidationException>(() => new PairwiseAlignmentOptions(1, -1, 5, 2));

    [Fact]
    public void Options_NegativeGapOpenThrows() =>
        Assert.Throws<GenomicsValidationException>(() => new PairwiseAlignmentOptions(1, 1, -1, 2));

    [Fact]
    public void Options_NegativeGapExtendThrows() =>
        Assert.Throws<GenomicsValidationException>(() => new PairwiseAlignmentOptions(1, 1, 5, -2));

    [Fact]
    public void Options_AllZeroThrows() =>
        Assert.Throws<GenomicsValidationException>(() => new PairwiseAlignmentOptions(0, 0, 0, 0));

    [Fact]
    public void Global_NullQueryThrows() =>
        Assert.Throws<ArgumentNullException>(() => PairwiseAligner.Global(null!, new DnaSequence("ACGT")));

    [Fact]
    public void Global_NullReferenceThrows() =>
        Assert.Throws<ArgumentNullException>(() => PairwiseAligner.Global(new DnaSequence("ACGT"), null!));

    [Fact]
    public void Local_NullQueryThrows() =>
        Assert.Throws<ArgumentNullException>(() => PairwiseAligner.Local(null!, new DnaSequence("ACGT")));

    [Fact]
    public void SeedAndExtend_NullReferenceThrows() =>
        Assert.Throws<ArgumentNullException>(() => PairwiseAligner.SeedAndExtend(new DnaSequence("ACGT"), null!));

    [Fact]
    public void Global_IdenticalSequencesAreOneMatchRun()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence("ACGT"), new DnaSequence("ACGT"));

        Assert.Equal(PairwiseAlignmentStrategy.Global, alignment.Strategy);
        Assert.Equal(4, alignment.Score);
        Assert.Equal("4M", alignment.Cigar);
        Assert.Equal(1.0, alignment.Identity);
        Assert.Equal(0, alignment.QueryStart);
        Assert.Equal(4, alignment.QueryEnd);
        Assert.Equal(0, alignment.ReferenceStart);
        Assert.Equal(4, alignment.ReferenceEnd);
    }

    [Fact]
    public void Global_SubstitutionIsCheaperThanAGap()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence("ACGT"), new DnaSequence("AGGT"));

        Assert.Equal(3 - 1, alignment.Score);
        Assert.Equal("4M", alignment.Cigar);
        Assert.Equal(0.75, alignment.Identity);
        Assert.Equal(1, Count(alignment, AlignmentOperation.Mismatch));
    }

    [Fact]
    public void Global_QuerySurplusIsOneAffineGap()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence("AAAA"), new DnaSequence("AA"));

        Assert.Equal(2 - (5 + (2 * 2)), alignment.Score);
        Assert.Equal(2, Count(alignment, AlignmentOperation.Match));
        Assert.Equal(2, Count(alignment, AlignmentOperation.Insertion));
        Assert.Equal(4, alignment.QueryEnd);
        Assert.Equal(2, alignment.ReferenceEnd);
    }

    [Fact]
    public void Global_ReferenceSurplusIsOneAffineGap()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence("AC"), new DnaSequence("ACG"));

        Assert.Equal(-5, alignment.Score);
        Assert.Equal("2M1D", alignment.Cigar);
        Assert.Equal(2, alignment.QueryEnd);
        Assert.Equal(3, alignment.ReferenceEnd);
    }

    [Fact]
    public void Global_SplitGapsAreChargedTwice()
    {
        var expensive = new PairwiseAlignmentOptions(matchScore: 1, mismatchPenalty: 1, gapOpenPenalty: 10, gapExtendPenalty: 1);
        var alignment = PairwiseAligner.Global(new DnaSequence("AAAA"), new DnaSequence("AA"), expensive);

        Assert.Equal(2 - (10 + (2 * 1)), alignment.Score);
        Assert.Equal(1, GapRuns(alignment));
    }

    [Fact]
    public void Global_SurplusOnBothEndsUsesTwoGaps()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence("TACGT"), new DnaSequence("ACG"));

        Assert.Equal(3 - (2 * 7), alignment.Score);
        Assert.Equal("1I3M1I", alignment.Cigar);
        Assert.Equal(0.6, alignment.Identity);
    }

    [Fact]
    public void Global_EmptyAgainstEmptyIsEmpty()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence(""), new DnaSequence(""));

        Assert.Equal(0, alignment.Score);
        Assert.True(alignment.IsEmpty);
        Assert.Equal(string.Empty, alignment.Cigar);
        Assert.Equal(0.0, alignment.Identity);
    }

    [Fact]
    public void Global_NonEmptyAgainstEmptyChargesOneGap()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence("ACG"), new DnaSequence(""));

        Assert.Equal(-(5 + (2 * 3)), alignment.Score);
        Assert.Equal("3I", alignment.Cigar);
        Assert.Equal(3, alignment.QueryEnd);
        Assert.Equal(0, alignment.ReferenceEnd);
    }

    [Fact]
    public void Global_EmptyQueryChargesOneGap()
    {
        var alignment = PairwiseAligner.Global(new DnaSequence(""), new DnaSequence("ACG"));

        Assert.Equal(-(5 + (2 * 3)), alignment.Score);
        Assert.Equal("3D", alignment.Cigar);
        Assert.Equal(0, alignment.QueryEnd);
        Assert.Equal(3, alignment.ReferenceEnd);
    }

    [Fact]
    public void Global_LinearScoringNegatesLevenshtein()
    {
        var linear = new PairwiseAlignmentOptions(matchScore: 0, mismatchPenalty: 1, gapOpenPenalty: 0, gapExtendPenalty: 1);
        var query = new DnaSequence("GATTACA");
        var reference = new DnaSequence("GCATGCT");

        Assert.Equal(
            -SequenceMetrics.LevenshteinDistance(query, reference),
            PairwiseAligner.Global(query, reference, linear).Score);
    }

    [Fact]
    public void Global_GuardRejectsAnOverwhelmingScoringScheme()
    {
        var overwhelming = new PairwiseAlignmentOptions(1, 1, int.MaxValue / 4, int.MaxValue / 4);

        Assert.Throws<GenomicsValidationException>(
            () => PairwiseAligner.Global(new DnaSequence("ACGTACGT"), new DnaSequence("ACGTACGT"), overwhelming));
    }

    [Fact]
    public void Global_GuardRejectsMatricesLargerThanOneTracebackBuffer()
    {
        var query = new DnaSequence(new string('A', 50_000));
        var reference = new DnaSequence(new string('A', 50_000));

        Assert.Throws<GenomicsValidationException>(() => PairwiseAligner.Global(query, reference));
    }

    [Fact]
    public void Local_ReturnsTheBestSegmentPair()
    {
        var alignment = PairwiseAligner.Local(new DnaSequence("AAAA"), new DnaSequence("TTAAAA"));

        Assert.Equal(PairwiseAlignmentStrategy.Local, alignment.Strategy);
        Assert.Equal(4, alignment.Score);
        Assert.Equal("4M", alignment.Cigar);
        Assert.Equal(0, alignment.QueryStart);
        Assert.Equal(4, alignment.QueryEnd);
        Assert.Equal(2, alignment.ReferenceStart);
        Assert.Equal(6, alignment.ReferenceEnd);
    }

    [Fact]
    public void Local_ExcludesFlankingColumns()
    {
        var alignment = PairwiseAligner.Local(new DnaSequence("TTTTACGTGGGG"), new DnaSequence("ACGT"));

        Assert.Equal(4, alignment.Score);
        Assert.Equal("4M", alignment.Cigar);
        Assert.Equal(4, alignment.QueryStart);
        Assert.Equal(8, alignment.QueryEnd);
        Assert.Equal(0, alignment.ReferenceStart);
        Assert.Equal(4, alignment.ReferenceEnd);
    }

    [Fact]
    public void Local_IsEmptyWhenNoColumnScoresAboveZero()
    {
        var alignment = PairwiseAligner.Local(new DnaSequence("AAAA"), new DnaSequence("TTTT"));

        Assert.Equal(0, alignment.Score);
        Assert.True(alignment.IsEmpty);
    }

    [Fact]
    public void Local_EmptyInputIsEmpty()
    {
        var alignment = PairwiseAligner.Local(new DnaSequence(""), new DnaSequence("ACGT"));

        Assert.True(alignment.IsEmpty);
        Assert.Equal(0, alignment.QueryStart);
        Assert.Equal(0, alignment.ReferenceStart);
    }

    [Fact]
    public void Local_WithADrawScoringSchemeIsEmpty()
    {
        var draw = new PairwiseAlignmentOptions(matchScore: 0, mismatchPenalty: 1, gapOpenPenalty: 0, gapExtendPenalty: 1);
        var alignment = PairwiseAligner.Local(new DnaSequence("ACGT"), new DnaSequence("ACGA"), draw);

        Assert.True(alignment.IsEmpty);
    }

    [Fact]
    public void Local_TextbookExampleScoresThirteen()
    {
        var textbook = new PairwiseAlignmentOptions(matchScore: 3, mismatchPenalty: 3, gapOpenPenalty: 0, gapExtendPenalty: 2);
        var query = new DnaSequence("TGTTACGG");
        var reference = new DnaSequence("GGTTGACTA");

        Assert.Equal(13, PairwiseAligner.Local(query, reference, textbook).Score);
    }

    [Fact]
    public void SeedAndExtend_FindsAnExactSubstring()
    {
        var reference = new DnaSequence(SampleSequence(240));
        var query = reference.Slice(100, 100);
        var expected = PairwiseAligner.Local(query, reference);

        var seeded = PairwiseAligner.SeedAndExtend(query, reference);

        Assert.Equal(PairwiseAlignmentStrategy.SeedAndExtend, seeded.Strategy);
        Assert.Equal(expected.Score, seeded.Score);
        Assert.Equal(100, seeded.Score);
        Assert.Equal(0, seeded.QueryStart);
        Assert.Equal(100, seeded.QueryEnd);
        Assert.Equal(100, seeded.ReferenceStart);
        Assert.Equal(200, seeded.ReferenceEnd);
    }

    [Fact]
    public void SeedAndExtend_ShortInputsFallBackToLocal()
    {
        var query = new DnaSequence("ACGTACGTACGT");
        var reference = new DnaSequence("ACGTACGTAAAA");

        var seeded = PairwiseAligner.SeedAndExtend(query, reference);

        Assert.Equal(PairwiseAlignmentStrategy.Local, seeded.Strategy);
        Assert.Equal(PairwiseAligner.Local(query, reference).Score, seeded.Score);
    }

    [Fact]
    public void SeedAndExtend_NoSeedsFallsBackToLocal()
    {
        var query = new DnaSequence(new string('A', 40));
        var reference = new DnaSequence(new string('T', 40));

        var seeded = PairwiseAligner.SeedAndExtend(query, reference);

        Assert.Equal(PairwiseAlignmentStrategy.Local, seeded.Strategy);
        Assert.True(seeded.IsEmpty);
    }

    [Fact]
    public void SeedAndExtend_NeverScoresAboveTheLocalAlignment()
    {
        var text = SampleSequence(240);
        var reference = new DnaSequence(text);
        var query = new DnaSequence(string.Concat(text.Substring(0, 120), new string('T', 10), text.Substring(130)));

        var seeded = PairwiseAligner.SeedAndExtend(query, reference);

        Assert.True(seeded.Score <= PairwiseAligner.Local(query, reference).Score);
        Assert.True(seeded.Score >= 100);
    }

    private static int Count(PairwiseAlignment alignment, AlignmentOperation operation) =>
        alignment.Operations.Count(op => op == operation);

    private static int GapRuns(PairwiseAlignment alignment)
    {
        var runs = 0;
        AlignmentOperation? previous = null;
        foreach (var operation in alignment.Operations)
        {
            if (operation is AlignmentOperation.Insertion or AlignmentOperation.Deletion
                && operation != previous)
            {
                runs++;
            }

            previous = operation;
        }

        return runs;
    }

    private static string SampleSequence(int length)
    {
        var bases = new char[length];
        var state = 20260930u;
        for (var i = 0; i < length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            bases[i] = "ACGT"[(int)(state & 3)];
        }

        return new string(bases);
    }
}
