using System;
using System.Collections.Generic;
using System.Globalization;
using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// A <c>B</c>-type SAM optional-field value: a numeric array with a declared
/// element type. The element type is one of <c>c C s S i f</c> (signed/unsigned
/// 8/16/32-bit integers, and single-precision floats).
/// </summary>
public sealed class SamTagArray : IEquatable<SamTagArray>
{
    private readonly char _elementType;
    private readonly IReadOnlyList<long> _integers;
    private readonly IReadOnlyList<float> _floats;

    private SamTagArray(char elementType, IReadOnlyList<long> integers, IReadOnlyList<float> floats)
    {
        _elementType = elementType;
        _integers = integers;
        _floats = floats;
    }

    /// <summary>
    /// Creates an integer-element array.
    /// </summary>
    /// <param name="elementType">One of <c>c C s S i</c>.</param>
    /// <param name="values">The element values.</param>
    /// <returns>The array.</returns>
    /// <exception cref="ArgumentException">When <paramref name="elementType"/> is not an integer element type.</exception>
    /// <exception cref="ArgumentNullException">When <paramref name="values"/> is null.</exception>
    public static SamTagArray OfIntegers(char elementType, IReadOnlyList<long> values)
    {
        if (elementType is not ('c' or 'C' or 's' or 'S' or 'i'))
        {
            throw new ArgumentException($"'{elementType}' is not an integer B array element type.", nameof(elementType));
        }

        if (values is null)
        {
            throw new ArgumentNullException(nameof(values));
        }

        return new SamTagArray(elementType, values, Array.Empty<float>());
    }

    /// <summary>
    /// Creates a float-element array.
    /// </summary>
    /// <param name="values">The element values.</param>
    /// <returns>The array.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="values"/> is null.</exception>
    public static SamTagArray OfFloats(IReadOnlyList<float> values)
    {
        if (values is null)
        {
            throw new ArgumentNullException(nameof(values));
        }

        return new SamTagArray('f', Array.Empty<long>(), values);
    }

    /// <summary>Gets the element type character, one of <c>c C s S i f</c>.</summary>
    public char ElementType => _elementType;

    /// <summary>Gets a value indicating whether the array holds single-precision floats.</summary>
    public bool IsFloat => _elementType == 'f';

    /// <summary>Gets the integer elements in file order; empty for float arrays.</summary>
    public IReadOnlyList<long> Integers => _integers;

    /// <summary>Gets the float elements in file order; empty for integer arrays.</summary>
    public IReadOnlyList<float> Floats => _floats;

    /// <summary>Gets the number of elements.</summary>
    public int Count => IsFloat ? _floats.Count : _integers.Count;

    /// <summary>
    /// Parses the value part of a <c>B</c> field: an element-type character
    /// followed by comma-separated values, for example <c>i,1,2,3</c>.
    /// </summary>
    /// <param name="text">The array text.</param>
    /// <returns>The array.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="text"/> is not a valid B array value.</exception>
    public static SamTagArray Parse(string text)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        if (text.Length < 2 || text[1] != ',')
        {
            throw new GenomicsValidationException($"A B array value must start with an element type and a comma: '{text}'.");
        }

        var elementType = text[0];
        var values = text.Substring(2);
        if (values.Length == 0)
        {
            throw new GenomicsValidationException($"A B array value must contain at least one element: '{text}'.");
        }

        var parts = values.Split(',');
        if (elementType == 'f')
        {
            var floats = new float[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    throw new GenomicsValidationException($"'{parts[i]}' is not a valid float B array element in '{text}'.");
                }

                floats[i] = value;
            }

            return OfFloats(floats);
        }

        if (elementType is not ('c' or 'C' or 's' or 'S' or 'i'))
        {
            throw new GenomicsValidationException($"'{elementType}' is not a valid B array element type in '{text}'.");
        }

        var integers = new long[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!long.TryParse(parts[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
            {
                throw new GenomicsValidationException($"'{parts[i]}' is not a valid integer B array element in '{text}'.");
            }

            integers[i] = value;
        }

        return OfIntegers(elementType, integers);
    }

    /// <summary>Returns the array in <c>TAG:B:</c> value form.</summary>
    /// <returns>The element type followed by a comma and the values.</returns>
    public override string ToString()
    {
        if (IsFloat)
        {
            return $"{_elementType},{string.Join(",", _floats)}";
        }

        return $"{_elementType},{string.Join(",", _integers)}";
    }

    /// <summary>Determines whether the two arrays have the same element type and elements.</summary>
    /// <param name="other">The array to compare with.</param>
    /// <returns>True when both arrays share the same content.</returns>
    public bool Equals(SamTagArray? other)
    {
        if (other is null || _elementType != other._elementType || Count != other.Count)
        {
            return false;
        }

        if (IsFloat)
        {
            for (var i = 0; i < _floats.Count; i++)
            {
                if (!_floats[i].Equals(other._floats[i]))
                {
                    return false;
                }
            }

            return true;
        }

        for (var i = 0; i < _integers.Count; i++)
        {
            if (!_integers[i].Equals(other._integers[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether the object equals this array.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="SamTagArray"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as SamTagArray);

    /// <summary>Returns a hash code derived from the element type and values.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + _elementType;
            if (IsFloat)
            {
                foreach (var value in _floats)
                {
                    hash = (hash * 31) + value.GetHashCode();
                }
            }
            else
            {
                foreach (var value in _integers)
                {
                    hash = (hash * 31) + value.GetHashCode();
                }
            }

            return hash;
        }
    }
}