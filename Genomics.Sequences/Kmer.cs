using System;
using System.Collections.Generic;

namespace Genomics.Sequences;

/// <summary>
/// A fixed-length DNA word of k bases packed two bits per base (A=00, C=01,
/// G=10, T=11, per PRD §G4) and supporting k up to 32 in a single 64-bit
/// value. The first base occupies the high-order bits so sliding windows can
/// be extended incrementally with a left shift. Equality is content-based.
/// </summary>
public readonly record struct Kmer
{
    /// <summary>Gets the largest k supported by the 64-bit representation.</summary>
    public const int MaxK = 32;

    private const ulong TwoBitMask = 0b11UL;

    private readonly ulong _packed;
    private readonly byte _k;

    private Kmer(ulong packed, int k)
    {
        _packed = packed;
        _k = (byte)k;
    }

    /// <summary>Gets the number of bases in the k-mer.</summary>
    public int K => _k;

    /// <summary>Gets the two-bit packed representation, most significant base first.</summary>
    public ulong Packed => _packed;

    /// <summary>
    /// Packs a whole DNA sequence into a k-mer. The sequence must be one to
    /// <see cref="MaxK"/> bases long; strict ACGT bases are required (the
    /// packaged <see cref="DnaSequence"/> alphabet already enforces this).
    /// </summary>
    /// <param name="sequence">The sequence to pack.</param>
    /// <returns>The packed k-mer.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the sequence length is outside <c>[1, MaxK]</c>.</exception>
    public static Kmer From(DnaSequence sequence)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        return From(sequence.Span);
    }

    /// <summary>
    /// Packs a span of nucleotides into a k-mer. The span must be one to
    /// <see cref="MaxK"/> bases long and contain only A, C, G, and T.
    /// </summary>
    /// <param name="span">The bases to pack.</param>
    /// <returns>The packed k-mer.</returns>
    /// <exception cref="GenomicsValidationException">When the span length is outside <c>[1, MaxK]</c> or a base is not A/C/G/T.</exception>
    public static Kmer From(ReadOnlySpan<Nucleotide> span)
    {
        if (span.Length < 1 || span.Length > MaxK)
        {
            throw new GenomicsValidationException($"A k-mer must be between 1 and {MaxK} bases long.", nameof(span));
        }

        var packed = 0UL;
        foreach (var base_ in span)
        {
            packed = (packed << 2) | Encode(base_);
        }

        return new Kmer(packed, span.Length);
    }

    /// <summary>
    /// Enumerates every contiguous window of length k in the sequence, in
    /// ascending start order. The window implements incremental two-bit
    /// rolling, so enumeration is linear in the sequence length.
    /// </summary>
    /// <param name="sequence">The sequence to slide over.</param>
    /// <param name="k">The window length; must be between 1 and <see cref="MaxK"/>.</param>
    /// <returns>The k-mers, or an empty sequence when k exceeds the sequence length.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="k"/> is outside <c>[1, MaxK]</c>.</exception>
    public static IEnumerable<Kmer> Kmers(DnaSequence sequence, int k)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        if (k < 1 || k > MaxK)
        {
            throw new GenomicsValidationException($"A k-mer must be between 1 and {MaxK} bases long.", nameof(k));
        }

        var length = sequence.Length;
        if (length < k)
        {
            yield break;
        }

        var mask = k >= MaxK ? ulong.MaxValue : (1UL << (2 * k)) - 1UL;
        var window = 0UL;
        for (var i = 0; i < k; i++)
        {
            window = (window << 2) | Encode(sequence[i]);
        }

        yield return new Kmer(window, k);
        for (var i = k; i < length; i++)
        {
            window = ((window << 2) | Encode(sequence[i])) & mask;
            yield return new Kmer(window, k);
        }
    }

    /// <summary>
    /// Returns this k-mer in the opposite orientation: order reversed and each
    /// base replaced by its Watson–Crick complement (A↔T, C↔G).
    /// </summary>
    /// <returns>The reverse-complemented k-mer.</returns>
    public Kmer ReverseComplement()
    {
        var reversed = 0UL;
        for (var i = _k - 1; i >= 0; i--)
        {
            var code = (_packed >> (2 * (_k - 1 - i))) & TwoBitMask;
            reversed = (reversed << 2) | (code ^ 0b11UL);
        }

        return new Kmer(reversed, _k);
    }

    /// <summary>Gets the canonical form: the smaller of this k-mer and its reverse complement.</summary>
    public Kmer Canonical
    {
        get
        {
            var reverseComplement = ReverseComplement();
            return reverseComplement.Packed < Packed ? reverseComplement : this;
        }
    }

    /// <summary>Gets a value indicating whether this k-mer is already in canonical form.</summary>
    public bool IsCanonical => Packed <= ReverseComplement().Packed;

    /// <summary>Returns the bases as an uppercase ACGT string.</summary>
    /// <returns>The k-mer content.</returns>
    public override string ToString()
    {
        var chars = new char[_k];
        for (var i = 0; i < _k; i++)
        {
            var code = (_packed >> (2 * (_k - 1 - i))) & TwoBitMask;
            chars[i] = code switch
            {
                0 => 'A',
                1 => 'C',
                2 => 'G',
                _ => 'T',
            };
        }

        return new string(chars);
    }

    private static ulong Encode(Nucleotide base_)
    {
        switch (base_.Symbol)
        {
            case 'A':
                return 0UL;
            case 'C':
                return 1UL;
            case 'G':
                return 2UL;
            case 'T':
                return 3UL;
            default:
                throw new GenomicsValidationException("A k-mer requires the strict DNA bases A, C, G, or T.", nameof(base_));
        }
    }
}