# Working with VCF

VCF is the variant interchange format: a header of structured `##` meta
lines, a `#CHROM` column row, and tab-separated records describing alleles,
filters, INFO fields, and per-sample FORMAT/genotype data.
`Genomics.IO.Vcf` parses that text into typed objects and writes it back,
with gzip input support.

## Reading a VCF

```csharp
using System;
using System.Threading.Tasks;
using Genomics.IO.Vcf;

var header = await VcfReader.OpenHeaderAsync("variants.vcf");
Console.WriteLine($"format {header.FileFormat}; samples: {string.Join(", ", header.SampleNames)}");

await foreach (var record in VcfReader.OpenAsync("variants.vcf"))
{
    Console.WriteLine($"{record.Chromosome}:{record.Position.OneBased}  {record.Reference}->{string.Join(",", record.Alternates)}");
}
```

`ReadAsync(Stream)` / `ReadHeaderAsync(Stream)` do the same over a caller
owned stream. Plain and gzip-compressed inputs are auto-detected.

## The record model

Aligned to the VCF spec but fully typed:

```csharp
record.Chromosome;         // reference name, as written
record.Position;           // GenomePosition (0/1-based helpers)
record.Ids;                // dbSNP etc., may be empty
record.Reference;          // VcfAllele? — null when there is no REF
record.Alternates;         // IReadOnlyList<VcfAllele>: >, <DEL>, breakends
record.Quality;            // double?, . when missing
record.Filters;            // ["PASS"] or the failing filter ids
record.Info;               // VcfInfo: typed entries by key
record.Genotypes;          // per-sample VcfGenotypeData
```

Alleles and values carry safe accessors — no positional casting games:

```csharp
var alt = record.Alternates[0];
alt.IsReference; alt.IsSymbolic; alt.IsBreakend; alt.Sequence;

var dp = record.Info.Entries.FirstOrDefault(e => e.Key == "DP");
if (dp is not null && dp.Values[0].TryGetInteger(out var depth))
{
    Console.WriteLine($"depth {depth}");
}
```

## FORMAT / genotype data

```csharp
foreach (var genotype in record.Genotypes)
{
    Console.WriteLine(genotype.SampleName);

    if (genotype.Genotype is { } gt)
    {
        Console.WriteLine($"  alleles: [{string.Join(",", gt.AlleleIndices)}]  "
            + $"phased={gt.IsPhased}  ploidy(diploid={gt.IsDiploid}, haploid={gt.IsHaploid})");
    }

    foreach (var field in genotype.FieldValues)
    {
        // e.g. GQ=60, AD=12,4 — values are VcfValue with TryGet* accessors
    }
}
```

`VcfRecord.GenotypeFor("sample1")` is the direct lookup if you know the
sample already.

## Parsing a header string without a file

```csharp
using System.Threading.Tasks;
using Genomics.IO.Vcf;

var header = await VcfHeader.ParseAsync(text); // reusable when headers travel separately
```

## Writing VCF

Build the header from `VcfHeader` (version, meta lines, and sample column),
then stream records:

```csharp
using System.IO;
using System.Threading.Tasks;
using Genomics;

var header = new VcfHeader(
    VcfVersion.Create(4, 2),
    metaLines: [new VcfMetaLine("contig", "<ID=chr1,length=248956422>")],
    sampleNames: ["NA12878"]);

var record = new VcfRecord(
    chromosome: "chr1",
    position: GenomePosition.FromOneBased(10_100),
    ids: ["rs12345"],
    reference: new VcfAllele("A", isReference: true),
    alternates: [new VcfAllele("G", isReference: false)],
    quality: 30.5,
    filters: ["PASS"],
    info: VcfInfo.Empty,
    formatKeys: ["GT"],
    genotypes:
    [
        new VcfGenotypeData(
            "NA12878",
            ["GT"],
            [new VcfFieldValue(false, [VcfValue.Integer(0), VcfValue.Integer(1)])]),
    ]);

using var file = File.Create("out.vcf");
await VcfWriter.WriteAsync(file, header, [record]); // or an IAsyncEnumerable<VcfRecord>
```

## Errors to expect

- `GenomicsFormatException` — malformed meta lines, bad INFO/FORMAT syntax,
  or records that do not match the header. The message names the offending
  line.

Every reader/writer method accepts a `CancellationToken`.