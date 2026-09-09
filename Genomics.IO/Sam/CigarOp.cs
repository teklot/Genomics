using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// A single CIGAR element: one operation applied to a run of bases. The length
/// counts the bases the operation spans.
/// </summary>
public readonly record struct CigarOp
{
    private readonly CigarOperation _operation;
    private readonly int _length;

    /// <summary>
    /// Initializes a new <see cref="CigarOp"/>.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="length">The number of bases the operation spans.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="length"/> is below 1.</exception>
    public CigarOp(CigarOperation operation, int length)
    {
        if (length < 1)
        {
            throw new GenomicsValidationException("A CIGAR operation length must be greater than or equal to 1.", nameof(length));
        }

        _operation = operation;
        _length = length;
    }

    /// <summary>Gets the operation.</summary>
    public CigarOperation Operation => _operation;

    /// <summary>Gets the number of bases the operation spans.</summary>
    public int Length => _length;

    /// <summary>Gets a value indicating whether the operation consumes read bases.</summary>
    public bool ConsumesRead =>
        _operation is CigarOperation.Match
            or CigarOperation.Insertion
            or CigarOperation.SoftClip
            or CigarOperation.SequenceMatch
            or CigarOperation.SequenceMismatch;

    /// <summary>Gets a value indicating whether the operation consumes reference bases.</summary>
    public bool ConsumesReference =>
        _operation is CigarOperation.Match
            or CigarOperation.Deletion
            or CigarOperation.SkippedRegion
            or CigarOperation.SequenceMatch
            or CigarOperation.SequenceMismatch;

    /// <summary>Returns the operation in CIGAR form, for example <c>5M</c>.</summary>
    /// <returns>The length followed by the operation code character.</returns>
    public override string ToString() => $"{_length}{(char)_operation}";
}