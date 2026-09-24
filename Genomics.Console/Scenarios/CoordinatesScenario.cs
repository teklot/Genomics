namespace Genomics.Console;

internal sealed class CoordinatesScenario : Scenario
{
    public override string Name => "coordinates";

    public override string Title => "Coordinates, intervals, and regions";

    public override string Summary => "One coordinate frame (1-based inclusive), explicit conversion paths, and interval algebra.";

    protected override Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "var interval = GenomeInterval.FromOneBasedInclusive(10, 20);",
            "var region = GenomeRegion.FromOneBasedInclusive(chr1, 100, 200);",
            "var overlap = left.Intersect(right);");

        var position = GenomePosition.FromOneBased(10);
        output.Detail($"GenomePosition.FromOneBased(10)  -> 0-based {position.ZeroBased}, 1-based {position.OneBased}");
        checks.Add(position.ZeroBased == 9, "1-based 10 converts to 0-based 9");
        checks.Add(GenomePosition.FromZeroBased(9).OneBased == 10, "0-based 9 converts back to 1-based 10");

        var interval = GenomeInterval.FromOneBasedInclusive(10, 20);
        output.Detail($"GenomeInterval.FromOneBasedInclusive(10, 20)  -> {interval}, length {interval.Length}");
        checks.Add(interval.Length == 11, "inclusive 10-20 spans 11 bases");
        checks.Add(interval.ZeroBasedStart == 9 && interval.ZeroBasedEndExclusive == 20, "the zero-based view is [9, 20)");
        checks.Add(GenomeInterval.FromZeroBasedHalfOpen(9, 20) == interval, "both factories produce the same interval");

        var chromosome = new Chromosome(context.Data.Chr1Name, context.Data.Chr1Length);
        var region = GenomeRegion.FromOneBasedInclusive(chromosome, 100, 200);
        output.Detail($"GenomeRegion.FromOneBasedInclusive(chr1, 100, 200)  -> {region}");
        checks.Add(region.ToString() == "chr1:100-200", "a region renders as chr1:100-200");
        checks.Add(region.Contains(GenomePosition.FromOneBased(150)), "the region contains position 150");
        checks.Add(!region.Contains(GenomePosition.FromOneBased(201)), "the region excludes position 201");

        var left = GenomeInterval.FromOneBasedInclusive(100, 200);
        var right = GenomeInterval.FromOneBasedInclusive(150, 300);
        output.Detail($"Intersect(100-200, 150-300)  -> {left.Intersect(right)}");
        checks.Add(left.Intersect(right) == GenomeInterval.FromOneBasedInclusive(150, 200), "the overlap of 100-200 and 150-300 is 150-200");
        checks.Add(left.Overlaps(right), "shared bases report as overlapping");
        checks.Add(left.DistanceTo(GenomeInterval.FromOneBasedInclusive(210, 220)) == 9, "100-200 is 9 bases from 210-220");

        return Task.CompletedTask;
    }
}
