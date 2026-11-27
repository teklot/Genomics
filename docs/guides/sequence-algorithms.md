# Sequence algorithms

The `Genomics.Sequences` package ships the v1.1 algorithm layer on top of the
sequence types: GC content, Hamming and Levenshtein distances, packed k-mers
and k-mer composition, and exact motif search. Everything here is deliberately
small, span-friendly, and regression-tested — optimizations only land when a
benchmark justifies them.

## Metrics and distances

```csharp
using System;
using Genomics.Sequences;

var a = new DnaSequence("ATGCATGC");
var b = new DnaSequence("ATGCATCC");

Console.WriteLine(SequenceMetrics.GcContent(a));          // 0.5, fraction of G+C
Console.WriteLine(SequenceMetrics.HammingDistance(a, b)); // 1, positions that differ
Console.WriteLine(SequenceMetrics.LevenshteinDistance(a, b)); // 1, insertions + deletions + substitutions
```

Semantics:

* `GcContent` returns the fraction of G/C bases over the full sequence
  length, in `[0, 1]`; an empty sequence is `0`.
* `HammingDistance` requires equal-length sequences and throws
  `GenomicsValidationException` otherwise.
* `LevenshteinDistance` is the classic O(n·m) edit distance over single-base
  insertions, deletions, and substitutions.

## k-mers

A `Kmer` packs up to 32 bases into a 64-bit value at two bits per base
(`A`=00, `C`=01, `G`=10, `T`=11). Windows roll incrementally, so iteration is
linear:

```csharp
using System.Linq;
using Genomics.Sequences;

var sequence = new DnaSequence("ACGATACGT");

var window = Kmer.From(new DnaSequence("ACGAT"));
Console.WriteLine(window.K);                 // 5
Console.WriteLine(window.ReverseComplement());

var forward = Kmer.Kmers(sequence, 3).Select(k => k.ToString()).ToList();
// "ACG", "CGA", "GAT", "ATA", "TAC", "ACG", "CGT"

var composition = KmerComposition.From(sequence, 3);
Console.WriteLine(composition.Total);        // 7 windows
Console.WriteLine(composition.Count);        // distinct canonical k-mers
```

K-mers are symmetric: `Kmer.ReverseComplement()` gives the opposite
orientation, and `Kmer.Canonical` is the smaller of the two. `KmerComposition`
counts windows by canonical form, so forward and reverse-complement windows
fold together. Windows are strict ACGT only — ambiguity-aware sequences are
out of scope until the sequence layer carries them.

## Motif search

Exact, overlapping occurrences over a sequence, in ascending order:

```csharp
using System;
using System.Linq;
using Genomics.Sequences;

var reads = new DnaSequence("AAAAA");
foreach (var start in MotifSearch.FindOccurrences(reads, new DnaSequence("AAA")))
{
    Console.WriteLine(start);                 // 0, 1, 2 — overlapping matches
}

Console.WriteLine(MotifSearch.CountOccurrences(reads, new DnaSequence("AAA"))); // 3
```

An empty motif matches nowhere; use `DnaSequence.Contains` for the
empty-prefix behavior.

## Where to go next

The roadmap sends alignment algorithms (Needleman–Wunsch, Smith–Waterman,
seed-and-extend) to v1.2, seeded by these k-mers; they now live in
[Pairwise alignment](pairwise-alignment.md). To run these algorithms over
streams of reads, see [Composable pipelines](pipeline.md). For reads and
alignments to run metrics over, see [Streaming FASTQ](fastq.md) and
[Working with SAM](sam.md).