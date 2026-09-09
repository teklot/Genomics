using System;
using System.Globalization;
using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// The runtime kinds a parsed <see cref="SamTagValue"/> can take. Matches the
/// SAM <c>TAG:TYPE:VALUE</c> vocabulary one-to-one.
/// </summary>
public enum SamTagValueKind
{
    /// <summary>A single printable character.</summary>
    Character,

    /// <summary>A signed 32-bit integer.</summary>
    Integer,

    /// <summary>A single-precision float.</summary>
    Float,

    /// <summary>A printable string.</summary>
    String,

    /// <summary>A hexadecimal byte array.</summary>
    Hex,

    /// <summary>A typed numeric array.</summary>
    ByteArray,
}

/// <summary>
/// A single typed optional-field value of a SAM record, mirroring the type
/// character of the <c>TAG:TYPE:VALUE</c> field it came from.
/// </summary>
public readonly record struct SamTagValue
{
    private readonly SamTagValueKind _kind;
    private readonly char _character;
    private readonly int _integer;
    private readonly float _float;
    private readonly string _string;
    private readonly SamTagArray? _array;

    private SamTagValue(SamTagValueKind kind, char character, int integer, float floatValue, string text, SamTagArray? array)
    {
        _kind = kind;
        _character = character;
        _integer = integer;
        _float = floatValue;
        _string = text;
        _array = array;
    }

    /// <summary>Creates a <see cref="SamTagValueKind.Character"/> value.</summary>
    /// <param name="value">The character.</param>
    /// <returns>The corresponding value.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="value"/> is a control character.</exception>
    public static SamTagValue Character(char value)
    {
        if (value < ' ' || value == 0x7F)
        {
            throw new GenomicsValidationException("A SAM character tag value must be printable.", nameof(value));
        }

        return new SamTagValue(SamTagValueKind.Character, value, 0, 0, string.Empty, null);
    }

    /// <summary>Creates a <see cref="SamTagValueKind.Integer"/> value.</summary>
    /// <param name="value">The integer.</param>
    /// <returns>The corresponding value.</returns>
    public static SamTagValue Integer(int value) =>
        new(SamTagValueKind.Integer, default, value, 0, string.Empty, null);

    /// <summary>Creates a <see cref="SamTagValueKind.Float"/> value.</summary>
    /// <param name="value">The float.</param>
    /// <returns>The corresponding value.</returns>
    public static SamTagValue Float(float value) =>
        new(SamTagValueKind.Float, default, 0, value, string.Empty, null);

    /// <summary>Creates a <see cref="SamTagValueKind.String"/> value.</summary>
    /// <param name="value">The string.</param>
    /// <returns>The corresponding value.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="value"/> is null.</exception>
    public static SamTagValue String(string value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        return new SamTagValue(SamTagValueKind.String, default, 0, 0, value, null);
    }

    /// <summary>Creates a <see cref="SamTagValueKind.Hex"/> value.</summary>
    /// <param name="value">The hex string, an even number of hex digits.</param>
    /// <returns>The corresponding value.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="value"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="value"/> is not even-length hexadecimal.</exception>
    public static SamTagValue Hex(string value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        if (value.Length % 2 != 0)
        {
            throw new GenomicsValidationException("A SAM hex tag value must have an even number of digits.", nameof(value));
        }

        foreach (var c in value)
        {
            if (!Uri.IsHexDigit(c))
            {
                throw new GenomicsValidationException("A SAM hex tag value may only contain hexadecimal digits.", nameof(value));
            }
        }

        return new SamTagValue(SamTagValueKind.Hex, default, 0, 0, value, null);
    }

    /// <summary>Creates a <see cref="SamTagValueKind.ByteArray"/> value.</summary>
    /// <param name="array">The typed numeric array.</param>
    /// <returns>The corresponding value.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="array"/> is null.</exception>
    public static SamTagValue ByteArray(SamTagArray array)
    {
        if (array is null)
        {
            throw new ArgumentNullException(nameof(array));
        }

        return new SamTagValue(SamTagValueKind.ByteArray, default, 0, 0, string.Empty, array);
    }

    /// <summary>Gets the kind of this value.</summary>
    public SamTagValueKind Kind => _kind;

    /// <summary>Gets a value indicating whether this is a character value.</summary>
    public bool IsCharacter => _kind == SamTagValueKind.Character;

    /// <summary>Gets a value indicating whether this is an integer value.</summary>
    public bool IsInteger => _kind == SamTagValueKind.Integer;

    /// <summary>Gets a value indicating whether this is a float value.</summary>
    public bool IsFloat => _kind == SamTagValueKind.Float;

    /// <summary>Gets a value indicating whether this is a string value.</summary>
    public bool IsString => _kind == SamTagValueKind.String;

    /// <summary>Gets a value indicating whether this is a hex value.</summary>
    public bool IsHex => _kind == SamTagValueKind.Hex;

    /// <summary>Gets a value indicating whether this is a typed numeric array.</summary>
    public bool IsByteArray => _kind == SamTagValueKind.ByteArray;

    /// <summary>Returns the value as a character.</summary>
    /// <returns>The character value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="SamTagValueKind.Character"/>.</exception>
    public char GetCharacter()
    {
        if (_kind != SamTagValueKind.Character)
        {
            throw new InvalidOperationException("The value is not a character.");
        }

        return _character;
    }

    /// <summary>Returns the value as an integer.</summary>
    /// <returns>The integer value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="SamTagValueKind.Integer"/>.</exception>
    public int GetInteger()
    {
        if (_kind != SamTagValueKind.Integer)
        {
            throw new InvalidOperationException("The value is not an integer.");
        }

        return _integer;
    }

    /// <summary>Returns the value as a float.</summary>
    /// <returns>The float value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="SamTagValueKind.Float"/>.</exception>
    public float GetFloat()
    {
        if (_kind != SamTagValueKind.Float)
        {
            throw new InvalidOperationException("The value is not a float.");
        }

        return _float;
    }

    /// <summary>Returns the value as a string.</summary>
    /// <returns>The string value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="SamTagValueKind.String"/>.</exception>
    public string GetString()
    {
        if (_kind != SamTagValueKind.String)
        {
            throw new InvalidOperationException("The value is not a string.");
        }

        return _string;
    }

    /// <summary>Returns the value as a hex string.</summary>
    /// <returns>The hex value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="SamTagValueKind.Hex"/>.</exception>
    public string GetHex()
    {
        if (_kind != SamTagValueKind.Hex)
        {
            throw new InvalidOperationException("The value is not a hex string.");
        }

        return _string;
    }

    /// <summary>Returns the value as a typed numeric array.</summary>
    /// <returns>The array value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="SamTagValueKind.ByteArray"/>.</exception>
    public SamTagArray GetByteArray()
    {
        if (_kind != SamTagValueKind.ByteArray || _array is null)
        {
            throw new InvalidOperationException("The value is not a byte array.");
        }

        return _array;
    }

    /// <summary>Returns the value in its SAM textual form, excluding the <c>TAG:TYPE:</c> prefix.</summary>
    /// <returns>The value text.</returns>
    public override string ToString()
    {
        switch (_kind)
        {
            case SamTagValueKind.Character:
                return _character.ToString();
            case SamTagValueKind.Integer:
                return _integer.ToString(CultureInfo.InvariantCulture);
            case SamTagValueKind.Float:
                return _float.ToString("R", CultureInfo.InvariantCulture);
            case SamTagValueKind.ByteArray:
                return _array!.ToString();
            default:
                return _string;
        }
    }
}