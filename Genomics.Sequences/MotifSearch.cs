using System;
using System.Collections.Generic;

namespace Genomics.Sequences;

/// <summary>
/// Exact, overlapping motif search over DNA sequences: every start position at
/// which the motif occurs as a contiguous substring, in ascending order. The
/// search is a plain span scan; it is intentionally minimal and correct, with
/// any faster variant requiring a benchmark and regression test (roadmap v1.1,
/// PRD §11).
/// </summary>
public static class MotifSearch
{
    /// <summary>
    /// Enumerates the zero-based start positions of every occurrence of the
    /// motif in the sequence, in ascending order. Occurrences may overlap
    /// (e.g. <c>AAA</c> in <c>AAAAA</c> yields 0, 1, 2). An empty motif
    /// matches nowhere; use <see cref="DnaSequence.Contains(DnaSequence)"/> for the
    /// empty-prefix behavior.
    /// </summary>
    /// <param name="sequence">The text to search.</param>
    /// <param name="motif">The pattern to find.</param>
    /// <returns>The occurrence start positions.</returns>
    /// <exception cref="ArgumentNullException">When either argument is null.</exception>
    public static IEnumerable<int> FindOccurrences(DnaSequence sequence, DnaSequence motif)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        if (motif is null)
        {
            throw new ArgumentNullException(nameof(motif));
        }

        var textLength = sequence.Length;
        var patternLength = motif.Length;
        if (patternLength == 0 || textLength < patternLength)
        {
            yield break;
        }

        for (var i = 0; i <= textLength - patternLength; i++)
        {
            var match = true;
            for (var j = 0; j < patternLength; j++)
            {
                if (sequence[i + j] != motif[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                yield return i;
            }
        }
    }

    /// <summary>
    /// Counts the occurrences of the motif in the sequence, counting
    /// overlapping matches separately. An empty motif counts as zero.
    /// </summary>
    /// <param name="sequence">The text to search.</param>
    /// <param name="motif">The pattern to find.</param>
    /// <returns>The number of occurrences.</returns>
    /// <exception cref="ArgumentNullException">When either argument is null.</exception>
    public static int CountOccurrences(DnaSequence sequence, DnaSequence motif)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        if (motif is null)
        {
            throw new ArgumentNullException(nameof(motif));
        }

        var count = 0;
        foreach (var _ in FindOccurrences(sequence, motif))
        {
            count++;
        }

        return count;
    }
}