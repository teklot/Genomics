using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;

namespace Genomics.Console;

internal sealed class BaiScenario : Scenario
{
    public override string Name => "bai";

    public override string Title => "Indexed region queries with BAI";

    public override string Summary => "Reading a .bai sidecar and fetching only the reads that overlap a region.";

    protected override async Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "var index = await BamIndexFile.ReadAsync(\"alignments.bam\");",
            "await foreach (var record in BamReader.ReadRegionAsync(stream, header, index, \"chr1\", 150, 250))",
            "{",
            "    Console.WriteLine(record.QName);",
            "}");

        checks.Add(File.Exists(context.Data.BaiPath), "a .bai sidecar was written next to the BAM");

        var header = await BamReader.OpenHeaderAsync(context.Data.BamPath, context.CancellationToken);
        var index = await BamIndexFile.ReadAsync(context.Data.BamPath, context.CancellationToken);
        checks.Add(index.References.Count == header.Sequences.Count, "the index has one entry per reference");

        var hits = new List<string>();
        await using (var stream = File.OpenRead(context.Data.BamPath))
        {
            await foreach (var record in BamReader.ReadRegionAsync(stream, header, index, context.Data.RegionReference, context.Data.RegionStart, context.Data.RegionEnd, context.CancellationToken))
            {
                hits.Add(record.QName);
            }
        }

        output.Detail($"{context.Data.RegionReference}:{context.Data.RegionStart}-{context.Data.RegionEnd} -> [{string.Join(", ", hits)}]");
        checks.Add(hits.Count == 1 && hits[0] == context.Data.ExpectedRegionRead, "the region query returns exactly the overlapping read");
        checks.Add(hits.Count < context.Data.AlignmentCount, "the query touches fewer records than the whole file");

        var empty = new List<string>();
        await using (var stream = File.OpenRead(context.Data.BamPath))
        {
            await foreach (var record in BamReader.ReadRegionAsync(stream, header, index, context.Data.Chr2Name, 400, 450, context.CancellationToken))
            {
                empty.Add(record.QName);
            }
        }

        checks.Add(empty.Count == 0, "a region with no coverage returns no records");
    }
}
