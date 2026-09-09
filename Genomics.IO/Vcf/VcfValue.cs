using System;

namespace Genomics.IO.Vcf;

/// <summary>
/// The declared VCF field types used in meta-information lines
/// (<c>##INFO</c>, <c>##FORMAT</c>). Matches the VCF specification vocabulary.
/// </summary>
public enum VcfValueType
{
    /// <summary>Integer values.</summary>
    Integer,

    /// <summary>Floating-point values.</summary>
    Float,

    /// <summary>A flag whose presence alone carries meaning; it holds no value.</summary>
    Flag,

    /// <summary>Single-character values.</summary>
    Character,

    /// <summary>Free-form string values.</summary>
    String,
}

/// <summary>
/// The runtime kinds a parsed <see cref="VcfValue"/> can take. Differs from
/// <see cref="VcfValueType"/> because a Flag is represented by membership alone
/// and never becomes a value.
/// </summary>
public enum VcfValueKind
{
    /// <summary>An integer value.</summary>
    Integer,

    /// <summary>A floating-point value.</summary>
    Float,

    /// <summary>A single-character value.</summary>
    Character,

    /// <summary>A string value.</summary>
    String,
}

/// <summary>
/// A single typed VCF field value (one token of an INFO or FORMAT value list).
/// </summary>
public readonly record struct VcfValue
{
    private readonly VcfValueKind _kind;
    private readonly long _integer;
    private readonly double _float;
    private readonly char _character;
    private readonly string _string;

    private VcfValue(VcfValueKind kind, long integer, double floatValue, char character, string text)
    {
        _kind = kind;
        _integer = integer;
        _float = floatValue;
        _character = character;
        _string = text;
    }

    /// <summary>Creates an <see cref="VcfValueKind.Integer"/> value.</summary>
    /// <param name="value">The integer value.</param>
    /// <returns>The corresponding value.</returns>
    public static VcfValue Integer(long value) => new(VcfValueKind.Integer, value, 0, default, string.Empty);

    /// <summary>Creates an <see cref="VcfValueKind.Float"/> value.</summary>
    /// <param name="value">The floating-point value.</param>
    /// <returns>The corresponding value.</returns>
    public static VcfValue Float(double value) => new(VcfValueKind.Float, 0, value, default, string.Empty);

    /// <summary>Creates an <see cref="VcfValueKind.Character"/> value.</summary>
    /// <param name="value">The character value.</param>
    /// <returns>The corresponding value.</returns>
    public static VcfValue Character(char value) => new(VcfValueKind.Character, 0, 0, value, string.Empty);

    /// <summary>Creates an <see cref="VcfValueKind.String"/> value.</summary>
    /// <param name="value">The string value.</param>
    /// <returns>The corresponding value.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="value"/> is null.</exception>
    public static VcfValue String(string value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        return new VcfValue(VcfValueKind.String, 0, 0, default, value);
    }

    /// <summary>Gets the kind of this value.</summary>
    public VcfValueKind Kind => _kind;

    /// <summary>Gets a value indicating whether this is an integer value.</summary>
    public bool IsInteger => _kind == VcfValueKind.Integer;

    /// <summary>Gets a value indicating whether this is a floating-point value.</summary>
    public bool IsFloat => _kind == VcfValueKind.Float;

    /// <summary>Gets a value indicating whether this is a character value.</summary>
    public bool IsCharacter => _kind == VcfValueKind.Character;

    /// <summary>Gets a value indicating whether this is a string value.</summary>
    public bool IsString => _kind == VcfValueKind.String;

    /// <summary>Returns the value as a long integer.</summary>
    /// <returns>The integer value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="VcfValueKind.Integer"/>.</exception>
    public long GetInteger()
    {
        if (_kind != VcfValueKind.Integer)
        {
            throw new InvalidOperationException("The value is not an integer.");
        }

        return _integer;
    }

    /// <summary>Returns the value as a double.</summary>
    /// <returns>The floating-point value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="VcfValueKind.Float"/>.</exception>
    public double GetFloat()
    {
        if (_kind != VcfValueKind.Float)
        {
            throw new InvalidOperationException("The value is not a float.");
        }

        return _float;
    }

    /// <summary>Returns the value as a character.</summary>
    /// <returns>The character value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="VcfValueKind.Character"/>.</exception>
    public char GetCharacter()
    {
        if (_kind != VcfValueKind.Character)
        {
            throw new InvalidOperationException("The value is not a character.");
        }

        return _character;
    }

    /// <summary>Returns the value as a string.</summary>
    /// <returns>The string value.</returns>
    /// <exception cref="InvalidOperationException">When the value is not <see cref="VcfValueKind.String"/>.</exception>
    public string GetString()
    {
        if (_kind != VcfValueKind.String)
        {
            throw new InvalidOperationException("The value is not a string.");
        }

        return _string;
    }

    /// <summary>Attempts to read the value as a long integer.</summary>
    /// <param name="value">The integer value when conversion succeeds.</param>
    /// <returns>True when the value is an integer.</returns>
    public bool TryGetInteger(out long value)
    {
        value = _integer;
        return _kind == VcfValueKind.Integer;
    }

    /// <summary>Attempts to read the value as a double.</summary>
    /// <param name="value">The floating-point value when conversion succeeds.</param>
    /// <returns>True when the value is a float.</returns>
    public bool TryGetFloat(out double value)
    {
        value = _float;
        return _kind == VcfValueKind.Float;
    }

    /// <summary>Attempts to read the value as a character.</summary>
    /// <param name="value">The character value when conversion succeeds.</param>
    /// <returns>True when the value is a character.</returns>
    public bool TryGetCharacter(out char value)
    {
        value = _character;
        return _kind == VcfValueKind.Character;
    }

    /// <summary>Attempts to read the value as a string.</summary>
    /// <param name="value">The string value when conversion succeeds.</param>
    /// <returns>True when the value is a string.</returns>
    public bool TryGetString(out string value)
    {
        value = _string;
        return _kind == VcfValueKind.String;
    }

    /// <summary>Returns the value in its VCF textual form.</summary>
    /// <returns>The value text, without surrounding field separators.</returns>
    public override string ToString()
    {
        switch (_kind)
        {
            case VcfValueKind.Integer:
                return _integer.ToString(System.Globalization.CultureInfo.InvariantCulture);
            case VcfValueKind.Float:
                return _float.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            case VcfValueKind.Character:
                return _character.ToString();
            default:
                return _string;
        }
    }
}