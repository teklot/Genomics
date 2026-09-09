using System;
using System.Collections.Generic;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// A single <c>##</c> meta-information line as it appears in the file: the key
/// (for example <c>INFO</c>, <c>FORMAT</c>, <c>contig</c>, or an arbitrary
/// custom id) and the raw value text. Lines whose value is not the angle-bracket
/// structured form, and custom meta keys, round-trip unchanged through this type.
/// </summary>
public sealed record VcfMetaLine
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfMetaLine"/> record.
    /// </summary>
    /// <param name="key">The meta key, for example <c>INFO</c>. Must be non-empty and must not contain '='.</param>
    /// <param name="rawValue">The raw value text after <c>##key=</c>.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="key"/> is blank or contains '='.</exception>
    public VcfMetaLine(string key, string rawValue)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new GenomicsValidationException("A VCF meta-information key must not be null or whitespace.", nameof(key));
        }

        if (key.IndexOf('=') >= 0)
        {
            throw new GenomicsValidationException("A VCF meta-information key must not contain '='.", nameof(key));
        }

        Key = key;
        RawValue = rawValue ?? string.Empty;
    }

    /// <summary>Gets the meta key.</summary>
    public string Key { get; }

    /// <summary>Gets the raw value text after <c>##key=</c>.</summary>
    public string RawValue { get; }

    /// <summary>Returns the meta line in file form.</summary>
    /// <returns>An <c>##key=value</c> line.</returns>
    public override string ToString() => $"##{Key}={RawValue}";
}

/// <summary>
/// The typed declaration of an INFO field: the fields and their VCF type and
/// cardinality described by a <c>##INFO</c> line. Unknown INFO fields in records
/// are still preserved, but fields declared here are typed and validated during
/// reading.
/// </summary>
public sealed record VcfInfoMeta
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfInfoMeta"/> record.
    /// </summary>
    /// <param name="id">The field id, for example <c>DP</c>.</param>
    /// <param name="number">The cardinality token: an integer, or <c>A</c>, <c>R</c>, <c>G</c>, <c>.</c> or <c>N</c>.</param>
    /// <param name="type">The field type.</param>
    /// <param name="description">The human-readable description.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> or <paramref name="number"/> is blank.</exception>
    public VcfInfoMeta(string id, string number, VcfValueType type, string description)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("An INFO field id must not be null or whitespace.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(number))
        {
            throw new GenomicsValidationException("An INFO field number must not be null or whitespace.", nameof(number));
        }

        Id = id;
        Number = number;
        Type = type;
        Description = description ?? string.Empty;
    }

    /// <summary>Gets the field id.</summary>
    public string Id { get; }

    /// <summary>Gets the cardinality token: an integer, or <c>A</c>, <c>R</c>, <c>G</c>, <c>.</c> or <c>N</c>.</summary>
    public string Number { get; }

    /// <summary>Gets the declared field type.</summary>
    public VcfValueType Type { get; }

    /// <summary>Gets the human-readable description, or an empty string when absent.</summary>
    public string Description { get; }
}

/// <summary>
/// The typed declaration of a per-sample FORMAT field, as described by a
/// <c>##FORMAT</c> line.
/// </summary>
public sealed record VcfFormatMeta
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfFormatMeta"/> record.
    /// </summary>
    /// <param name="id">The field id, for example <c>DP</c>.</param>
    /// <param name="number">The cardinality token: an integer, or <c>A</c>, <c>R</c>, <c>G</c>, <c>.</c> or <c>N</c>.</param>
    /// <param name="type">The field type.</param>
    /// <param name="description">The human-readable description.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> or <paramref name="number"/> is blank.</exception>
    public VcfFormatMeta(string id, string number, VcfValueType type, string description)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("A FORMAT field id must not be null or whitespace.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(number))
        {
            throw new GenomicsValidationException("A FORMAT field number must not be null or whitespace.", nameof(number));
        }

        Id = id;
        Number = number;
        Type = type;
        Description = description ?? string.Empty;
    }

    /// <summary>Gets the field id.</summary>
    public string Id { get; }

    /// <summary>Gets the cardinality token: an integer, or <c>A</c>, <c>R</c>, <c>G</c>, <c>.</c> or <c>N</c>.</summary>
    public string Number { get; }

    /// <summary>Gets the declared field type.</summary>
    public VcfValueType Type { get; }

    /// <summary>Gets the human-readable description, or an empty string when absent.</summary>
    public string Description { get; }
}

/// <summary>
/// The typed declaration of a FILTER field, as described by a <c>##FILTER</c> line.
/// </summary>
public sealed record VcfFilterMeta
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfFilterMeta"/> record.
    /// </summary>
    /// <param name="id">The filter id, for example <c>LowQual</c>.</param>
    /// <param name="description">The human-readable description.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> is blank.</exception>
    public VcfFilterMeta(string id, string description)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("A FILTER id must not be null or whitespace.", nameof(id));
        }

        Id = id;
        Description = description ?? string.Empty;
    }

    /// <summary>Gets the filter id.</summary>
    public string Id { get; }

    /// <summary>Gets the human-readable description, or an empty string when absent.</summary>
    public string Description { get; }
}

/// <summary>
/// The typed declaration of a reference contig, as described by a
/// <c>##contig</c> line. Additional declared attributes beyond id and length are
/// preserved by the raw <see cref="VcfMetaLine"/> that produced this value.
/// </summary>
public sealed record VcfContigMeta
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfContigMeta"/> record.
    /// </summary>
    /// <param name="id">The contig id, for example <c>chr1</c>.</param>
    /// <param name="length">The contig length in bases, when declared.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="id"/> is blank.</exception>
    public VcfContigMeta(string id, long? length)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new GenomicsValidationException("A contig id must not be null or whitespace.", nameof(id));
        }

        Id = id;
        Length = length;
    }

    /// <summary>Gets the contig id.</summary>
    public string Id { get; }

    /// <summary>Gets the contig length in bases, or null when not declared.</summary>
    public long? Length { get; }
}

/// <summary>
/// Internal structured-meta parser shared by header reading. Not part of the
/// public API.
/// </summary>
internal static class VcfStructuredMetaParser
{
    /// <summary>
    /// Splits the attribute list of an angle-bracket structured meta value into
    /// (name, value) pairs. Values may be double-quoted and then contain commas,
    /// angle brackets and equals signs.
    /// </summary>
    public static List<KeyValuePair<string, string>> ParseAttributes(string value)
    {
        var attributes = new List<KeyValuePair<string, string>>();

        if (value.Length < 2 || value[0] != '<' || value[value.Length - 1] != '>')
        {
            return attributes;
        }

        var body = value.Substring(1, value.Length - 2);
        var parts = SplitTopLevel(body);

        foreach (var part in parts)
        {
            var equals = part.IndexOf('=');
            if (equals <= 0)
            {
                continue;
            }

            var name = part.Substring(0, equals);
            var rawValue = part.Substring(equals + 1);
            attributes.Add(new KeyValuePair<string, string>(name, Unquote(rawValue)));
        }

        return attributes;
    }

    private static List<string> SplitTopLevel(string text)
    {
        var parts = new List<string>();
        var start = 0;
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                parts.Add(text.Substring(start, i - start));
                start = i + 1;
            }
        }

        parts.Add(text.Substring(start));
        return parts;
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
        {
            return value.Substring(1, value.Length - 2);
        }

        return value;
    }

    public static bool TryParseInfoMeta(string value, out VcfInfoMeta? meta)
    {
        var attributes = ParseAttributes(value);
        string? id = null;
        var number = string.Empty;
        var type = VcfValueType.String;
        var hasType = false;
        var description = string.Empty;

        foreach (var pair in attributes)
        {
            switch (pair.Key)
            {
                case "ID":
                    id = pair.Value;
                    break;
                case "Number":
                    number = pair.Value;
                    break;
                case "Type":
                    if (TryParseValueType(pair.Value, out type))
                    {
                        hasType = true;
                    }

                    break;
                case "Description":
                    description = pair.Value;
                    break;
            }
        }

        if (id is null || id.Length == 0 || !hasType || number.Length == 0)
        {
            meta = null;
            return false;
        }

        meta = new VcfInfoMeta(id, number, type, description);
        return true;
    }

    public static bool TryParseFormatMeta(string value, out VcfFormatMeta? meta)
    {
        var attributes = ParseAttributes(value);
        string? id = null;
        var number = string.Empty;
        var type = VcfValueType.String;
        var hasType = false;
        var description = string.Empty;

        foreach (var pair in attributes)
        {
            switch (pair.Key)
            {
                case "ID":
                    id = pair.Value;
                    break;
                case "Number":
                    number = pair.Value;
                    break;
                case "Type":
                    if (TryParseValueType(pair.Value, out type))
                    {
                        hasType = true;
                    }

                    break;
                case "Description":
                    description = pair.Value;
                    break;
            }
        }

        if (id is null || id.Length == 0 || !hasType || number.Length == 0)
        {
            meta = null;
            return false;
        }

        meta = new VcfFormatMeta(id, number, type, description);
        return true;
    }

    public static bool TryParseFilterMeta(string value, out VcfFilterMeta? meta)
    {
        var attributes = ParseAttributes(value);
        string? id = null;
        var description = string.Empty;

        foreach (var pair in attributes)
        {
            switch (pair.Key)
            {
                case "ID":
                    id = pair.Value;
                    break;
                case "Description":
                    description = pair.Value;
                    break;
            }
        }

        if (id is null || id.Length == 0)
        {
            meta = null;
            return false;
        }

        meta = new VcfFilterMeta(id, description);
        return true;
    }

    public static bool TryParseContigMeta(string value, out VcfContigMeta? meta)
    {
        var attributes = ParseAttributes(value);
        string? id = null;
        long? length = null;

        foreach (var pair in attributes)
        {
            switch (pair.Key)
            {
                case "ID":
                    id = pair.Value;
                    break;
                case "length":
                    if (long.TryParse(pair.Value, out var parsedLength))
                    {
                        length = parsedLength;
                    }

                    break;
            }
        }

        if (id is null || id.Length == 0)
        {
            meta = null;
            return false;
        }

        meta = new VcfContigMeta(id, length);
        return true;
    }

    private static bool TryParseValueType(string text, out VcfValueType type)
    {
        switch (text)
        {
            case "Integer":
                type = VcfValueType.Integer;
                return true;
            case "Float":
                type = VcfValueType.Float;
                return true;
            case "Flag":
                type = VcfValueType.Flag;
                return true;
            case "Character":
                type = VcfValueType.Character;
                return true;
            case "String":
                type = VcfValueType.String;
                return true;
            default:
                type = default;
                return false;
        }
    }
}