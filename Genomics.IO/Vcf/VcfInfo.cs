using System;
using System.Collections.Generic;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// A single typed field value set: either a missing value (<c>.</c>), or a list
/// of typed <see cref="VcfValue"/> items. Shared by INFO entries and per-sample
/// FORMAT columns.
/// </summary>
public sealed record VcfFieldValue
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfFieldValue"/> record.
    /// </summary>
    /// <param name="isMissing">Whether the value is the missing marker <c>.</c>.</param>
    /// <param name="values">The typed values, in file order. Must be empty when <paramref name="isMissing"/> is true.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="values"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="isMissing"/> is true and <paramref name="values"/> is not empty.</exception>
    public VcfFieldValue(bool isMissing, IReadOnlyList<VcfValue> values)
    {
        if (values is null)
        {
            throw new ArgumentNullException(nameof(values));
        }

        if (isMissing && values.Count != 0)
        {
            throw new GenomicsValidationException("A missing value cannot carry value items.", nameof(values));
        }

        IsMissing = isMissing;
        Values = values;
    }

    /// <summary>Gets a value indicating whether the value is the missing marker <c>.</c>.</summary>
    public bool IsMissing { get; }

    /// <summary>Gets the typed values, in file order.</summary>
    public IReadOnlyList<VcfValue> Values { get; }

    /// <summary>Returns the value in VCF form.</summary>
    /// <returns><c>.</c> when missing, otherwise the comma-joined value list.</returns>
    public override string ToString()
    {
        if (IsMissing)
        {
            return ".";
        }

        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < Values.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }

            sb.Append(Values[i].ToString());
        }

        return sb.ToString();
    }
}

/// <summary>
/// One INFO entry: a key with either no value (a flag) or a typed value set,
/// possibly missing (<c>key=.</c>).
/// </summary>
public sealed record VcfInfoEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VcfInfoEntry"/> record.
    /// </summary>
    /// <param name="key">The INFO key.</param>
    /// <param name="isFlag">Whether this is a flag (present with no value).</param>
    /// <param name="isMissing">Whether the value is the missing marker <c>.</c>.</param>
    /// <param name="values">The typed values, in file order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="key"/> is null, or <paramref name="values"/> is null and the entry is not a flag.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="key"/> is blank, or when <paramref name="isFlag"/> and <paramref name="isMissing"/> are both set, or a flag carries values.</exception>
    public VcfInfoEntry(string key, bool isFlag, bool isMissing, IReadOnlyList<VcfValue>? values)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new GenomicsValidationException("An INFO key must not be null or whitespace.", nameof(key));
        }

        if (isFlag && isMissing)
        {
            throw new GenomicsValidationException("An INFO entry cannot be both a flag and missing.", nameof(isFlag));
        }

        if (isFlag || isMissing)
        {
            if (values is { Count: > 0 })
            {
                throw new GenomicsValidationException("A flag or missing INFO entry cannot carry value items.", nameof(values));
            }

            Values = Array.Empty<VcfValue>();
        }
        else
        {
            if (values is null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            Values = values;
        }

        Key = key;
        IsFlag = isFlag;
        IsMissing = isMissing;
    }

    /// <summary>Gets the INFO key.</summary>
    public string Key { get; }

    /// <summary>Gets a value indicating whether this is a flag present with no value.</summary>
    public bool IsFlag { get; }

    /// <summary>Gets a value indicating whether the value is the missing marker <c>.</c>.</summary>
    public bool IsMissing { get; }

    /// <summary>Gets the typed values, in file order. Empty for flags and missing entries.</summary>
    public IReadOnlyList<VcfValue> Values { get; }

    /// <summary>Returns the entry in VCF form.</summary>
    /// <returns>The bare key for a flag, <c>key=.</c> when missing, otherwise <c>key=v1,v2,…</c>.</returns>
    public override string ToString()
    {
        if (IsFlag)
        {
            return Key;
        }

        if (IsMissing)
        {
            return $"{Key}=.";
        }

        return $"{Key}={string.Join(",", Values)}";
    }
}

/// <summary>
/// The parsed INFO column of a record: an ordered, immutable list of entries.
/// An empty collection corresponds to the missing marker <c>.</c>.
/// </summary>
public sealed record VcfInfo
{
    private static readonly VcfInfo s_empty = new(Array.Empty<VcfInfoEntry>());

    /// <summary>
    /// Initializes a new instance of the <see cref="VcfInfo"/> record.
    /// </summary>
    /// <param name="entries">The INFO entries, in file order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="entries"/> is null.</exception>
    public VcfInfo(IReadOnlyList<VcfInfoEntry> entries)
    {
        if (entries is null)
        {
            throw new ArgumentNullException(nameof(entries));
        }

        Entries = entries;
    }

    /// <summary>Gets the empty INFO column (the <c>.</c> marker).</summary>
    public static VcfInfo Empty => s_empty;

    /// <summary>Gets the INFO entries, in file order.</summary>
    public IReadOnlyList<VcfInfoEntry> Entries { get; }

    /// <summary>Gets a value indicating whether the INFO column is missing (<c>.</c>).</summary>
    public bool IsEmpty => Entries.Count == 0;

    /// <summary>Returns the INFO column in VCF form.</summary>
    /// <returns><c>.</c> when empty, otherwise the entries joined with <c>;</c>.</returns>
    public override string ToString()
    {
        if (Entries.Count == 0)
        {
            return ".";
        }

        return string.Join(";", Entries);
    }
}