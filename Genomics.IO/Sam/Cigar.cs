using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// An immutable CIGAR: an ordered, non-empty run of <see cref="CigarOp"/> that
/// describes how a read aligns to a reference. Parses the textual form
/// (for example <c>4M1D8M</c> or <c>5S140M5S</c>) and renders it back
/// canonically.
/// </summary>
public sealed class Cigar : IReadOnlyList<CigarOp>, IEquatable<Cigar>
{
    private readonly CigarOp[] _operations;

    /// <summary>
    /// Initializes a new <see cref="Cigar"/>.
    /// </summary>
    /// <param name="operations">The CIGAR operations, in alignment order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="operations"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="operations"/> contains no operations.</exception>
    public Cigar(IReadOnlyList<CigarOp> operations)
    {
        if (operations is null)
        {
            throw new ArgumentNullException(nameof(operations));
        }

        if (operations.Count == 0)
        {
            throw new GenomicsValidationException("A CIGAR must contain at least one operation.", nameof(operations));
        }

        _operations = new CigarOp[operations.Count];
        for (var i = 0; i < operations.Count; i++)
        {
            _operations[i] = operations[i];
        }
    }

    /// <summary>
    /// Parses a CIGAR string such as <c>150M</c> or <c>7M2I95M</c>.
    /// </summary>
    /// <param name="text">The CIGAR text.</param>
    /// <returns>The parsed CIGAR.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="text"/> is not a valid CIGAR string.</exception>
    public static Cigar Parse(string text)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        if (text.Length == 0)
        {
            throw new GenomicsValidationException("A CIGAR string must not be empty.", nameof(text));
        }

        var operations = new List<CigarOp>();
        var index = 0;
        while (index < text.Length)
        {
            var lengthStart = index;
            while (index < text.Length && char.IsDigit(text[index]))
            {
                index++;
            }

            if (index == lengthStart)
            {
                throw new GenomicsValidationException($"CIGAR '{text}' contains an operation without a length at position {index + 1}.");
            }

            if (index >= text.Length)
            {
                throw new GenomicsValidationException($"CIGAR '{text}' ends with a length without an operation.");
            }

            var operationChar = text[index];
            index++;

            CigarOperation operation;
            switch (operationChar)
            {
                case 'M':
                    operation = CigarOperation.Match;
                    break;
                case 'I':
                    operation = CigarOperation.Insertion;
                    break;
                case 'D':
                    operation = CigarOperation.Deletion;
                    break;
                case 'N':
                    operation = CigarOperation.SkippedRegion;
                    break;
                case 'S':
                    operation = CigarOperation.SoftClip;
                    break;
                case 'H':
                    operation = CigarOperation.HardClip;
                    break;
                case 'P':
                    operation = CigarOperation.Padding;
                    break;
                case '=':
                    operation = CigarOperation.SequenceMatch;
                    break;
                case 'X':
                    operation = CigarOperation.SequenceMismatch;
                    break;
                default:
                    throw new GenomicsValidationException($"CIGAR '{text}' contains the unknown operation '{operationChar}' at position {lengthStart + 1}.");
            }

            var lengthText = text.Substring(lengthStart, index - lengthStart - 1);
            if (!int.TryParse(lengthText, NumberStyles.None, CultureInfo.InvariantCulture, out var length) || length < 1)
            {
                throw new GenomicsValidationException($"CIGAR '{text}' has an invalid operation length '{lengthText}'.");
            }

            operations.Add(new CigarOp(operation, length));
        }

        return new Cigar(operations);
    }

    /// <summary>Gets the number of CIGAR operations.</summary>
    public int Count => _operations.Length;

    /// <summary>Gets the operation at the given index, in alignment order.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The operation at <paramref name="index"/>.</returns>
    public CigarOp this[int index] => _operations[index];

    /// <summary>
    /// Gets the number of reference bases the CIGAR consumes (matches,
    /// deletions, skipped regions, explicit matches and mismatches).
    /// </summary>
    public int ReferenceLength
    {
        get
        {
            var length = 0;
            foreach (var op in _operations)
            {
                if (op.ConsumesReference)
                {
                    length += op.Length;
                }
            }

            return length;
        }
    }

    /// <summary>
    /// Gets the number of read bases the CIGAR consumes (matches, insertions,
    /// soft clips, explicit matches and mismatches).
    /// </summary>
    public int ReadLength
    {
        get
        {
            var length = 0;
            foreach (var op in _operations)
            {
                if (op.ConsumesRead)
                {
                    length += op.Length;
                }
            }

            return length;
        }
    }

    /// <summary>Returns the CIGAR in its textual form, for example <c>150M</c>.</summary>
    /// <returns>The concatenated operation elements.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var op in _operations)
        {
            sb.Append(op.ToString());
        }

        return sb.ToString();
    }

    /// <summary>Returns an enumerator over the operations, in alignment order.</summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<CigarOp> GetEnumerator()
    {
        foreach (var op in _operations)
        {
            yield return op;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Determines whether the two CIGARs hold the same operations.</summary>
    /// <param name="other">The CIGAR to compare with.</param>
    /// <returns>True when both CIGARs share the same operation sequence.</returns>
    public bool Equals(Cigar? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (other is null || other._operations.Length != _operations.Length)
        {
            return false;
        }

        for (var i = 0; i < _operations.Length; i++)
        {
            if (_operations[i] != other._operations[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether the object equals this CIGAR.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="Cigar"/> with the same operations.</returns>
    public override bool Equals(object? obj) => Equals(obj as Cigar);

    /// <summary>Returns a hash code derived from the operations.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            foreach (var op in _operations)
            {
                hash = (hash * 31) + op.GetHashCode();
            }

            return hash;
        }
    }

    /// <summary>Determines whether two <see cref="Cigar"/> objects are equal.</summary>
    /// <param name="left">The first CIGAR.</param>
    /// <param name="right">The second CIGAR.</param>
    /// <returns>True when both CIGARs share the same operations.</returns>
    public static bool operator ==(Cigar? left, Cigar? right) => ReferenceEquals(left, right) || left is not null && left.Equals(right);

    /// <summary>Determines whether two <see cref="Cigar"/> objects differ.</summary>
    /// <param name="left">The first CIGAR.</param>
    /// <param name="right">The second CIGAR.</param>
    /// <returns>True when the CIGARs do not share the same operations.</returns>
    public static bool operator !=(Cigar? left, Cigar? right) => !(left == right);
}