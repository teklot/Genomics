# Streaming FASTQ

FASTQ records are four lines: an `@` header, a sequence line, a `+`
separator, and a quality line. The Genomics reader is strict — it accepts
exactly that shape, rejects wrapped or blank lines with a
`GenomicsFormatException` that names the offending line, and streams one
record at a time so a 100 GB run can be processed without loading it into
memory.

## Reading records

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Fastq;

var path = "reads.fastq";

try
{
    var totalBases = 0L;
    var count = 0;

    // OpenAsync() owns the file and disposes it when you stop enumerating.
    await foreach (var record in FastqReader.OpenAsync(path))
    {
        totalBases += record.Sequence.Length;
        count++;
    }

    Console.WriteLine($"{count} records, {totalBases} bases.");
}
catch (GenomicsFormatException e)
{
    Console.Error.WriteLine($"Malformed FASTQ: {e.Message}");
}
```

`ReadAsync(Stream, ...)` does the same work over a stream the caller owns.
Plain and gzip-compressed inputs are detected by magic bytes automatically,
so `.fastq` and `.fastq.gz` behave identically.

## Getting typed reads

FASTQ is the file contract; `Genomics.Sequencing.Read` is the in-memory
model. Convert records on demand:

```csharp
using Genomics.IO.Fastq;

// Phred+33 (Sanger) is the default offset; pass it explicitly for Phred+64.
var read = record.ToRead();                 // or: record.ToRead(phredOffset: 64)
Console.WriteLine(read.Name);
Console.WriteLine(read.Sequence.Length);
Console.WriteLine(read.Quality.PhredOffset);
```

Mates come together with `ToReadPair`:

```csharp
var pair = mate1.ToReadPair(mate2, phredOffset: 33);
Console.WriteLine(pair.Mate1.Quality.ToAscii());
```

## Writing FASTQ

Two writes cover streaming and single-record cases:

```csharp
using System.IO;
using System.Threading.Tasks;
using Genomics.IO.Fastq;

var record = new FastqRecord("read1", "ACGTACGT", "IIIIIIII");

using var file = File.Create("out.fastq");
await FastqWriter.WriteAsync(file, record);
```

`WriteAllAsync(stream, records, ...)` accepts an `IAsyncEnumerable<FastqRecord>` and is safe to feed directly from a
reader — a copy/compress/validate pipeline needs no intermediate lists.

```csharp
await foreach (var record in FastqReader.OpenAsync("in.fastq"))
{
    // filter, then write as a stream:
}
await FastqWriter.WriteAllAsync(file, filtered, cancellationToken: ct);
```

## Round-tripping quality without loss

`QualityScores` remembers the Phred offset it was decoded with, so ASCII
re-encoding is lossless even for non-Sanger offsets:

```csharp
var read = record.ToRead();
read.Quality.ToAscii(); // reproduces the original quality line exactly
```

## Errors to expect

- `GenomicsFormatException` — any deviation from the strict four-line
  profile (missing `+`, length mismatch, unexpected EOF, control
  characters, a `+` line whose id does not match the header).
- `OperationCanceledException` — thrown from enumeration when the token
  passed to `OpenAsync`/`ReadAsync` fires.

All reader and writer methods accept a `CancellationToken`; pass
`TestContext.Current.CancellationToken` or your request scope's token.