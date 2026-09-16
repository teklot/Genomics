# Working with SAM

SAM is the reachable text alignment format: a header describing the
reference, read groups, and programs, followed by tab-separated alignment
lines. `Genomics.IO.Sam` parses that text into typed objects — `SamHeader`,
`SamRecord`, `Cigar`, `SamFlag`, `SamTag` — and writes them back.

## Reading header and records

`OpenHeaderAsync` parses just the `@` header lines; `OpenAsync` streams the
alignment records with sequential-read hints and gzip auto-detection.

```csharp
using System;
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Sam;

var header = await SamReader.OpenHeaderAsync("alignments.sam");
Console.WriteLine($"version {header.Version}  sort {header.SortOrder}");
foreach (var sequence in header.Sequences)
{
    Console.WriteLine($"  {sequence.Name}\t{sequence.Length}");
}

await foreach (var record in SamReader.OpenAsync("alignments.sam"))
{
    Console.WriteLine($"{record.QName}  {record.RName}:{record.Pos}  {record.Cigar}");
}
```

Those are independent reads of the file — combine them in one pass when you
only need one trip:

```csharp
using (var stream = File.OpenRead("alignments.sam"))
{
    var header2 = await SamReader.ReadHeaderAsync(stream);

    await foreach (var record in SamReader.ReadAsync(stream))
    {
        // ...
    }
}
```

## Reading the alignment fields

`SamRecord` keeps the SAM column names one-to-one: `QName`, `Flag`, `RName`,
`Pos`, `MapQ`, `Cigar`, `RNext`, `PNext`, `TLen`, `Sequence`, `Quality`,
`Tags`. Convenience members sit on top:

```csharp
record.IsMapped;              // flag: not unmapped
record.IsReverseStrand;       // flag bit 0x10
record.ReferenceLength;       // from the CIGAR (reference-consuming ops)
record.AlignmentEnd;          // 1-based inclusive end, null when unmapped
record.Region;                // GenomeInterval when the record is mapped
```

CIGAR strings parse to a typed operand list with reference/read lengths and
consumption rules:

```csharp
var cigar = record.Cigar;                 // Cigar?, parse with Cigar.Parse(...)
if (cigar is not null)
{
    foreach (var op in cigar)
    {
        Console.WriteLine($"{op.Operation} x{op.Length} "
            + $"consumes read={op.ConsumesRead}, ref={op.ConsumesReference}");
    }
}
```

Flags carry bitmask helpers via extension methods:

```csharp
if (record.Flag.IsReadPaired() && record.Flag.IsProperPair())
{
    Console.WriteLine("properly paired");
}
```

## Upgrading records to domain objects

SAM columns map onto the sequencing domain:

```csharp
var alignment = record.ToAlignment();  // trimmed, mapped view
var read = record.ToRead();            // Read (name + DnaSequence + QualityScores)
```

`Alignment` is the mapped shape — its `Region` is a non-nullable
`GenomeInterval` and its `Sequence` is a validated `DnaSequence`.
`ToRead()` is the FASTQ-free route from SAM to `Sequencing.Read`.

## Writing SAM

```csharp
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Sam;

var header = new SamHeader(
    version: SamVersion.Parse("1.6"),
    sortOrder: SamSortOrder.Coordinate,
    sequences: [new SamSequence("chr1", 248_956_422, [])],
    readGroups: [],
    programs: [],
    comments: [],
    customLines: []);

var record = new SamRecord(
    "read1", SamFlag.ReadPaired | SamFlag.ProperPair,
    "chr1", 10_001, 60,
    Cigar.Parse("10M"),
    "=", 10_031, 60,
    "ACGTACGTAC", null, []);

using var file = File.Create("out.sam");
await SamWriter.WriteAsync(file, header, [record]);
```

`WriteAsync` also accepts `IAsyncEnumerable<SamRecord>`, and
`WriteHeaderAsync(stream, header)` writes the `@` lines alone. The writer
is text-based and interoperable: output opens in samtools unchanged.

## Errors to expect

- `GenomicsFormatException` — malformed header lines, bad CIGAR (invalid op
  or length `0`), invalid flag/tag syntax, or a malformed record. The message
  carries the offending line number.

Both reader methods take a `CancellationToken` and observe it between
records.