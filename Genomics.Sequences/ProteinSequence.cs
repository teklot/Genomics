using System;

namespace Genomics.Sequences;

/// <summary>
/// An immutable protein sequence over the 20 standard amino acids. Instances
/// wrap a <see cref="ReadOnlyMemory{T}"/> of <see cref="Nucleotide"/> values
/// whose symbols are the single-letter amino acid codes; slicing produces a
/// zero-copy view and value equality is content-based.
/// </summary>
public sealed class ProteinSequence : IEquatable<ProteinSequence>
{
    private readonly ReadOnlyMemory<Nucleotide> _residues;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProteinSequence"/> class
    /// from a string of amino acid letters. The empty string is valid; letters
    /// are case-insensitive.
    /// </summary>
    /// <param name="sequence">The protein sequence.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a non-amino-acid letter.</exception>
    public ProteinSequence(string sequence)
    {
        if (sequence is null)
        {
            throw new ArgumentNullException(nameof(sequence));
        }

        var residues = new Nucleotide[sequence.Length];
        for (var i = 0; i < sequence.Length; i++)
        {
            residues[i] = Nucleotide.FromSymbol(sequence[i]);
        }

        _residues = residues;
        SequenceOps.Validate(_residues.Span, Nucleotide.IsProteinSymbol, nameof(sequence), "A protein sequence must contain only the 20 standard amino acid letters (case-insensitive).");
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ProteinSequence"/> class
    /// from a memory region of residues, copying it into a private buffer.
    /// </summary>
    /// <param name="sequence">The residue values; each must be a standard amino acid letter.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a non-amino-acid letter.</exception>
    public ProteinSequence(ReadOnlyMemory<Nucleotide> sequence)
        : this(sequence, copy: true)
    {
    }

    internal ProteinSequence(ReadOnlyMemory<Nucleotide> sequence, bool copy)
    {
        _residues = copy ? sequence.ToArray() : sequence;
        SequenceOps.Validate(_residues.Span, Nucleotide.IsProteinSymbol, nameof(sequence), "A protein sequence must contain only the 20 standard amino acid letters (case-insensitive).");
    }

    /// <summary>Gets the number of residues in the sequence.</summary>
    public int Length => _residues.Length;

    /// <summary>
    /// Gets the residue at the given index.
    /// </summary>
    /// <param name="index">The zero-based residue index.</param>
    /// <returns>The nucleotide carrying the amino acid letter at that index.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="index"/> is outside the sequence.</exception>
    public Nucleotide this[int index] => _residues.Span[index];

    /// <summary>Gets the sequence as a read-only span of residues.</summary>
    public ReadOnlySpan<Nucleotide> Span => _residues.Span;

    /// <summary>
    /// Returns a zero-copy view of the sequence starting at the given index.
    /// </summary>
    /// <param name="start">The zero-based starting index.</param>
    /// <returns>The suffix of the sequence.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="start"/> is outside the sequence.</exception>
    public ProteinSequence Slice(int start) => new(_residues.Slice(start), copy: false);

    /// <summary>
    /// Returns a zero-copy view of the given residue range.
    /// </summary>
    /// <param name="start">The zero-based starting index.</param>
    /// <param name="length">The number of residues to include.</param>
    /// <returns>The sub-sequence.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When the range is outside the sequence.</exception>
    public ProteinSequence Slice(int start, int length) => new(_residues.Slice(start, length), copy: false);

    /// <summary>
    /// Returns a new sequence with the residues in reverse order.
    /// </summary>
    /// <returns>The reversed sequence.</returns>
    public ProteinSequence Reverse() => new(SequenceOps.Reverse(_residues.Span), copy: false);

    /// <summary>
    /// Gets a value indicating whether this sequence contains the given protein
    /// sequence as a contiguous subsequence.
    /// </summary>
    /// <param name="sequence">The pattern to search for.</param>
    /// <returns>True when present.</returns>
    public bool Contains(ProteinSequence sequence) =>
        SequenceOps.IndexOf(_residues.Span, sequence._residues.Span) >= 0;

    /// <summary>
    /// Gets a value indicating whether this sequence contains the given letters
    /// as a contiguous subsequence.
    /// </summary>
    /// <param name="sequence">The pattern to search for; must be a valid protein string.</param>
    /// <returns>True when present.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a non-amino-acid letter.</exception>
    public bool Contains(string sequence) => Contains(new ProteinSequence(sequence));

    /// <summary>
    /// Gets a value indicating whether this sequence begins with the given
    /// protein sequence.
    /// </summary>
    /// <param name="sequence">The prefix to compare against.</param>
    /// <returns>True when present at the start.</returns>
    public bool StartsWith(ProteinSequence sequence) =>
        SequenceOps.StartsWith(_residues.Span, sequence._residues.Span);

    /// <summary>
    /// Gets a value indicating whether this sequence begins with the given letters.
    /// </summary>
    /// <param name="sequence">The prefix to compare against; must be a valid protein string.</param>
    /// <returns>True when present at the start.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a non-amino-acid letter.</exception>
    public bool StartsWith(string sequence) => StartsWith(new ProteinSequence(sequence));

    /// <summary>
    /// Gets a value indicating whether this sequence ends with the given
    /// protein sequence.
    /// </summary>
    /// <param name="sequence">The suffix to compare against.</param>
    /// <returns>True when present at the end.</returns>
    public bool EndsWith(ProteinSequence sequence) =>
        SequenceOps.EndsWith(_residues.Span, sequence._residues.Span);

    /// <summary>
    /// Gets a value indicating whether this sequence ends with the given letters.
    /// </summary>
    /// <param name="sequence">The suffix to compare against; must be a valid protein string.</param>
    /// <returns>True when present at the end.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="sequence"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="sequence"/> contains a non-amino-acid letter.</exception>
    public bool EndsWith(string sequence) => EndsWith(new ProteinSequence(sequence));

    /// <summary>
    /// Determines whether this sequence has the same residues as another, in
    /// the same order.
    /// </summary>
    /// <param name="other">The other sequence.</param>
    /// <returns>True when both are equal by content.</returns>
    public bool Equals(ProteinSequence? other) =>
        other is not null && SequenceOps.AreEqual(_residues.Span, other._residues.Span);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is ProteinSequence other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => SequenceOps.GetHashCode(_residues.Span);

    /// <summary>Returns the residues as an uppercase string, e.g. <c>"MAY"</c>.</summary>
    /// <returns>The sequence as a string.</returns>
    public override string ToString() => SequenceOps.ToString(_residues);

    /// <summary>Determines whether two protein sequences are equal by content.</summary>
    /// <param name="left">The left sequence.</param>
    /// <param name="right">The right sequence.</param>
    /// <returns>True when both are equal.</returns>
    public static bool operator ==(ProteinSequence? left, ProteinSequence? right) =>
        ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    /// <summary>Determines whether two protein sequences differ by content.</summary>
    /// <param name="left">The left sequence.</param>
    /// <param name="right">The right sequence.</param>
    /// <returns>True when both differ.</returns>
    public static bool operator !=(ProteinSequence? left, ProteinSequence? right) => !(left == right);
}