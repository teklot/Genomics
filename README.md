# Genomics — A Modern, High-Performance, Composable Genomics Foundation for .NET

[![CI](https://github.com/teklot/Genomics/actions/workflows/ci.yml/badge.svg)](https://github.com/teklot/Genomics/actions/workflows/ci.yml)
[![NuGet Version](https://img.shields.io/nuget/v/Genomics.Core)](https://www.nuget.org/packages/Genomics.Core)
[![.NET](https://img.shields.io/badge/.NET-netstandard2.0%20%7C%20net10.0-blue)](https://dotnet.microsoft.com/)
[![License: Apache-2.0](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE) [![Course: MIT](https://img.shields.io/badge/Course-MIT-yellow.svg)](Course/LICENSE)

> **This repository serves two purposes:** the original **[Genomics for Software Engineers](Course/README.md)** course in [`Course/`](Course/), and the Genomics .NET platform it grew into. **Course returners → [start here](Course/README.md).**

Genomics is a .NET-native platform for genomic data processing: a strongly typed domain model, streaming parsers for the major sequencing file formats, sequence operations, indexing, algorithms, and composable pipelines: explicit interop with the established bioinformatics ecosystem (samtools, bcftools, minimap2, BWA, GATK) instead of reinventing it.

For .NET engineers, genomic data should feel like a first-class domain, not something you must always hand off to Python, Java, or C++ pipelines. That is what this platform is for.

## The Course — the Original Content of This Repo

If you came here for the **[Genomics for Software Engineers](Course/README.md)** curriculum, it lives on in **[`Course/`](Course/)**: the 12-week, hands-on crash course that teaches minimum-viable biology and maximum practical bioinformatics through software analogies, with a printable single-document version (`genomics.docx`).

The course is more than documentation: it is the **learning foundation of this platform**. Every concept taught there (coordinates, sequences, file formats, reads, alignments, variants) is being turned into a typed, tested, benchmarked primitive in the codebase. Learn the field in [`Course/`](Course/), then follow how it becomes code here.

## The Story

This repository grew out of a software engineer's ramp-up: joining a genomics project, finding no material between "PhD-level biology" and "tool docs for people who already know the field," and building a self-study curriculum from first principles: DNA as a data structure, the sequencer as a physical-to-digital converter, alignment as string matching, FASTA and VCF as data contracts.

## Repository Layout

| Path | Purpose |
|------|---------|
| [`Course/`](Course/README.md) | The *Genomics for Software Engineers* curriculum + printable `genomics.docx` |
| [`docs/guides/`](docs/guides/) | Step-by-step guides: [quick start](docs/guides/quick-start.md), then each file format ([FASTQ](docs/guides/fastq.md), [SAM](docs/guides/sam.md), [BAM](docs/guides/bam.md), [BAM indexes](docs/guides/bam-index.md), [VCF](docs/guides/vcf.md)) and the [sequence algorithms](docs/guides/sequence-algorithms.md), [pairwise alignment](docs/guides/pairwise-alignment.md), and [composable pipelines](docs/guides/pipeline.md) |
| `Genomics.Core/` | Domain foundation: 0-based/1-based genomic coordinates, chromosomes and contigs, loci and regions with interval algebra (distance, intersect, merge, subtract), normalized interval/region sets (union, intersect, subtract, complement) and a settled `IntervalTree` overlap index — with validation and the shared `GenomicsException` family every package builds on |
| `Genomics.Sequences/` | Typed molecular sequences over a compact `Nucleotide` primitive: `DnaSequence`, `RnaSequence`, `ProteinSequence` with strict alphabet validation, reverse complement, transcription, translation via the standard genetic code, content-based equality, and pairwise alignment (global, local, and seeded, with affine gaps and CIGAR output) |
| `Genomics.Sequencing/` | The sequencing domain: typed `Read` objects over `DnaSequence` + Phred `QualityScores`, and `ReadPair` groupings: the model FASTQ files load into |
| `Genomics.IO/` | Streaming, async, cancellable file-format readers and writers: FASTA, FASTQ (plain or gzip, auto-detected), VCF (headers, typed INFO/FORMAT, genotypes, gzip input), SAM (typed CIGAR/flags/tags, `Alignment`, gzip input), and BAM (BGZF block I/O, the binary header and record codecs, SAM⇄BAM round trips, BAI index build/`.bai` sidecar I/O, virtual-offset random access, and indexed region queries) |
| `Genomics.Pipeline/` | Typed streaming pipeline stages over `IAsyncEnumerable<T>` (`net10.0` only): linear composition, cancellation, bounded concurrency, backpressure, progress and result counters, with minimal FASTQ stages |
| `Genomics.Console/` | A self-contained hands-on tour of the whole platform: [run the tour](docs/guides/genomics-console.md) |
| `Genomics.Tests/` | Unit tests: one project, folders per namespace (`Core/`, `Sequences/`, `IO/`, …) |
| `Genomics.Benchmarks/` | BenchmarkDotNet suites: throughput, allocations, and scaling curves for each foundation layer as features ship |

## Hands-on tour

Want to see the platform work end to end without writing any code? The
`Genomics.Console` app walks through coordinates, sequence algorithms,
alignment, pipelines, and every supported file format using synthetic data it
generates itself:

```console
dotnet run --project Genomics.Console
```

It is a sample application (never packed or published), and `verify` runs
every scenario as a self-test. See
[the tour guide](docs/guides/genomics-console.md) for commands and options.

## License

The platform — all code, tests, benchmarks, and project documentation — is licensed under **[Apache-2.0](LICENSE)**. The course materials in [`Course/`](Course/) are licensed under **[MIT](Course/LICENSE)**.