using System;

namespace Genomics.Sequences;

/// <summary>
/// Statistical and distance metrics over DNA sequences: GC content, Hamming
/// distance, and Levenshtein/edit distance. Optimizations land only when a
/// benchmark and regression test justify them (roadmap v1.1, PRD §11).
/// </summary>
public static class SequenceMetrics
{
    /// <summary>
    /// Computes the GC content of a sequence: the fraction of bases that are
    /// guanine or cytosine, over the full sequence length. An empty sequence
    /// has GC content 0.
    /// </summary>
    /// <param name="sequence">The DNA sequence to measure.</param>
    /// <returns>A value in <c>[0, 1]</c>.</returns>
    public static double GcContent(DnaSequence sequence)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        var span = sequence.Span;
        if (span.Length == 0)
        {
            return 0d;
        }

        var gc = 0;
        foreach (var base_ in span)
        {
            var symbol = base_.Symbol;
            if (symbol == 'G' || symbol == 'C')
            {
                gc++;
            }
        }

        return gc / (double)span.Length;
    }

    /// <summary>
    /// Computes the Hamming distance between two equal-length sequences: the
    /// number of positions at which the bases differ.
    /// </summary>
    /// <param name="left">The first sequence.</param>
    /// <param name="right">The second sequence.</param>
    /// <returns>The number of differing positions.</returns>
    /// <exception cref="GenomicsValidationException">When the sequences have different lengths.</exception>
    public static int HammingDistance(DnaSequence left, DnaSequence right)
    {
        if (left is null)
        {
            throw new ArgumentNullException(nameof(left));
        }

        if (right is null)
        {
            throw new ArgumentNullException(nameof(right));
        }

        var a = left.Span;
        var b = right.Span;
        if (a.Length != b.Length)
        {
            throw new GenomicsValidationException("Hamming distance is defined only for sequences of equal length.", nameof(right));
        }

        var distance = 0;
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i])
            {
                distance++;
            }
        }

        return distance;
    }

    /// <summary>
    /// Computes the Levenshtein edit distance between two sequences: the
    /// minimum number of single-base insertions, deletions, or substitutions
    /// needed to turn one into the other.
    /// </summary>
    /// <param name="left">The first sequence.</param>
    /// <param name="right">The second sequence.</param>
    /// <returns>The edit distance.</returns>
    public static int LevenshteinDistance(DnaSequence left, DnaSequence right)
    {
        if (left is null)
        {
            throw new ArgumentNullException(nameof(left));
        }

        if (right is null)
        {
            throw new ArgumentNullException(nameof(right));
        }

        var a = left.Span;
        var b = right.Span;
        if (a.Length == 0)
        {
            return b.Length;
        }

        if (b.Length == 0)
        {
            return a.Length;
        }

        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 0; i < a.Length; i++)
        {
            current[0] = i + 1;
            for (var j = 0; j < b.Length; j++)
            {
                var cost = a[i] == b[j] ? 0 : 1;
                current[j + 1] = Min3(previous[j + 1] + 1, current[j] + 1, previous[j] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }

    private static int Min3(int x, int y, int z) => x < y ? (x < z ? x : z) : (y < z ? y : z);
}