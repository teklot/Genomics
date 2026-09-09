using System;
using System.Globalization;
using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// One optional field of a SAM record in <c>TAG:TYPE:VALUE</c> form, for
/// example <c>NM:i:0</c> or <c>RG:Z:sample1</c>. The tag name is exactly two
/// characters, the type is one of the SAM value types, and the value is typed
/// accordingly.
/// </summary>
public sealed class SamTag : IEquatable<SamTag>
{
    /// <summary>
    /// Initializes a new <see cref="SamTag"/>.
    /// </summary>
    /// <param name="name">The two-character tag name.</param>
    /// <param name="type">The value type.</param>
    /// <param name="value">The typed value, of the kind matching <paramref name="type"/>.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="name"/> or <paramref name="value"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When the name is not two alphanumeric characters, or the value kind does not match the type.</exception>
    public SamTag(string name, SamTagType type, SamTagValue value)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (name.Length != 2 || !IsNameChar(name[0]) || !IsNameChar(name[1]))
        {
            throw new GenomicsValidationException($"A SAM tag name must be exactly two alphanumeric characters: '{name}'.", nameof(name));
        }

        var expectedKind = KindFor(type);
        if (value.Kind != expectedKind)
        {
            throw new GenomicsValidationException($"A SAM tag of type {TypeChar(type)} must hold a {expectedKind} value.", nameof(value));
        }

        Name = name;
        Type = type;
        Value = value;
    }

    /// <summary>Gets the two-character tag name.</summary>
    public string Name { get; }

    /// <summary>Gets the value type.</summary>
    public SamTagType Type { get; }

    /// <summary>Gets the typed value.</summary>
    public SamTagValue Value { get; }

    /// <summary>
    /// Parses a <c>TAG:TYPE:VALUE</c> field such as <c>NM:i:0</c> or <c>AS:f:3.5</c>.
    /// </summary>
    /// <param name="text">The tag text.</param>
    /// <returns>The parsed tag.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="text"/> is not a well-formed tag.</exception>
    public static SamTag Parse(string text)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        if (text.Length < 5 || text[2] != ':' || text[4] != ':')
        {
            throw new GenomicsValidationException($"'{text}' is not a well-formed SAM tag; expected TAG:TYPE:VALUE.");
        }

        var name = text.Substring(0, 2);
        var type = text[3];
        var valueText = text.Substring(5);

        switch (type)
        {
            case 'A':
                if (valueText.Length != 1)
                {
                    throw new GenomicsValidationException($"A SAM A-type tag value must be a single character: '{text}'.");
                }

                return new SamTag(name, SamTagType.Character, SamTagValue.Character(valueText[0]));
            case 'i':
                if (!int.TryParse(valueText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
                {
                    throw new GenomicsValidationException($"'{valueText}' is not a valid integer for tag '{text}'.");
                }

                return new SamTag(name, SamTagType.Integer, SamTagValue.Integer(integer));
            case 'f':
                if (!float.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var floatValue))
                {
                    throw new GenomicsValidationException($"'{valueText}' is not a valid float for tag '{text}'.");
                }

                return new SamTag(name, SamTagType.Float, SamTagValue.Float(floatValue));
            case 'Z':
                return new SamTag(name, SamTagType.String, SamTagValue.String(valueText));
            case 'H':
                return new SamTag(name, SamTagType.Hex, SamTagValue.Hex(valueText));
            case 'B':
                return new SamTag(name, SamTagType.ByteArray, SamTagValue.ByteArray(SamTagArray.Parse(valueText)));
            default:
                throw new GenomicsValidationException($"'{type}' is not a valid SAM tag type in '{text}'.");
        }
    }

    /// <summary>Returns the tag in <c>TAG:TYPE:VALUE</c> form.</summary>
    /// <returns>The tag text.</returns>
    public override string ToString() => $"{Name}:{TypeChar(Type)}:{Value}";

    /// <summary>Determines whether the two tags are equal by name, type, and value.</summary>
    /// <param name="other">The tag to compare with.</param>
    /// <returns>True when both tags share the same content.</returns>
    public bool Equals(SamTag? other) =>
        other is not null
        && Name == other.Name
        && Type == other.Type
        && Value == other.Value;

    /// <summary>Determines whether the object equals this tag.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="SamTag"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as SamTag);

    /// <summary>Returns a hash code derived from the name, type, and value.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => (Name, Type, Value).GetHashCode();

    private static bool IsNameChar(char c) =>
        (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');

    private static SamTagValueKind KindFor(SamTagType type) =>
        type switch
        {
            SamTagType.Character => SamTagValueKind.Character,
            SamTagType.Integer => SamTagValueKind.Integer,
            SamTagType.Float => SamTagValueKind.Float,
            SamTagType.String => SamTagValueKind.String,
            SamTagType.Hex => SamTagValueKind.Hex,
            _ => SamTagValueKind.ByteArray,
        };

    private static char TypeChar(SamTagType type) => (char)type;
}