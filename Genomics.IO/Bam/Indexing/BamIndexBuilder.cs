using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Genomics.IO.Bam.Indexing;

/// <summary>
/// Builds a BAM index from the alignment records of a coordinate-sorted BAM file.
/// Unmapped records are skipped, mirroring the SAM specification's indexing rules.
/// </summary>
public static class BamIndexBuilder
{
    /// <summary>
    /// Builds an index by scanning the alignment records of the given stream.
    /// The stream is not disposed and must be positioned at its start.
    /// </summary>
    /// <param name="stream">The BAM stream to scan.</param>
    /// <param name="header">The BAM header for the file being indexed.</param>
    /// <param name="cancellationToken">A token to observe while scanning.</param>
    /// <returns>The built index.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="stream"/> or <paramref name="header"/> is null.</exception>
    /// <exception cref="GenomicsFormatException">When the BAM stream is malformed.</exception>
    public static async Task<BamIndex> BuildAsync(Stream stream, BamHeader header, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (header is null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        var accumulator = new IndexAccumulator(header.Sequences);
        await foreach (var span in BamRecordSpanScanner.ScanAsync(stream, cancellationToken).ConfigureAwait(false))
        {
            accumulator.Add(span);
        }

        return accumulator.Build();
    }

    /// <summary>
    /// Builds an index by scanning the alignment records of the BAM file at the given path.
    /// </summary>
    /// <param name="path">The path of the BAM file to index.</param>
    /// <param name="header">The BAM header for the file being indexed.</param>
    /// <param name="cancellationToken">A token to observe while opening and scanning.</param>
    /// <returns>The built index.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="path"/> or <paramref name="header"/> is null.</exception>
    /// <exception cref="FileNotFoundException">When the file at <paramref name="path"/> does not exist.</exception>
    /// <exception cref="GenomicsFormatException">When the BAM file is malformed.</exception>
    public static async Task<BamIndex> BuildAsync(string path, BamHeader header, CancellationToken cancellationToken = default)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan);
        return await BuildAsync(stream, header, cancellationToken).ConfigureAwait(false);
    }

    private sealed class RefState
    {
        public Dictionary<int, List<BamChunk>> Bins { get; } = new();
        public List<BamVirtualOffset> Linear { get; } = new();
        public int ReferenceLength { get; }

        public RefState(int referenceLength)
        {
            ReferenceLength = referenceLength;
        }
    }

    private sealed class IndexAccumulator
    {
        private readonly RefState[] _refs;

        public IndexAccumulator(IReadOnlyList<ReferenceSequence> sequences)
        {
            _refs = new RefState[sequences.Count];
            for (var i = 0; i < sequences.Count; i++)
            {
                _refs[i] = new RefState((int)sequences[i].Length);
            }
        }

        public void Add(BamRecordSpan span)
        {
            if (span.IsUnmapped || span.RefId < 0 || span.RefId >= _refs.Length || span.StartPos < 0)
            {
                return;
            }

            var state = _refs[span.RefId];
            AddChunk(state, span);
            AddLinearInterval(state, span);
        }

        public BamIndex Build()
        {
            var references = new BamReferenceIndex[_refs.Length];
            for (var i = 0; i < _refs.Length; i++)
            {
                var state = _refs[i];
                var bins = state.Bins
                    .OrderBy(pair => pair.Key)
                    .Select(pair => new BamBin(pair.Key, pair.Value))
                    .Cast<BamBin>()
                    .ToArray();

                var intervals = state.Linear;
                var expected = (state.ReferenceLength >> 14) + 1;
                while (intervals.Count < expected)
                {
                    intervals.Add(default);
                }

                references[i] = new BamReferenceIndex(bins, intervals.ToArray());
            }

            return new BamIndex(references);
        }

        private static void AddChunk(RefState state, BamRecordSpan span)
        {
            var bin = BamEncoding.Reg2Bin(span.StartPos, span.EndPos);
            if (!state.Bins.TryGetValue(bin, out var chunks))
            {
                chunks = new List<BamChunk>();
                state.Bins[bin] = chunks;
            }

            if (chunks.Count > 0 && chunks[chunks.Count - 1].End.Value >= span.Start.Value)
            {
                var merged = chunks[chunks.Count - 1];
                chunks[chunks.Count - 1] = merged.End.Value > span.End.Value ? merged : new BamChunk(merged.Begin, span.End);
            }
            else
            {
                chunks.Add(new BamChunk(span.Start, span.End));
            }
        }

        private static void AddLinearInterval(RefState state, BamRecordSpan span)
        {
            var beginInterval = span.StartPos >> 14;
            var endInterval = (span.EndPos - 1) >> 14;
            if (beginInterval < 0 || endInterval < beginInterval)
            {
                return;
            }

            while (state.Linear.Count <= endInterval)
            {
                state.Linear.Add(default);
            }

            for (var i = beginInterval; i <= endInterval; i++)
            {
                if (state.Linear[i] == default)
                {
                    state.Linear[i] = span.Start;
                }
            }
        }
    }
}