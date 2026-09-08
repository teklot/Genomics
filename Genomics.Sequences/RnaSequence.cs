using System;

namespace Genomics.Sequences;

/// <summary>
/// An immutable RNA sequence over the bases A, C, G, and U. Instances wrap a
/// <see cref="ReadOnlyMemory{T}"/> of <see cref="Nucleotide"/> values; slicing
/// produces a zero-copy view and value equality is content-based.
/// </summary>
public sealed class RnaSequence : IEquatable<RnaSequence>
{
    private readonly ReadOnlyMemory<Nucleotide> _bases;

    /// <summary>
    /// Initializes a new instance of the <see cref="RnaSequence"/> class from a
    /// string of bases. The empty string is valid; symbols are case-insensitive.
    /// </summary>
    /// <param name="sequence">The RNA sequence.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a symbol other than A, C, G, or U.</exception>
    public RnaSequence(string sequence)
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
        SequenceOps.Validate(_bases.Span, Nucleotide.IsRnaSymbol, nameof(sequence), "An RNA sequence must contain only A, C, G or U (case-insensitive).");
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RnaSequence"/> class from a
    /// memory region of nucleotides, copying it into a private buffer.
    /// </summary>
    /// <param name="sequence">The nucleotide values; each must be an RNA base.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a symbol other than A, C, G, or U.</exception>
    public RnaSequence(ReadOnlyMemory<Nucleotide> sequence)
        : this(sequence, copy: true)
    {
    }

    internal RnaSequence(ReadOnlyMemory<Nucleotide> sequence, bool copy)
    {
        _bases = copy ? sequence.ToArray() : sequence;
        SequenceOps.Validate(_bases.Span, Nucleotide.IsRnaSymbol, nameof(sequence), "An RNA sequence must contain only A, C, G or U (case-insensitive).");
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
    public RnaSequence Slice(int start) => new(_bases.Slice(start), copy: false);

    /// <summary>
    /// Returns a zero-copy view of the given base range.
    /// </summary>
    /// <param name="start">The zero-based starting index.</param>
    /// <param name="length">The number of bases to include.</param>
    /// <returns>The sub-sequence.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When the range is outside the sequence.</exception>
    public RnaSequence Slice(int start, int length) => new(_bases.Slice(start, length), copy: false);

    /// <summary>
    /// Returns a new sequence with the bases in reverse order.
    /// </summary>
    /// <returns>The reversed sequence.</returns>
    public RnaSequence Reverse() => new(SequenceOps.Reverse(_bases.Span), copy: false);

    /// <summary>
    /// Returns the protein sequence translated from this RNA, applying the
    /// standard genetic code in frame zero. Translation stops at the first
    /// in-frame stop codon; a trailing partial codon ends the translation.
    /// </summary>
    /// <returns>The translated protein sequence.</returns>
    public ProteinSequence Translate() => new(SequenceOps.Translate(_bases.Span), copy: false);

    /// <summary>
    /// Gets a value indicating whether this sequence contains the given RNA
    /// sequence as a contiguous subsequence.
    /// </summary>
    /// <param name="sequence">The pattern to search for.</param>
    /// <returns>True when present.</returns>
    public bool Contains(RnaSequence sequence) =>
        SequenceOps.IndexOf(_bases.Span, sequence._bases.Span) >= 0;

    /// <summary>
    /// Gets a value indicating whether this sequence contains the given bases
    /// as a contiguous subsequence.
    /// </summary>
    /// <param name="sequence">The pattern to search for; must be a valid RNA string.</param>
    /// <returns>True when present.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains an invalid symbol.</exception>
    public bool Contains(string sequence) => Contains(new RnaSequence(sequence));

    /// <summary>
    /// Gets a value indicating whether this sequence begins with the given RNA
    /// sequence.
    /// </summary>
    /// <param name="sequence">The prefix to compare against.</param>
    /// <returns>True when present at the start.</returns>
    public bool StartsWith(RnaSequence sequence) =>
        SequenceOps.StartsWith(_bases.Span, sequence._bases.Span);

    /// <summary>
    /// Gets a value indicating whether this sequence begins with the given bases.
    /// </summary>
    /// <param name="sequence">The prefix to compare against; must be a valid RNA string.</param>
    /// <returns>True when present at the start.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains an invalid symbol.</exception>
    public bool StartsWith(string sequence) => StartsWith(new RnaSequence(sequence));

    /// <summary>
    /// Gets a value indicating whether this sequence ends with the given RNA
    /// sequence.
    /// </summary>
    /// <param name="sequence">The suffix to compare against.</param>
    /// <returns>True when present at the end.</returns>
    public bool EndsWith(RnaSequence sequence) =>
        SequenceOps.EndsWith(_bases.Span, sequence._bases.Span);

    /// <summary>
    /// Gets a value indicating whether this sequence ends with the given bases.
    /// </summary>
    /// <param name="sequence">The suffix to compare against; must be a valid RNA string.</param>
    /// <returns>True when present at the end.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains an invalid symbol.</exception>
    public bool EndsWith(string sequence) => EndsWith(new RnaSequence(sequence));

    /// <summary>
    /// Determines whether this sequence has the same bases as another, in the
    /// same order.
    /// </summary>
    /// <param name="other">The other sequence.</param>
    /// <returns>True when both are equal by content.</returns>
    public bool Equals(RnaSequence? other) =>
        other is not null && SequenceOps.AreEqual(_bases.Span, other._bases.Span);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is RnaSequence other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => SequenceOps.GetHashCode(_bases.Span);

    /// <summary>Returns the bases as an uppercase string, e.g. <c>"AUGCC"</c>.</summary>
    /// <returns>The sequence as a string.</returns>
    public override string ToString() => SequenceOps.ToString(_bases);

    /// <summary>Determines whether two RNA sequences are equal by content.</summary>
    /// <param name="left">The left sequence.</param>
    /// <param name="right">The right sequence.</param>
    /// <returns>True when both are equal.</returns>
    public static bool operator ==(RnaSequence? left, RnaSequence? right) =>
        ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    /// <summary>Determines whether two RNA sequences differ by content.</summary>
    /// <param name="left">The left sequence.</param>
    /// <param name="right">The right sequence.</param>
    /// <returns>True when both differ.</returns>
    public static bool operator !=(RnaSequence? left, RnaSequence? right) => !(left == right);
}