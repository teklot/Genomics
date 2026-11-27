using System.Collections.Concurrent;
using Genomics.Pipeline;
using Genomics.Pipeline.Stages;
using Genomics.Sequencing;

namespace Genomics.Console;

internal sealed class PipelineScenario : Scenario
{
    public override string Name => "pipeline";

    public override string Title => "Composing a streaming pipeline";

    public override string Summary => "Typed stages, bounded concurrency, progress, and FASTQ read/filter/write (v1.3).";

    protected override async Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        var output = context.Output;
        output.Code(
            "var pipeline = new Pipeline<string, Read>(new FastqSourceStage(), options)",
            "    .Then(new ReadQualityFilterStage(20))",
            "    .Then(new FastqSinkStage(\"kept.fastq\"))",
            "    .Then(new CountStage<Read>());",
            "await foreach (var count in pipeline.ExecuteAsync(paths, execution))",
            "{",
            "    Console.WriteLine(count);",
            "}");

        var options = new PipelineExecutionOptions(2);
        var progress = new PipelineProgressSink();
        var execution = new PipelineContext(options, context.CancellationToken, progress);
        var outputPath = Path.Combine(context.Data.WorkDirectory, "kept.fastq");
        var pipeline = new Pipeline<string, Read>(new FastqSourceStage(), options)
            .Then(new ReadQualityFilterStage(20))
            .Then(new FastqSinkStage(outputPath))
            .Then(new CountStage<Read>());

        var counts = new List<long>();
        await foreach (var count in pipeline.ExecuteAsync(
            PipelineInput.FromItems(new[] { context.Data.ReadsPath }, context.CancellationToken),
            execution,
            context.CancellationToken))
        {
            counts.Add(count);
        }

        var expected = context.Data.Reads.Count(read => read.Quality[0] - QualityScores.DefaultPhredOffset >= 20);
        output.Detail($"pipeline: {context.Data.Reads.Count} reads -> {expected} with mean Phred >= 20");
        checks.Add(options.MaxConcurrency == 2, "the pipeline is bounded to two records in flight");
        checks.Add(counts.Count == 1 && counts[0] == expected, "the terminal count stage reports the filtered reads");
        checks.Add(execution.Result is { Succeeded: true }, "the execution reports success");
        checks.Add(
            execution.Result!.ProcessedCount == context.Data.Reads.Count + expected * 2 + 1,
            "the result counts every stage output");
        checks.Add(progress.Items.Count == execution.Result.ProcessedCount, "every processed record reports progress");
        checks.Add(
            progress.Items.Any(item => item.StageName == nameof(FastqSourceStage)),
            "the source stage reports progress");
        checks.Add(
            progress.Items.Any(item => item.StageName == nameof(ReadQualityFilterStage)),
            "the filter stage reports progress");
        checks.Add(File.Exists(outputPath), "the sink wrote kept.fastq");

        var written = await File.ReadAllTextAsync(outputPath, context.CancellationToken);
        checks.Add(
            written.Split('\n').Count(line => line.StartsWith("@read", StringComparison.Ordinal)) == expected,
            "the sink wrote exactly the kept reads");
    }
}

internal sealed class PipelineProgressSink : IProgress<PipelineProgress>
{
    internal ConcurrentBag<PipelineProgress> Items { get; } = new();

    public void Report(PipelineProgress value) => Items.Add(value);
}
