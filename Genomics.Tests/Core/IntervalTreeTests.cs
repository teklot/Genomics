using Genomics;

public class IntervalTreeTests
{
    private static GenomeInterval I(int start, int end) => GenomeInterval.FromOneBasedInclusive(start, end);

    private static IntervalTree<string> SampledTree() =>
        new(new[]
        {
            new KeyValuePair<GenomeInterval, string>(I(1, 10), "A"),
            new KeyValuePair<GenomeInterval, string>(I(5, 15), "B"),
            new KeyValuePair<GenomeInterval, string>(I(12, 12), "C"),
            new KeyValuePair<GenomeInterval, string>(I(20, 30), "D"),
        });

    [Fact]
    public void Count_ReturnsEntryCount() => Assert.Equal(4, SampledTree().Count);

    [Fact]
    public void IsEmpty_TrueForEmptyTree()
    {
        var tree = new IntervalTree<string>(Array.Empty<KeyValuePair<GenomeInterval, string>>());
        Assert.True(tree.IsEmpty);
        Assert.Equal(0, tree.Count);
    }

    [Fact]
    public void FindOverlaps_MultipleMatches_OrderedByStart()
    {
        var tree = SampledTree();
        Assert.Equal(new[] { "A", "B", "C" }, tree.FindOverlaps(I(8, 12)));
    }

    [Fact]
    public void FindOverlaps_SingleMatch() => Assert.Equal(new[] { "A" }, SampledTree().FindOverlaps(I(2, 4)));

    [Fact]
    public void FindOverlaps_InGap_ReturnsNone() => Assert.Empty(SampledTree().FindOverlaps(I(16, 19)));

    [Fact]
    public void FindOverlaps_EdgeExclusiveBeyondRange_ReturnsNone() =>
        Assert.Empty(SampledTree().FindOverlaps(I(31, 40)));

    [Fact]
    public void FindOverlaps_Position_ReportsCoveringIntervals() =>
        Assert.Equal(new[] { "B", "C" }, SampledTree().FindOverlaps(GenomePosition.FromOneBased(12)));

    [Fact]
    public void FindContainedBy_ReturnsEntriesInsideQuery() => Assert.Equal(new[] { "C" }, SampledTree().FindContainedBy(I(3, 13)));

    [Fact]
    public void FindContainedBy_FullRange() => Assert.Equal(new[] { "A", "B", "C" }, SampledTree().FindContainedBy(I(1, 15)));

    [Fact]
    public void FindContaining_ReturnsEntriesSurroundingQuery() => Assert.Equal(new[] { "A", "B" }, SampledTree().FindContaining(I(6, 9)));

    [Fact]
    public void FindContaining_PointQuery_ReportsCoveringIntervals() => Assert.Equal(new[] { "B" }, SampledTree().FindContaining(I(11, 11)));

    [Fact]
    public void EmptyTree_AllQueriesReturnNone()
    {
        var tree = new IntervalTree<string>(Array.Empty<KeyValuePair<GenomeInterval, string>>());
        Assert.Empty(tree.FindOverlaps(I(1, 10)));
        Assert.Empty(tree.FindContainedBy(I(1, 10)));
        Assert.Empty(tree.FindContaining(I(1, 10)));
        Assert.Empty(tree.FindOverlaps(GenomePosition.FromOneBased(5)));
    }

    [Fact]
    public void DuplicateIntervals_PreserveInputOrder()
    {
        var tree = new IntervalTree<string>(new[]
        {
            new KeyValuePair<GenomeInterval, string>(I(1, 5), "first"),
            new KeyValuePair<GenomeInterval, string>(I(1, 5), "second"),
        });

        Assert.Equal(new[] { "first", "second" }, tree.FindOverlaps(I(1, 5)));
        Assert.Equal(new[] { "first", "second" }, tree.FindContainedBy(I(1, 5)));
        Assert.Equal(new[] { "first", "second" }, tree.FindContaining(I(1, 5)));
    }

    [Fact]
    public void ValueFactoryCtor_ProjectsIntervals()
    {
        var tree = new IntervalTree<GenomeInterval>(new[] { I(1, 5), I(8, 10) }, interval => interval);
        Assert.Equal(new[] { I(1, 5), I(8, 10) }, tree.FindOverlaps(I(2, 9)));
    }

    [Fact]
    public void Ctor_NullEntries_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new IntervalTree<string>(null!));

    [Fact]
    public void Ctor_NullIntervals_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new IntervalTree<string>(null!, _ => "x"));

    [Fact]
    public void Ctor_NullValueFactory_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new IntervalTree<string>(new[] { I(1, 5) }, null!));

    [Fact]
    public void Ctor_InvalidInterval_Throws()
    {
        GenomeInterval[] intervals = { I(1, 5), default };
        Assert.Throws<GenomicsValidationException>(() => new IntervalTree<string>(intervals, _ => "x"));
    }

    [Fact]
    public void FindOverlaps_InvalidQuery_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => SampledTree().FindOverlaps(default(GenomeInterval)));

    [Fact]
    public void FindContainedBy_InvalidQuery_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => SampledTree().FindContainedBy(default(GenomeInterval)));

    [Fact]
    public void FindContaining_InvalidQuery_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => SampledTree().FindContaining(default(GenomeInterval)));

    [Fact]
    public void FindOverlaps_InvalidPosition_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => SampledTree().FindOverlaps(default(GenomePosition)));
}