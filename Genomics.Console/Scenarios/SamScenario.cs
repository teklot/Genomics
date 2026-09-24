using Genomics.IO.Sam;

namespace Genomics.Console;

internal sealed class SamScenario : Scenario
{
    public override string Name => "sam";

    public override string Title => "Alignments in SAM";

    public override string Summary => "Header, CIGAR, flags, tags, and the typed Alignment model.";

    protected override async Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "var header = await SamReader.OpenHeaderAsync(\"alignments.sam\");",
            "await foreach (var record in SamReader.OpenAsync(\"alignments.sam\"))",
            "{",
            "    var alignment = record.ToAlignment();",
            "    Console.WriteLine($\"{record.QName} {alignment.Region}\");",
            "}");

        var header = await SamReader.OpenHeaderAsync(context.Data.SamPath, context.CancellationToken);
        output.Detail($"references: {string.Join(", ", header.Sequences.Select(sequence => $"{sequence.Name} ({sequence.Length})"))}");
        checks.Add(header.Sequences.Count == 2, "the SAM header declares two references");
        checks.Add(header.FindSequence("chr1")?.Length == context.Data.Chr1Length, "the chr1 length is recorded");

        var records = new List<SamRecord>();
        await foreach (var record in SamReader.OpenAsync(context.Data.SamPath, context.CancellationToken))
        {
            records.Add(record);
        }

        checks.Add(records.Count == context.Data.AlignmentCount, $"alignments.sam holds {context.Data.AlignmentCount} records");

        var mapped = records.First(record => record.IsMapped);
        var alignment = mapped.ToAlignment();
        output.Detail($"{mapped.QName} {mapped.RName}:{mapped.Pos} {mapped.Cigar} mapq {mapped.MapQ} tags {string.Join(",", mapped.Tags.Select(tag => tag.Name))}");
        checks.Add(alignment.Region.OneBasedStart == mapped.Pos, "the typed alignment starts at POS");
        checks.Add(alignment.Cigar.ReferenceLength == 40, "the 40M CIGAR consumes 40 reference bases");
        checks.Add(mapped.ToRead().Length == 40, "the record converts to a typed read");
        checks.Add(records.Any(record => record.IsReverseStrand), "reverse-strand flags are decoded");
    }
}
