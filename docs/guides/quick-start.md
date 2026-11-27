# Quick start

One page from "nothing" to typed genomic data. Each step links to the
in-depth guide that covers it.

## 1. Reference the packages

The platform is five packages; all format readers live in `Genomics.IO`.

| Package | Contents |
|---------|----------|
| `Genomics.Core` | Coordinates, chromosomes, contigs, intervals, `IntervalTree`, the shared `GenomicsException` |
| `Genomics.Sequences` | `DnaSequence`, `RnaSequence`, `ProteinSequence`, reverse complement, transcription, translation, the sequence algorithms, and pairwise alignment |
| `Genomics.Sequencing` | The in-memory read model: `Read`, `ReadPair`, Phred `QualityScores` |
| `Genomics.IO` | FASTA, FASTQ, VCF, SAM, BAM readers/writers and BAI indexing |
| `Genomics.Pipeline` | Typed streaming stages, bounded concurrency, cancellation, progress, and minimal FASTQ stages |

```xml
<PackageReference Include="Genomics.IO" Version="1.3.0" />
```

`Genomics.IO` pulls in the other data packages, so for file work that single
reference is enough. Add `Genomics.Pipeline` separately when composing stages.

## 2. Coordinates are 0-based and 1-based at once

Positions and regions come from `Genomics.Core` and convert freely:

```csharp
using Genomics;

var p = GenomePosition.FromOneBased(12_345);   // 1-based on the file
Console.WriteLine(p.ZeroBased);                // 12_344 for your data model

var interval = GenomeInterval.FromOneBasedInclusive(10_000, 12_345);
Console.WriteLine(interval.Length);            // 2_346, inclusive span
```

Mapped alignment records carry their span as a `GenomeInterval` — see
[Working with SAM](sam.md), where `Alignment.Region` uses exactly these
coordinates.

## 3. Read sequence data as typed reads

FASTQ input streams one record at a time; convert to the typed read model on
demand:

```csharp
using System;
using System.Threading.Tasks;
using Genomics.IO.Fastq;

await foreach (var record in FastqReader.OpenAsync("reads.fastq"))
{
    var read = record.ToRead();               // Read: name + DnaSequence + QualityScores
    Console.WriteLine($"{read.Name}  {read.Sequence.Length}");
}
```

Gzip is auto-detected, so `.fastq.gz` needs nothing extra. See
[Streaming FASTQ](fastq.md) for the full picture (writing, `ToReadPair`,
Phred offsets, lossless round trips).

## 4. Read variants

```csharp
using System;
using System.Threading.Tasks;
using Genomics.IO.Vcf;

var header = await VcfReader.OpenHeaderAsync("variants.vcf");

await foreach (var record in VcfReader.OpenAsync("variants.vcf"))
{
    Console.WriteLine($"{record.Chromosome}:{record.Position.OneBased}  "
        + $"{record.Reference}->{string.Join(",", record.Alternates)}");
}
```

Typed INFO/FORMAT values and per-sample genotypes are in
[Working with VCF](vcf.md).

## 5. Read alignments — SAM and BAM are one record model

Both readers yield the same `SamRecord`, so switching between the text and
binary forms is a drop-in change:

```csharp
using System;
using System.Threading.Tasks;
using Genomics.IO.Bam;    // or Genomics.IO.Sam

await foreach (var record in BamReader.OpenAsync("alignments.bam"))
{
    var alignment = record.ToAlignment();     // mapped shape, non-nullable Region
    Console.WriteLine($"{record.QName}  {alignment.Region}");
}
```

SAM covers the text columns, CIGAR ops, flags, and writing;
BAM covers BGZF, binary round trips, and the same record model. See
[Working with SAM](sam.md) and [Working with BAM](bam.md).

## 6. Region queries need an index

BAM random access by region requires a BAI index: build it once, query many
times:

```csharp
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;

var header = await BamReader.OpenHeaderAsync("alignments.bam");
var index = await BamIndexBuilder.BuildAsync("alignments.bam", header); // or BamIndexFile.ReadAsync for an existing .bai

using var stream = File.OpenRead("alignments.bam");
await foreach (var record in BamReader.ReadRegionAsync(stream, header, index, "chr1", 10_000, 20_000))
{
    Console.WriteLine($"{record.QName}  pos {record.Pos}");
}
```

Coordinates are 1-based inclusive. See [Building an index](bam-index.md) for
`.bai` sidecars and behavior notes.

## 7. Where to go next

| Format | Guide |
|--------|-------|
| FASTQ | [Streaming FASTQ](fastq.md) — strict four-line parsing, typed reads, writing |
| SAM | [Working with SAM](sam.md) — header, CIGAR, flags, tags, writing |
| BAM | [Working with BAM](bam.md) — BGZF, binary codecs, round trips |
| BAI | [Building an index](bam-index.md) — build, `.bai` sidecars, region queries |
| VCF | [Working with VCF](vcf.md) — header, INFO/FORMAT, genotypes, writing |
| Sequences | [Sequence algorithms](sequence-algorithms.md) — GC content, distances, k-mers, motif search |
| Alignment | [Pairwise alignment](pairwise-alignment.md) — global, local, and seeded alignment, affine gaps |
| Pipelines | [Composable pipelines](pipeline.md) — typed streaming stages, bounded concurrency, progress |

## 8. Run the whole thing first (optional)

If you would rather see everything at once before writing code, the
`Genomics.Console` app runs every step above against synthetic data it
generates itself:

```console
dotnet run --project Genomics.Console
```

See [the hands-on tour](genomics-console.md) for the scenario list and
options.