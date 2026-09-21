using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Genomics.Sequences;

/// <summary>
/// The canonical k-mer composition of a sequence: for each canonical form of
/// the windows of length k, the number of windows that map to it. Reverse
/// complements are folded together, so identical sequence and its reverse
/// complement produce the same composition.
/// </summary>
public sealed class KmerComposition
{
    private readonly ReadOnlyDictionary<Kmer, int> _frequencies;

    private KmerComposition(Dictionary<Kmer, int> frequencies)
    {
        _frequencies = new ReadOnlyDictionary<Kmer, int>(frequencies);

        long total = 0;
        foreach (var pair in _frequencies)
        {
            total += pair.Value;
        }

        Total = total;
    }

    /// <summary>
    /// Computes the canonical composition of every length-k window of the
    /// sequence. When k exceeds the sequence length the composition is empty.
    /// </summary>
    /// <param name="sequence">The sequence to decompose.</param>
    /// <param name="k">The window length; must be between 1 and <see cref="Kmer.MaxK"/>.</param>
    /// <returns>The composition.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="k"/> is outside <c>[1, Kmer.MaxK]</c>.</exception>
    public static KmerComposition From(DnaSequence sequence, int k)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        var frequencies = new Dictionary<Kmer, int>();
        foreach (var kmer in Kmer.Kmers(sequence, k))
        {
            var canonical = kmer.Canonical;
            frequencies.TryGetValue(canonical, out var count);
            frequencies[canonical] = count + 1;
        }

        return new KmerComposition(frequencies);
    }

    /// <summary>Gets the number of distinct canonical k-mers in the composition.</summary>
    public int Count => _frequencies.Count;

    /// <summary>Gets the total number of windows of length k covered by the composition.</summary>
    public long Total { get; }

    /// <summary>Gets the canonical k-mer frequencies as a read-only map.</summary>
    public IReadOnlyDictionary<Kmer, int> Frequencies => _frequencies;

    /// <summary>
    /// Gets whether the composition contains the canonical form of the given
    /// k-mer.
    /// </summary>
    /// <param name="kmer">The k-mer to look up.</param>
    /// <returns>True when the canonical form occurs at least once.</returns>
    public bool Contains(Kmer kmer) => _frequencies.ContainsKey(kmer.Canonical);

    /// <summary>
    /// Gets the number of windows whose canonical form equals that of the
    /// given k-mer.
    /// </summary>
    /// <param name="kmer">The k-mer to look up.</param>
    /// <returns>The frequency, or 0 when absent.</returns>
    public int Frequency(Kmer kmer) => _frequencies.TryGetValue(kmer.Canonical, out var frequency) ? frequency : 0;
}