using System;

namespace Genomics.Sequences;

/// <summary>
/// An immutable DNA sequence over the bases A, C, G, and T. Instances wrap a
/// <see cref="ReadOnlyMemory{T}"/> of <see cref="Nucleotide"/> values; slicing
/// produces a zero-copy view and value equality is content-based.
/// </summary>
public sealed class DnaSequence : IEquatable<DnaSequence>
{
    private readonly ReadOnlyMemory<Nucleotide> _bases;

    /// <summary>
    /// Initializes a new instance of the <see cref="DnaSequence"/> class from a
    /// string of bases. The empty string is valid; symbols are case-insensitive.
    /// </summary>
    /// <param name="sequence">The DNA sequence.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a symbol other than A, C, G, or T.</exception>
    public DnaSequence(string sequence)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        var bases = new Nucleotide[sequence.Length];
        for (var i = 0; i < sequence.Length; i++)
        {
            bases[i] = Nucleotide.FromSymbol(sequence[i]);
        }

        _bases = bases;
        SequenceOps.Validate(_bases.Span, Nucleotide.IsDnaSymbol, nameof(sequence), "A DNA sequence must contain only A, C, G or T (case-insensitive).");
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DnaSequence"/> class from a
    /// memory region of nucleotides, copying it into a private buffer.
    /// </summary>
    /// <param name="sequence">The nucleotide values; each must be a DNA base.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a symbol other than A, C, G, or T.</exception>
    public DnaSequence(ReadOnlyMemory<Nucleotide> sequence)
        : this(sequence, copy: true)
    {
    }

    internal DnaSequence(ReadOnlyMemory<Nucleotide> sequence, bool copy)
    {
        _bases = copy ? sequence.ToArray() : sequence;
        SequenceOps.Validate(_bases.Span, Nucleotide.IsDnaSymbol, nameof(sequence), "A DNA sequence must contain only A, C, G or T (case-insensitive).");
    }

    /// <summary>Gets the number of bases in the sequence.</summary>
    public int Length => _bases.Length;

    /// <summary>
    /// Gets the base at the given index.
    /// </summary>
    /// <param name="index">The zero-based base index.</param>
    /// <returns>The nucleotide at that index.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="index"/> is outside the sequence.</exception>
    public Nucleotide this[int index] => _bases.Span[index];

    /// <summary>Gets the sequence as a read-only span of nucleotides.</summary>
    public ReadOnlySpan<Nucleotide> Span => _bases.Span;

    /// <summary>
    /// Returns a zero-copy view of the sequence starting at the given index.
    /// </summary>
    /// <param name="start">The zero-based starting index.</param>
    /// <returns>The suffix of the sequence.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="start"/> is outside the sequence.</exception>
    public DnaSequence Slice(int start) => new(_bases.Slice(start), copy: false);

    /// <summary>
    /// Returns a zero-copy view of the given base range.
    /// </summary>
    /// <param name="start">The zero-based starting index.</param>
    /// <param name="length">The number of bases to include.</param>
    /// <returns>The sub-sequence.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When the range is outside the sequence.</exception>
    public DnaSequence Slice(int start, int length) => new(_bases.Slice(start, length), copy: false);

    /// <summary>
    /// Returns a new sequence with the bases in reverse order.
    /// </summary>
    /// <returns>The reversed sequence.</returns>
    public DnaSequence Reverse() => new(SequenceOps.Reverse(_bases.Span), copy: false);

    /// <summary>
    /// Returns a new sequence with the reverse-complement: the reverse order
    /// with each base replaced by its Watson–Crick complement (A↔T, C↔G).
    /// </summary>
    /// <returns>The reverse-complemented sequence.</returns>
    public DnaSequence ReverseComplement() => new(SequenceOps.ReverseComplement(_bases.Span), copy: false);

    /// <summary>
    /// Returns the transcribed RNA sequence: every thymine is replaced by
    /// uracil, leaving all other bases unchanged.
    /// </summary>
    /// <returns>The corresponding RNA sequence.</returns>
    public RnaSequence Transcribe() => new(SequenceOps.Transcribe(_bases.Span), copy: false);

    /// <summary>
    /// Returns the protein sequence translated from this DNA, applying the
    /// standard genetic code in frame zero. Translation stops at the first
    /// in-frame stop codon; a trailing partial codon ends the translation.
    /// </summary>
    /// <returns>The translated protein sequence.</returns>
    public ProteinSequence Translate() => new(SequenceOps.Translate(Transcribe().Span), copy: false);

    /// <summary>
    /// Gets a value indicating whether this sequence contains the given DNA
    /// sequence as a contiguous subsequence.
    /// </summary>
    /// <param name="sequence">The pattern to search for.</param>
    /// <returns>True when present.</returns>
    public bool Contains(DnaSequence sequence) =>
        SequenceOps.IndexOf(_bases.Span, sequence._bases.Span) >= 0;

    /// <summary>
    /// Gets a value indicating whether this sequence contains the given bases
    /// as a contiguous subsequence.
    /// </summary>
    /// <param name="sequence">The pattern to search for; must be a valid DNA string.</param>
    /// <returns>True when present.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains an invalid symbol.</exception>
    public bool Contains(string sequence) => Contains(new DnaSequence(sequence));

    /// <summary>
    /// Gets a value indicating whether this sequence begins with the given DNA
    /// sequence.
    /// </summary>
    /// <param name="sequence">The prefix to compare against.</param>
    /// <returns>True when present at the start.</returns>
    public bool StartsWith(DnaSequence sequence) =>
        SequenceOps.StartsWith(_bases.Span, sequence._bases.Span);

    /// <summary>
    /// Gets a value indicating whether this sequence begins with the given bases.
    /// </summary>
    /// <param name="sequence">The prefix to compare against; must be a valid DNA string.</param>
    /// <returns>True when present at the start.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains an invalid symbol.</exception>
    public bool StartsWith(string sequence) => StartsWith(new DnaSequence(sequence));

    /// <summary>
    /// Gets a value indicating whether this sequence ends with the given DNA
    /// sequence.
    /// </summary>
    /// <param name="sequence">The suffix to compare against.</param>
    /// <returns>True when present at the end.</returns>
    public bool EndsWith(DnaSequence sequence) =>
        SequenceOps.EndsWith(_bases.Span, sequence._bases.Span);

    /// <summary>
    /// Gets a value indicating whether this sequence ends with the given bases.
    /// </summary>
    /// <param name="sequence">The suffix to compare against; must be a valid DNA string.</param>
    /// <returns>True when present at the end.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains an invalid symbol.</exception>
    public bool EndsWith(string sequence) => EndsWith(new DnaSequence(sequence));

    /// <summary>
    /// Determines whether this sequence has the same bases as another, in the
    /// same order.
    /// </summary>
    /// <param name="other">The other sequence.</param>
    /// <returns>True when both are equal by content.</returns>
    public bool Equals(DnaSequence? other) =>
        other is not null && SequenceOps.AreEqual(_bases.Span, other._bases.Span);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is DnaSequence other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => SequenceOps.GetHashCode(_bases.Span);

    /// <summary>Returns the bases as an uppercase string, e.g. <c>"ATGC"</c>.</summary>
    /// <returns>The sequence as a string.</returns>
    public override string ToString() => SequenceOps.ToString(_bases);

    /// <summary>Determines whether two DNA sequences are equal by content.</summary>
    /// <param name="left">The left sequence.</param>
    /// <param name="right">The right sequence.</param>
    /// <returns>True when both are equal.</returns>
    public static bool operator ==(DnaSequence? left, DnaSequence? right) =>
        ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    /// <summary>Determines whether two DNA sequences differ by content.</summary>
    /// <param name="left">The left sequence.</param>
    /// <param name="right">The right sequence.</param>
    /// <returns>True when both differ.</returns>
    public static bool operator !=(DnaSequence? left, DnaSequence? right) => !(left == right);
}