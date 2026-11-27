# Hands-on tour: `Genomics.Console`

`Genomics.Console` is a self-contained executable that walks through the whole
platform — coordinates, sequence algorithms, alignment, pipelines, and every
file format — using data it generates itself. Nothing to configure, nothing to download, no
external files to keep in sync with a future API: it is the fastest way to see
the packages work end to end, and it doubles as a regression harness for the
library.

It is a **sample application**, not a package. It is never packed or
published, and the library does not depend on it.

## Run it

```console
dotnet run --project Genomics.Console
```

With no arguments it prints a menu and waits for a scenario name. To run one
scenario directly:

```console
dotnet run --project Genomics.Console -- fastq
```

## Commands

| Command | What it demonstrates |
|---------|----------------------|
| `coordinates` | 1-based/0-based positions, intervals, regions, interval algebra |
| `algorithms` | GC content, Hamming/Levenshtein distance, packed k-mers, motif search |
| `align` | Global, local, and seeded alignment with affine gaps and CIGAR output |
| `pipeline` | Typed streaming stages with bounded concurrency, progress, and FASTQ filtering |
| `fasta` | Streaming FASTA records and a lossless write/read round trip |
| `fastq` | Strict FASTQ parsing, transparent gzip, typed `Read` and Phred qualities |
| `vcf` | Typed headers, INFO/FORMAT, per-sample genotypes, write-back |
| `sam` | Header, CIGAR, flags, tags, and the typed `Alignment` |
| `bam` | BGZF round trip through the same `SamRecord` model |
| `bai` | Building a `.bai` sidecar and answering a region query with it |
| `all` | Run every scenario in order |
| `verify` | Run every scenario and fail the process if any check fails |
| `list` | Print the scenario list |

## Options

| Option | Effect |
|--------|--------|
| `--data <dir>` | Generate the synthetic files in this directory instead of a temp directory, and keep them |
| `--seed <n>` | Seed the synthetic data generator (default `42`); the same seed reproduces the same files |
| `--keep` | Keep the temporary data directory after the run |
| `--quiet` | Print only scenario results, not the individual checks |
| `--no-explain` | Hide the explanatory notes and code samples |
| `-h`, `--help` | Show usage |

Exit codes: `0` on success, `1` when a `verify` or scenario check fails, `2`
for a usage error such as an unknown command.

## The data it writes

Every run builds a fresh, tiny reference in a temporary directory:

| File | Contents |
|------|----------|
| `reference.fa` | Two synthetic chromosomes, `chr1` (1000 bp) and `chr2` (500 bp) |
| `reads.fastq` | 24 reads of 40 bp with Phred qualities |
| `reads.fastq.gz` | The same reads, gzip-compressed, to exercise auto-detection |
| `kept.fastq` | The subset of reads written by the `pipeline` scenario's sink stage |
| `variants.vcf` | Four single-base substitutions on `chr1` with two samples |
| `alignments.sam` | Four coordinate-sorted alignments across `chr1` and `chr2` |
| `alignments.bam` | The SAM file re-encoded as BAM |
| `alignments.bam.bai` | The BAI index built from the BAM |

The data is generated with a seeded `Random`, so `--seed` makes a run
reproducible.

## The `verify` command

`verify` runs every scenario and asserts its checks, exiting non-zero on the
first failure. It is the console's own test harness and a quick smoke test
after a change:

```console
dotnet run --project Genomics.Console -- verify
```

Add `--quiet` to see only the per-scenario pass/fail summary.

## Adding a scenario

Scenarios live in `Genomics.Console/Scenarios/`. Derive from `Scenario`,
return a short `Name`, `Title`, and `Summary`, and implement `ExecuteAsync`,
adding assertions through `checks.Add(...)`:

```csharp
internal sealed class MyScenario : Scenario
{
    public override string Name => "my";

    public override string Title => "My scenario";

    public override string Summary => "One sentence shown under the heading.";

    protected override Task ExecuteAsync(DemoContext context, CheckList checks)
    {
        checks.Add(2 + 2 == 4, "arithmetic works");
        return Task.CompletedTask;
    }
}
```

Register it in `ScenarioRegistry.All`. `verify` picks it up automatically.

## Who should read the code

The scenarios are deliberately small and read top to bottom. If you are
learning the way this platform models genomic data, start with
`Scenarios/CoordinatesScenario.cs`, `Scenarios/AlgorithmsScenario.cs` and
`Scenarios/PipelineScenario.cs`, then follow the file-format scenarios in the
order above. Each one links the concept
to the API it uses, which mirrors the corresponding guide in
[`docs/guides/`](quick-start.md).
