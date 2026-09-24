using Genomics.IO.Fasta;

namespace Genomics.Console;

internal sealed class FastaScenario : Scenario
{
    public override string Name => "fasta";

    public override string Title => "Reading and writing FASTA";

    public override string Summary => "Streaming FASTA records, header parsing, and a lossless write/read round trip.";

    protected override async Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "await foreach (var record in FastaReader.OpenAsync(\"reference.fa\"))",
            "{",
            "    Console.WriteLine($\"{record.Header.Id} {record.Sequence.Length}\");",
            "}");

        var records = new List<FastaRecord>();
        await foreach (var record in FastaReader.OpenAsync(context.Data.ReferencePath, context.CancellationToken))
        {
            records.Add(record);
        }

        output.Detail($"reference.fa -> {records.Count} records: {string.Join(", ", records.Select(record => record.Header.Id))}");
        checks.Add(records.Count == 2, "reference.fa holds two records");
        checks.Add(records[0].Header.Id == context.Data.Chr1Name && records[0].Sequence == context.Data.Chr1Sequence, "the first record round-trips chr1");
        checks.Add(records[1].Sequence.Length == context.Data.Chr2Length, "the second record has the chr2 length");

        var roundTripPath = Path.Combine(context.Data.WorkDirectory, "roundtrip.fa");
        await using (var stream = File.Create(roundTripPath))
        {
            var record = new FastaRecord(new FastaHeader("chr1", "written by Genomics.Console"), context.Data.Chr1Sequence);
            await FastaWriter.WriteAsync(stream, record, 60, context.CancellationToken);
        }

        FastaRecord? reread = null;
        await foreach (var record in FastaReader.OpenAsync(roundTripPath, context.CancellationToken))
        {
            reread = record;
        }

        checks.Add(reread is not null && reread.Sequence == context.Data.Chr1Sequence, "a written FASTA file reads back identically");
    }
}
