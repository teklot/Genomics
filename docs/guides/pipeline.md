# Composable pipelines

`Genomics.Pipeline` is the v1.3 execution layer. It composes typed stages into
a linear streaming pipeline: FASTQ paths in, typed reads through a filter and a
writer, and a single count out. Stages reuse the existing `Genomics.IO`,
`Genomics.Sequencing` and `Genomics.Sequences` primitives; no parsing or
alignment logic is duplicated. The package targets `net10.0` only, so bounded
channels and async streams come from the BCL without backport packages.

## API

| Type | Role |
|------|------|
| `IPipelineStage<TInput, TOutput>` | Streams `IAsyncEnumerable<TInput>` to `IAsyncEnumerable<TOutput>` |
| `IPipeline`, `IPipeline<TInput, TOutput>` | Typed, linear stage composition |
| `Pipeline<TInput, TOutput>` | Concrete chain; `Then` appends a stage and returns a new typed pipeline |
| `PipelineContext` | Cancellation, progress sink, counters and terminal result |
| `PipelineExecutionOptions` | `MaxConcurrency`, the bound on records in flight between stages |
| `PipelineProgress`, `PipelineResult` | Per-record progress and the final outcome |
| `PipelineStageException` | Failure with the name of the stage that caused it |
| `PipelineInput.FromItems` | Source stream over in-memory items |

## A FASTQ pipeline

```csharp
using Genomics.Pipeline;
using Genomics.Pipeline.Stages;
using Genomics.Sequencing;

var options = new PipelineExecutionOptions(maxConcurrency: 4);
var progress = new Progress<PipelineProgress>(item =>
    Console.WriteLine($"{item.StageName}: {item.ProcessedCount}"));
using var cancellation = new CancellationTokenSource();
var execution = new PipelineContext(options, cancellation.Token, progress);

var pipeline = new Pipeline<string, Read>(new FastqSourceStage(), options)
    .Then(new ReadQualityFilterStage(20))
    .Then(new FastqSinkStage("kept.fastq"))
    .Then(new CountStage<Read>());

long kept = 0;
await foreach (var count in pipeline.ExecuteAsync(
    PipelineInput.FromItems(new[] { "reads.fastq" }, cancellation.Token),
    execution,
    cancellation.Token))
{
    kept = count;
}

Console.WriteLine($"{kept} reads kept; success: {execution.Result?.Succeeded}");
```

## Semantics

* Each stage consumes and yields lazily. A filter drops records; `CountStage<T>`
  emits exactly one value after its input ends.
* `MaxConcurrency` bounds the records buffered between stages. Channels use
  `BoundedChannelFullMode.Wait`, so a slow sink applies backpressure to the
  source instead of accumulating an unbounded queue.
* Cancellation from either the context or `ExecuteAsync` stops every stage.
  The result is populated only after the output stream has been drained.
* A stage failure surfaces as `PipelineStageException`: `StageName` identifies
  the stage and `InnerException` preserves the original error. The result then
  has `Succeeded == false` and `FailedCount == 1`.
* `PipelineProgress` is reported after each stage output. `Result.ProcessedCount`
  counts stage outputs, not just source records: 24 source reads, 20 kept reads
  and one final count give 24 + 20 + 20 + 1 = 65 processed records.

## Built-in stages

| Stage | Input → output | Behavior |
|-------|----------------|----------|
| `FastqSourceStage` | `string` → `Read` | Streams each FASTQ path through `FastqReader.OpenAsync` and `ToRead` |
| `ReadQualityFilterStage` | `Read` → `Read` | Keeps reads whose mean Phred score reaches the configured threshold |
| `FastqSinkStage` | `Read` → `Read` | Writes through `FastqWriter` and passes each read downstream |
| `CountStage<T>` | `T` → `long` | Emits one total after consuming its input |

## Performance

`Genomics.Benchmarks/PipelineBenchmark.cs` runs the full pipeline and a direct
`FastqReader` baseline over 1k, 10k and 100k generated 40 bp FASTQ records under
`[ShortRunJob]` and `[MemoryDiagnoser]`. `OperationsPerInvoke` is set to the
record count, so BenchmarkDotNet's Ops/s is records/s. Debug, unoptimized
measurements on the development machine:

| Case | Mean per record | Records/s | Allocated per record |
|------|----------------:|----------:|---------------------:|
| Pipeline, 1k | 3.43 µs | ~291k | 1.79 KB |
| Pipeline, 10k | 2.33 µs | ~429k | 1.54 KB |
| Pipeline, 100k | 2.42 µs | ~413k | 1.53 KB |
| Reader, 100k (baseline) | 0.96 µs | ~1.04M | 1.14 KB |

The fixture uses 96 bytes per record, so the 100k figures are roughly 40 MB/s
for the pipeline and 100 MB/s for the reader. The 1k case has a wide confidence
interval in Debug, so treat these as directional rather than release numbers;
the pipeline pays about 2.5× the reader's time and 35% more allocation for
composition, filtering, progress and counters.
