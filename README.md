# Genomics — A Modern, High-Performance, Composable Genomics Foundation for .NET

[![CI](https://github.com/teklot/Genomics/actions/workflows/ci.yml/badge.svg)](https://github.com/teklot/Genomics/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-netstandard2.0%20%7C%20net10.0-blue)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/License-MIT-blue)](LICENSE)

Genomics is a .NET-native platform for genomic data processing: a strongly typed domain model, streaming parsers for the major sequencing file formats, sequence operations, indexing, algorithms, and composable pipelines — with explicit interop with the established bioinformatics ecosystem (samtools, bcftools, minimap2, BWA, GATK) instead of reinventing it.

For .NET engineers, genomic data should feel like a first-class domain — not something you must always hand off to Python, Java, or C++ pipelines. That is what this platform is for.

---

## For Engineers Learning Genomics: Start with the Course

If you came here for the **[Genomics for Software Engineers](Course/README.md)** curriculum, it lives on in **[`Course/`](Course/)** — the 12-week, hands-on crash course that teaches minimum-viable biology and maximum practical bioinformatics through software analogies, with a printable single-document version (`genomics.docx`).

The course is more than documentation: it is the **learning foundation of this platform**. Every concept taught there — coordinates, sequences, file formats, reads, alignments, variants — is being turned into a typed, tested, benchmarked primitive in the codebase. Learn the field in [`Course/`](Course/), then follow how it becomes code here.

## The Story

This repository grew out of a software engineer's ramp-up: joining a genomics project, finding no material between "PhD-level biology" and "tool docs for people who already know the field," and building a self-study curriculum from first principles — DNA as a data structure, the sequencer as a physical-to-digital converter, alignment as string matching, FASTA and VCF as data contracts.

## Repository Layout

| Path | Purpose |
|------|---------|
| [`Course/`](Course/README.md) | The *Genomics for Software Engineers* curriculum + printable `genomics.docx` |
| `Genomics.Core/` | Strongly typed domain primitives — genomic coordinates, loci, regions, sequences, variants (netstandard2.0 + net10.0) |
| `Genomics.Sequences/` | First-class DNA, RNA, and protein sequences — transcription, translation, reverse complement (netstandard2.0 + net10.0) |
| `Genomics.Tests/` | Unit tests — one project, folders per namespace (`Core/`, `Sequences/`, …) |
| `Genomics.Benchmarks/` | BenchmarkDotNet suites (landing as features ship) |