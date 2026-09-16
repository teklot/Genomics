# Building an index

BAM files are laid out in coordinate order; a BAI index (`Genomics.IO.Bam.Indexing`)
maps genomic regions to the compressed blocks that may hold overlapping
records. With an index, a region query reads only candidate blocks instead
of scanning the file — that is the difference between milliseconds and a
full decompression pass.

## Build the index

Two entry points, both reading the BAM stream once:

```csharp
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam.Indexing;

var header = await BamReader.OpenHeaderAsync("alignments.bam");

// From a path:
var index = await BamIndexBuilder.BuildAsync("alignments.bam", header);

// Or from an open stream (the stream is consumed from its current position):
using var stream = File.OpenRead("alignments.bam");
var index2 = await BamIndexBuilder.BuildAsync(stream, header);
```

## Save and load the `.bai` sidecar

samtools convention puts the index next to the BAM as `alignments.bam.bai`.
`BamIndexFile` handles the naming and binary format:

```csharp
using Genomics.IO.Bam.Indexing;

await BamIndexFile.WriteAsync("alignments.bam", index);          // writes alignments.bam.bai
var loaded = await BamIndexFile.ReadAsync("alignments.bam");     // reads it back

// If you hold the index in an API response rather than a sidecar:
BamIndexFile.GetIndexPath("data/run.bam")                        // "data/run.bam.bai"
```

`BamIndexFile.ReadAsync` throws `GenomicsIndexException` when the sidecar
does not match the BAM's reference set; always pair the loaded index with
the header that built it.

## Query by region

`BamReader.ReadRegionAsync` takes the stream, the header, the index, a
reference name, and a **1-based inclusive** start/end:

```csharp
using System;
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam;
using Genomics.IO.Bam.Indexing;

var header = await BamReader.OpenHeaderAsync("alignments.bam");
var index = await BamIndexFile.ReadAsync("alignments.bam");

// chr1 positions 10_000..20_000, both ends included.
using var stream = File.OpenRead("alignments.bam");
await foreach (var record in BamReader.ReadRegionAsync(stream, header, index, "chr1", 10_000, 20_000))
{
    Console.WriteLine($"{record.QName}  pos {record.Pos}  len {record.ReferenceLength}");
}
```

The library handles the bookkeeping you would otherwise hand-roll:
resolving the reference name to a `tid`, consulting the index's bins and
linear intervals for candidate chunks, seeking via virtual offsets, and
scanning candidate blocks with span slicing so non-overlapping records are
skipped without a full decode.

## Behavior notes

- Coordinates are 1-based inclusive; passing a `start < 1` or `end < start`
  throws `ArgumentOutOfRangeException`.
- An unknown reference name yields an empty result — no error, no scan.
- The index and header must agree on reference count and ordering, or
  `GenomicsIndexException` is thrown before any I/O.
- A records-only index build requires the binary header only; no FASTA or
  genome files are involved.