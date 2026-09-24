namespace Genomics.Console;

internal readonly record struct ReadSpec(string Name, string Sequence, string Quality);

internal sealed class DemoData
{
    public required string WorkDirectory { get; init; }

    public required string ReferencePath { get; init; }

    public required string ReadsPath { get; init; }

    public required string ReadsGzipPath { get; init; }

    public required string VariantsPath { get; init; }

    public required string SamPath { get; init; }

    public required string BamPath { get; init; }

    public required string BaiPath { get; init; }

    public required string Chr1Name { get; init; }

    public required string Chr2Name { get; init; }

    public required int Chr1Length { get; init; }

    public required int Chr2Length { get; init; }

    public required string Chr1Sequence { get; init; }

    public required string Chr2Sequence { get; init; }

    public required IReadOnlyList<ReadSpec> Reads { get; init; }

    public required int VariantCount { get; init; }

    public required int AlignmentCount { get; init; }

    public required string RegionReference { get; init; }

    public required int RegionStart { get; init; }

    public required int RegionEnd { get; init; }

    public required string ExpectedRegionRead { get; init; }
}
