using Genomics.IO.Fastq;
using Genomics.Sequences;
using Genomics.Sequencing;

namespace Genomics.Console;

internal sealed class FastqScenario : Scenario
{
    public override string Name => "fastq";

    public override string Title => "FASTQ reads and quality control";

    public override string Summary => "Strict streaming FASTQ, transparent gzip, and the typed Read with Phred qualities.";

    protected override async Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;

        output.Code(
            "await foreach (var record in FastqReader.OpenAsync(\"reads.fastq.gz\"))",
            "{",
            "    var read = record.ToRead();",
            "    Console.WriteLine($\"{read.Name} {read.Length} {read.Quality}\");",
            "}");

        var plain = new List<FastqRecord>();
        await foreach (var record in FastqReader.OpenAsync(context.Data.ReadsPath, context.CancellationToken))
        {
            plain.Add(record);
        }

        checks.Add(plain.Count == context.Data.Reads.Count, $"reads.fastq holds {context.Data.Reads.Count} records");
        checks.Add(plain[0].Id == context.Data.Reads[0].Name && plain[0].Sequence == context.Data.Reads[0].Sequence, "the first record round-trips its id and sequence");

        var compressed = new List<FastqRecord>();
        await foreach (var record in FastqReader.OpenAsync(context.Data.ReadsGzipPath, context.CancellationToken))
        {
            compressed.Add(record);
        }

        checks.Add(compressed.Count == plain.Count, "gzip input is detected and yields the same number of records");
        checks.Add(compressed[0].Sequence == plain[0].Sequence, "gzip and plain input agree on content");

        var read = plain[0].ToRead();
        var meanQuality = MeanQuality(read);
        output.Detail($"read {read.Name}: {read.Length} bases, mean Phred {meanQuality:F1}, GC {SequenceMetrics.GcContent(read.Sequence):P0}");
        checks.Add(read.Length == plain[0].Sequence.Length, "the typed Read has one quality score per base");
        checks.Add(meanQuality is >= 0 and <= 93, "mean Phred quality is within the valid range");
    }

    private static double MeanQuality(Read read)
    {
        if (read.Quality.Count == 0)
        {
            return 0d;
        }

        var total = 0;
        for (var i = 0; i < read.Quality.Count; i++)
        {
            total += read.Quality[i].Score;
        }

        return total / (double)read.Quality.Count;
    }
}
