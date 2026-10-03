# Pairwise alignment

Genomics.Sequences provides pairwise sequence alignment with affine gap penalties. The aligners are designed to work with DNA sequences, produce CIGAR-style output, and expose aligned gapped strings for inspection (roadmap v1.2).

## API surface

- `PairwiseAlignmentOptions` — scoring parameters (`matchScore`, `mismatchPenalty`, `gapOpenPenalty`, `gapExtendPenalty`). A gap of length L costs `gapOpenPenalty + L*gapExtendPenalty` (the first base includes the open). Default: match=1, mismatch=1, gapOpen=5, gapExtend=2. Construction validates non-negative values and that at least one column type is non-zero.
- `PairwiseAlignmentStrategy` — `Global` (Needleman–Wunsch, end-to-end), `Local` (Smith–Waterman, best segment pair), `SeedAndExtend` (heuristic local using exact k-mer seeds).
- `AlignmentOperation` — `Match`, `Mismatch`, `Insertion`, `Deletion`.
- `PairwiseAlignment` — the result (immutable). Properties: `Strategy`, `Score`, `QueryStart`, `QueryEnd`, `ReferenceStart`, `ReferenceEnd`, `Operations` (in query order), `Cigar` (CIGAR string with `M`, `I`, `D`; empty for an empty alignment), `QueryAligned`, `ReferenceAligned`, the gapped strings, `Identity` (fraction of match columns among aligned columns, 0 if empty), `IsEmpty`.
- `PairwiseAligner` — static entry points: `Global(query, reference, options?)`, `Local(query, reference, options?)`, `SeedAndExtend(query, reference, options?)`.

## Usage

```csharp
using Genomics.Sequences;

var query = new DnaSequence("AAAA");
var reference = new DnaSequence("TTAAAA");

// Global: covers both sequences end to end
var global = PairwiseAligner.Global(query, reference);
// global.Cigar == "1I4M" (depending on traceback), Score reflects default affine penalties

// Local: best segment pair
var local = PairwiseAligner.Local(query, reference);
Console.WriteLine($"{local.Cigar} score={local.Score} q[{local.QueryStart}:{local.QueryEnd}) r[{local.ReferenceStart}:{local.ReferenceEnd})");
// "4M" score=4 q[0:4) r[2:6)

// Seeded local heuristic (useful for long reference vs short query)
var seeded = PairwiseAligner.SeedAndExtend(query, reference);
Console.WriteLine(seeded.Strategy); // SeedAndExtend (falls back to Local when insufficient seeds)
```

## Notes

- The aligners depend only on the sequence model; CIGAR-style output is a string, not a file-format type (by design for v1.2 placement in `Genomics.Sequences`). A future converter to `Genomics.IO.Sam.Cigar` is deferred to IO integration work.
- Traceback uses a rolling affine DP table (three states × two rows) plus a bitmask trace buffer. The implementation enforces a `cells <= int.MaxValue` guard and a score-magnitude guard so values remain within a safe integer range.
- `SeedAndExtend` uses forward-strand exact k-mers (16-mer seeds, window flanking 64 bases) to pick the best diagonal and then runs `Local` in that window. It never scores above the optimal `Local` alignment; sequences too short or without seeds fall back to `Local`.
- Multiple optimal alignments can exist for some inputs. The implementation produces a deterministic traceback (left-to-right priority over diagonal/insertion/deletion when scores tie); for unambiguous cases CIGAR/coordinates match textbook expectations. For ambiguous cases assert the score and operation counts, not a single CIGAR string.

## Benchmarks

The `Genomics.Benchmarks.PairwiseAlignmentBenchmark` covers 100/1000/4000×1000/4000 pairs and a 200-base read against a 4 kb reference under the default scheme (Debug runs for development; treat as indicative). In typical Debug/ShortRun measurements, `SeedAndExtend` avoids the full O(nm) local DP when the query is embedded in a much longer reference.

## Console tour

Run `Genomics.Console verify` or `Genomics.Console align` to see live examples, including a planted substring aligned by the seeded path. The `align` scenario is the 9th scenario reported by `verify` (9/9).
