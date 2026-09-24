using Genomics.IO.Bam;
using Genomics.IO.Sam;

namespace Genomics.Console;

internal sealed class BamScenario : Scenario
{
    public override string Name => "bam";

    public override string Title => "Binary alignments in BAM";

    public override string Summary => "BGZF-compressed BAM read back through the same SamRecord model as SAM.";

    protected override async Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "await foreach (var record in BamReader.OpenAsync(\"alignments.bam\"))",
            "{",
            "    Console.WriteLine($\"{record.QName} {record.Cigar}\");",
            "}");

        var bamHeader = await BamReader.OpenHeaderAsync(context.Data.BamPath, context.CancellationToken);
        output.Detail($"BAM references: {string.Join(", ", bamHeader.Sequences.Select(sequence => $"{sequence.Name} ({sequence.Length})"))}");
        checks.Add(bamHeader.Sequences.Count == 2, "the BAM header carries the two references");

        var samHeader = await SamReader.OpenHeaderAsync(context.Data.SamPath, context.CancellationToken);
        checks.Add(bamHeader.Sequences.Select(sequence => sequence.Name).SequenceEqual(samHeader.Sequences.Select(sequence => sequence.Name)), "BAM and SAM agree on reference names");
        checks.Add(bamHeader.Sequences.Select(sequence => (long)sequence.Length).SequenceEqual(samHeader.Sequences.Select(sequence => sequence.Length)), "BAM and SAM agree on reference lengths");

        var samRecords = new List<SamRecord>();
        await foreach (var record in SamReader.OpenAsync(context.Data.SamPath, context.CancellationToken))
        {
            samRecords.Add(record);
        }

        var bamRecords = new List<SamRecord>();
        await foreach (var record in BamReader.OpenAsync(context.Data.BamPath, context.CancellationToken))
        {
            bamRecords.Add(record);
        }

        checks.Add(bamRecords.Count == context.Data.AlignmentCount, $"{context.Data.AlignmentCount} records round-trip through BAM");
        checks.Add(bamRecords.Count == samRecords.Count, "BAM and SAM hold the same number of records");
        checks.Add(bamRecords.SequenceEqual(samRecords), "every BAM record equals its SAM original");

        var first = bamRecords[0];
        output.Detail($"{first.QName} {first.RName}:{first.Pos} {first.Cigar} tags {string.Join(",", first.Tags.Select(tag => tag.Name))}");
        checks.Add(first.Tags.Any(tag => tag.Name == "NM"), "optional tags survive the binary round trip");
    }
}
