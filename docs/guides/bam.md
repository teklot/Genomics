# Working with BAM

BAM is the compact binary form of SAM: BGZF block compression, a binary
header, and fixed-width record codecs. `Genomics.IO.Bam` reads and writes
it, stays interoperable with samtools, and adds virtual-offset random access
through `.bai` indexes.

## Reading a BAM file

```csharp
using System;
using System.Threading.Tasks;
using Genomics.IO.Bam;

var header = await BamReader.OpenHeaderAsync("alignments.bam");
Console.WriteLine($"references: {header.Sequences.Count}");

await foreach (var record in BamReader.OpenAsync("alignments.bam"))
{
    Console.WriteLine($"{record.QName}  {record.RName}:{record.Pos}");
}
```

`OpenAsync` yields the same `SamRecord` type as the SAM reader — the two
formats are interchangeable at the record level, and `SamRecord` converts
both ways (`ToAlignment`, `ToRead`). Header objects interoperate too:
`BamHeader` wraps a `SamHeader` plus `ReferenceSequence` length bits. An
existing SAM header feeds straight into the BAM writer.

## Streaming reads

```csharp
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam;

using var stream = File.OpenRead("alignments.bam");
var header2 = await BamReader.ReadHeaderAsync(stream);

await foreach (var record in BamReader.ReadAsync(stream))
{
    // ...
}
```

BAM streams must stay decompressed by the library — there is no gzip
auto-detect for BAM as there is for the text formats. If you hold a `.bam.gz`
you are almost certainly looking at an unusual file.

## Writing BAM

```csharp
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Bam;

// BamHeader: build from a SamHeader (see the SAM guide) + reference lengths,
// or reuse one read from an existing file.
var header = new BamHeader(samHeader, sequences);

await using (var file = File.Create("out.bam"))
{
    await BamWriter.WriteAsync(file, header, records);      // IAsyncEnumerable<SamRecord>
}

// or from an already-built BamHeader over your record stream:
await BamWriter.WriteAsync(stream, bamHeader, recordsAsync, cancellationToken: ct);
```

`WriteAsync` has `IEnumerable<SamRecord>` and `IAsyncEnumerable<SamRecord>`
overloads, plus a `SamHeader` convenience overload that derives the binary
header for you. `WriteHeaderAsync` writes the binary header alone. The
writer packs many small records into single BGZF blocks, so the output is
samtools-valid and stays small.

## Round-tripping

```csharp
// SAM text -> BAM binary -> SAM text, preserving every column and tag:
var samHeader = await SamReader.OpenHeaderAsync("in.sam");
using (var bamOut = File.Create("out.bam"))
{
    await BamWriter.WriteAsync(bamOut, samHeader, SamReader.OpenAsync("in.sam"));
}

var bamHeader = await BamReader.OpenHeaderAsync("out.bam");
await using (var samOut = File.Create("roundtrip.sam"))
{
    await SamWriter.WriteAsync(samOut, bamHeader.SamHeader, BamReader.OpenAsync("out.bam"));
}
```

## Region queries need an index

Random access by genomic region requires a BAI index — see
*Building an index* for `BamIndexBuilder`, `.bai` sidecars, and
`BamReader.ReadRegionAsync`.