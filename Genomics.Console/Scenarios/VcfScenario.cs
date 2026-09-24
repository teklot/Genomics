using Genomics.IO.Vcf;

namespace Genomics.Console;

internal sealed class VcfScenario : Scenario
{
    public override string Name => "vcf";

    public override string Title => "Inspecting variants in VCF";

    public override string Summary => "Typed headers, INFO, FORMAT, genotypes, and a write-back round trip.";

    protected override async Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "var header = await VcfReader.OpenHeaderAsync(\"variants.vcf\");",
            "await foreach (var record in VcfReader.OpenAsync(\"variants.vcf\"))",
            "{",
            "    Console.WriteLine($\"{record.Chromosome}:{record.Position.OneBased} {record.Reference}\");",
            "}");

        var header = await VcfReader.OpenHeaderAsync(context.Data.VariantsPath, context.CancellationToken);
        output.Detail($"fileformat {header.FileFormat}; samples: {string.Join(", ", header.SampleNames)}");
        checks.Add(header.SampleNames.Count == 2, "the header declares two samples");
        checks.Add(header.Contigs.Count == 1 && header.Contigs[0].Id == "chr1", "the header declares the chr1 contig");

        var records = new List<VcfRecord>();
        await foreach (var record in VcfReader.OpenAsync(context.Data.VariantsPath, context.CancellationToken))
        {
            records.Add(record);
        }

        checks.Add(records.Count == context.Data.VariantCount, $"variants.vcf holds {context.Data.VariantCount} records");

        var first = records[0];
        output.Detail($"{first.Chromosome}:{first.Position.OneBased} {first.Reference} -> {string.Join(",", first.Alternates.Select(allele => allele.Sequence))}");
        checks.Add(first.Position.OneBased == 100, "the first variant is at 1-based position 100");
        checks.Add(first.Reference.Sequence.Length == 1 && first.Alternates.Count == 1, "the first record is a single-base substitution");
        checks.Add(first.Genotypes.Count == 2 && first.Genotypes[0].HasGenotype, "per-sample genotypes are typed");

        var roundTrip = new MemoryStream();
        await VcfWriter.WriteAsync(roundTrip, header, records, context.CancellationToken);
        roundTrip.Position = 0;
        var reread = 0;
        await foreach (var _ in VcfReader.ReadAsync(roundTrip, context.CancellationToken))
        {
            reread++;
        }

        checks.Add(reread == records.Count, "header and records write back and re-read");
    }
}
