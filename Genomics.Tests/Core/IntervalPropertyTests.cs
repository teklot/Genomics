using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Genomics;
using Xunit;

public static class IntervalArbitraries
{
    internal const int MaxPosition = 20_000;
    internal const int MaxSpan = 500;
    private static readonly string[] ChromosomeNames = { "chr1", "chr2", "chr3" };

    public static Arbitrary<GenomeInterval> IntervalArbitrary()
    {
        var gen = Gen.SelectMany(
            Gen.Choose(1, MaxPosition),
            start => Gen.Select(
                Gen.Choose(1, MaxSpan),
                length => GenomeInterval.FromOneBasedInclusive(start, start + length - 1)));
        return Arb.From(gen);
    }

    public static Arbitrary<GenomeRegion> RegionArbitrary()
    {
        var gen = Gen.SelectMany(
            Gen.Elements(ChromosomeNames),
            name => Gen.SelectMany(
                Gen.Choose(1, MaxPosition),
                start => Gen.Select(
                    Gen.Choose(1, MaxSpan),
                    length => GenomeRegion.FromOneBasedInclusive(new Chromosome(name, 1_000_000L), start, start + length - 1))));
        return Arb.From(gen);
    }

    public static Arbitrary<GenomePosition> PositionArbitrary() =>
        Arb.From(Gen.Select(Gen.Choose(1, MaxPosition), GenomePosition.FromOneBased));
}

[Properties(Arbitrary = new[] { typeof(IntervalArbitraries) })]
public class IntervalAlgebraPropertyTests
{
    [Property]
    public void DistanceTo_IsSymmetric(GenomeInterval a, GenomeInterval b) =>
        Assert.Equal(a.DistanceTo(b), b.DistanceTo(a));

    [Property]
    public void Overlaps_IsEquivalentToNonNullIntersection(GenomeInterval a, GenomeInterval b) =>
        Assert.Equal(a.Overlaps(b), a.Intersect(b) is not null);

    [Property]
    public void Merge_ReturnsOnlyWhenOverlappingOrAdjacent(GenomeInterval a, GenomeInterval b) =>
        Assert.Equal(a.Overlaps(b) || a.DistanceTo(b) == 0, a.Merge(b) is not null);

    [Property]
    public void Intersect_CoversExactlySharedBases(GenomeInterval a, GenomeInterval b, GenomePosition position)
    {
        bool covered = a.Contains(position) && b.Contains(position);
        Assert.Equal(covered, a.Intersect(b)?.Contains(position) ?? false);
    }

    [Property]
    public void Subtract_PiecesCoverExactRemainder(GenomeInterval a, GenomeInterval b, GenomePosition position)
    {
        var subtraction = a.Subtract(b);
        Assert.InRange(subtraction.Count, 0, 2);

        bool covered = a.Contains(position) && !b.Contains(position);
        bool pieceCovers = false;
        foreach (var piece in subtraction.Pieces)
        {
            Assert.True(a.Contains(piece));
            Assert.False(piece.Overlaps(b));
            pieceCovers |= piece.Contains(position);
        }

        Assert.Equal(covered, pieceCovers);
    }

    [Property]
    public void IntervalSets_Union_IsPointwiseOr(GenomeInterval[] intervalsA, GenomeInterval[] intervalsB, GenomePosition position)
    {
        var left = new GenomicIntervalSet(intervalsA);
        var right = new GenomicIntervalSet(intervalsB);
        bool expected = left.Contains(position) || right.Contains(position);
        Assert.Equal(expected, left.Union(right).Contains(position));
    }

    [Property]
    public void IntervalSets_Intersect_IsPointwiseAnd(GenomeInterval[] intervalsA, GenomeInterval[] intervalsB, GenomePosition position)
    {
        var left = new GenomicIntervalSet(intervalsA);
        var right = new GenomicIntervalSet(intervalsB);
        bool expected = left.Contains(position) && right.Contains(position);
        Assert.Equal(expected, left.Intersect(right).Contains(position));
    }

    [Property]
    public void IntervalSets_Subtract_IsPointwiseDifference(GenomeInterval[] intervalsA, GenomeInterval[] intervalsB, GenomePosition position)
    {
        var left = new GenomicIntervalSet(intervalsA);
        var right = new GenomicIntervalSet(intervalsB);
        bool expected = left.Contains(position) && !right.Contains(position);
        Assert.Equal(expected, left.Subtract(right).Contains(position));
    }

    [Property]
    public void IntervalSets_Complement_IsPointwiseDifferenceWithinFrame(GenomeInterval[] intervals, GenomeInterval within, GenomePosition position)
    {
        var set = new GenomicIntervalSet(intervals);
        bool expected = within.Contains(position) && !set.Contains(position);
        Assert.Equal(expected, set.Complement(within).Contains(position));
    }

    [Property]
    public void RegionSets_Union_IsPointwiseOrOnSameChromosome(GenomeRegion[] regionsA, GenomeRegion[] regionsB, GenomePosition position)
    {
        var left = new GenomeRegionSet(regionsA);
        var right = new GenomeRegionSet(regionsB);
        var probe = ProbeRegion(position);
        Assert.Equal(left.Contains(probe) || right.Contains(probe), left.Union(right).Contains(probe));
    }

    [Property]
    public void RegionSets_Intersect_IsPointwiseAndOnSameChromosome(GenomeRegion[] regionsA, GenomeRegion[] regionsB, GenomePosition position)
    {
        var left = new GenomeRegionSet(regionsA);
        var right = new GenomeRegionSet(regionsB);
        var probe = ProbeRegion(position);
        Assert.Equal(left.Contains(probe) && right.Contains(probe), left.Intersect(right).Contains(probe));
    }

    [Property]
    public void RegionSets_Complement_IsPointwiseDifferenceWithinFrame(GenomeRegion[] regions, GenomeRegion within, GenomePosition position)
    {
        var set = new GenomeRegionSet(regions);
        var probe = new GenomeRegion(within.Chromosome, GenomeInterval.FromOneBasedInclusive(position.OneBased, position.OneBased));
        var locus = new Locus(within.Chromosome, position);
        bool expected = within.Contains(locus) && !set.Contains(probe);
        Assert.Equal(expected, set.Complement(within).Contains(probe));
    }

    [Property]
    public void IntervalTree_Overlaps_MatchBruteForce(GenomeInterval[] intervals, GenomeInterval query)
    {
        var tree = new IntervalTree<GenomeInterval>(intervals, interval => interval);
        var expected = intervals
            .Where(i => i.Overlaps(query))
            .OrderBy(i => i.OneBasedStart)
            .ThenBy(i => i.OneBasedEndInclusive)
            .ToArray();
        Assert.Equal(expected, tree.FindOverlaps(query));
    }

    [Property]
    public void IntervalTree_ContainedBy_MatchBruteForce(GenomeInterval[] intervals, GenomeInterval query)
    {
        var tree = new IntervalTree<GenomeInterval>(intervals, interval => interval);
        var expected = intervals
            .Where(i => query.Contains(i))
            .OrderBy(i => i.OneBasedStart)
            .ThenBy(i => i.OneBasedEndInclusive)
            .ToArray();
        Assert.Equal(expected, tree.FindContainedBy(query));
    }

    [Property]
    public void IntervalTree_Containing_MatchBruteForce(GenomeInterval[] intervals, GenomeInterval query)
    {
        var tree = new IntervalTree<GenomeInterval>(intervals, interval => interval);
        var expected = intervals
            .Where(i => i.Contains(query))
            .OrderBy(i => i.OneBasedStart)
            .ThenBy(i => i.OneBasedEndInclusive)
            .ToArray();
        Assert.Equal(expected, tree.FindContaining(query));
    }

    private static GenomeRegion ProbeRegion(GenomePosition position)
    {
        var chromosome = new Chromosome("chr1", 1_000_000L);
        return new GenomeRegion(chromosome, GenomeInterval.FromOneBasedInclusive(position.OneBased, position.OneBased));
    }
}