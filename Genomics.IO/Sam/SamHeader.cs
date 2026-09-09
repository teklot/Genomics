using System;
using System.Collections.Generic;
using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// The declared sort order of the records, from the <c>@HD SO</c> tag.
/// </summary>
public enum SamSortOrder
{
    /// <summary>No sort order declared (or the header has no <c>@HD</c> line).</summary>
    Unknown,

    /// <summary>Records are unsorted.</summary>
    Unsorted,

    /// <summary>Records are grouped by query name.</summary>
    QueryName,

    /// <summary>Records are sorted by reference sequence and position.</summary>
    Coordinate,
}

/// <summary>
/// One <c>KEY:value</c> field of a SAM header line, for example <c>SN:chr1</c>
/// on an <c>@SQ</c> line.
/// </summary>
public sealed record SamHeaderField
{
    /// <summary>
    /// Initializes a new <see cref="SamHeaderField"/>.
    /// </summary>
    /// <param name="key">The tag key, for example <c>SN</c>.</param>
    /// <param name="value">The value, for example <c>chr1</c>.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="key"/> or <paramref name="value"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="key"/> is empty or contains whitespace or <c>:</c>.</exception>
    public SamHeaderField(string key, string value)
    {
        if (key is null)
        {
            throw new ArgumentNullException(nameof(key));
        }

        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        if (key.Length == 0)
        {
            throw new GenomicsValidationException("A SAM header field key must not be empty.", nameof(key));
        }

        foreach (var c in key)
        {
            if (char.IsWhiteSpace(c) || c == ':')
            {
                throw new GenomicsValidationException($"A SAM header field key may not contain whitespace or ':' : '{key}'.", nameof(key));
            }
        }

        Key = key;
        Value = value;
    }

    /// <summary>Gets the tag key, for example <c>SN</c>.</summary>
    public string Key { get; }

    /// <summary>Gets the value, for example <c>chr1</c>.</summary>
    public string Value { get; }

    /// <summary>Returns the field in <c>KEY:value</c> form.</summary>
    /// <returns>The field text.</returns>
    public override string ToString() => $"{Key}:{Value}";
}

/// <summary>
/// A reference sequence from an <c>@SQ</c> header line: the sequence name and
/// length, plus any remaining tags.
/// </summary>
public sealed class SamSequence : IEquatable<SamSequence>
{
    /// <summary>
    /// Initializes a new <see cref="SamSequence"/>.
    /// </summary>
    /// <param name="name">The sequence name, from <c>SN</c>.</param>
    /// <param name="length">The sequence length, from <c>LN</c>.</param>
    /// <param name="fields">The remaining tags of the line, in order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="name"/> or <paramref name="fields"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="name"/> is empty or <paramref name="length"/> is negative.</exception>
    public SamSequence(string name, long length, IReadOnlyList<SamHeaderField> fields)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (fields is null)
        {
            throw new ArgumentNullException(nameof(fields));
        }

        if (name.Length == 0)
        {
            throw new GenomicsValidationException("A SAM sequence name must not be empty.", nameof(name));
        }

        if (length < 0)
        {
            throw new GenomicsValidationException("A SAM sequence length must be non-negative.", nameof(length));
        }

        Name = name;
        Length = length;
        Fields = fields;
    }

    /// <summary>Gets the sequence name, for example <c>chr1</c>.</summary>
    public string Name { get; }

    /// <summary>Gets the sequence length in bases.</summary>
    public long Length { get; }

    /// <summary>Gets the remaining tags of the line, in order.</summary>
    public IReadOnlyList<SamHeaderField> Fields { get; }

    /// <summary>Determines whether the two sequences hold the same content.</summary>
    /// <param name="other">The sequence to compare with.</param>
    /// <returns>True when both sequences share the same name, length, and tags.</returns>
    public bool Equals(SamSequence? other) =>
        other is not null
        && Name == other.Name
        && Length == other.Length
        && FieldListsEqual(Fields, other.Fields);

    /// <summary>Determines whether the object equals this sequence.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="SamSequence"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as SamSequence);

    /// <summary>Returns a hash code derived from the sequence content.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + Name.GetHashCode();
            hash = (hash * 31) + Length.GetHashCode();
            foreach (var field in Fields)
            {
                hash = (hash * 31) + field.GetHashCode();
            }

            return hash;
        }
    }

    private static bool FieldListsEqual(IReadOnlyList<SamHeaderField> a, IReadOnlyList<SamHeaderField> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether two <see cref="SamSequence"/> objects are equal.</summary>
    /// <param name="left">The first sequence.</param>
    /// <param name="right">The second sequence.</param>
    /// <returns>True when both sequences hold the same content.</returns>
    public static bool operator ==(SamSequence? left, SamSequence? right) => ReferenceEquals(left, right) || left is not null && left.Equals(right);

    /// <summary>Determines whether two <see cref="SamSequence"/> objects differ.</summary>
    /// <param name="left">The first sequence.</param>
    /// <param name="right">The second sequence.</param>
    /// <returns>True when the sequences do not hold the same content.</returns>
    public static bool operator !=(SamSequence? left, SamSequence? right) => !(left == right);
}

/// <summary>
/// A read group from an <c>@RG</c> header line: the leading tags of the line,
/// with convenience access to the <c>ID</c>.
/// </summary>
public sealed class SamReadGroup : IEquatable<SamReadGroup>
{
    /// <summary>
    /// Initializes a new <see cref="SamReadGroup"/>.
    /// </summary>
    /// <param name="fields">The tags of the line, in order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="fields"/> is null.</exception>
    public SamReadGroup(IReadOnlyList<SamHeaderField> fields)
    {
        if (fields is null)
        {
            throw new ArgumentNullException(nameof(fields));
        }

        Fields = fields;
    }

    /// <summary>Gets the tags of the line, in order.</summary>
    public IReadOnlyList<SamHeaderField> Fields { get; }

    /// <summary>Gets the read group id from the <c>ID</c> tag, or null when absent.</summary>
    public string? Id
    {
        get
        {
            foreach (var tag in Fields)
            {
                if (tag.Key == "ID")
                {
                    return tag.Value;
                }
            }

            return null;
        }
    }

    /// <summary>Determines whether the two read groups hold the same content.</summary>
    /// <param name="other">The read group to compare with.</param>
    /// <returns>True when both read groups share the same tags.</returns>
    public bool Equals(SamReadGroup? other) => other is not null && FieldListsEqual(Fields, other.Fields);

    /// <summary>Determines whether the object equals this read group.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="SamReadGroup"/> with the same tags.</returns>
    public override bool Equals(object? obj) => Equals(obj as SamReadGroup);

    /// <summary>Returns a hash code derived from the tags.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            foreach (var field in Fields)
            {
                hash = (hash * 31) + field.GetHashCode();
            }

            return hash;
        }
    }

    private static bool FieldListsEqual(IReadOnlyList<SamHeaderField> a, IReadOnlyList<SamHeaderField> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether two <see cref="SamReadGroup"/> objects are equal.</summary>
    /// <param name="left">The first read group.</param>
    /// <param name="right">The second read group.</param>
    /// <returns>True when both read groups share the same tags.</returns>
    public static bool operator ==(SamReadGroup? left, SamReadGroup? right) => ReferenceEquals(left, right) || left is not null && left.Equals(right);

    /// <summary>Determines whether two <see cref="SamReadGroup"/> objects differ.</summary>
    /// <param name="left">The first read group.</param>
    /// <param name="right">The second read group.</param>
    /// <returns>True when the read groups do not share the same tags.</returns>
    public static bool operator !=(SamReadGroup? left, SamReadGroup? right) => !(left == right);
}

/// <summary>
/// A program record from a <c>@PG</c> header line: the leading tags of the
/// line, with convenience access to the <c>ID</c>.
/// </summary>
public sealed class SamProgram : IEquatable<SamProgram>
{
    /// <summary>
    /// Initializes a new <see cref="SamProgram"/>.
    /// </summary>
    /// <param name="fields">The tags of the line, in order.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="fields"/> is null.</exception>
    public SamProgram(IReadOnlyList<SamHeaderField> fields)
    {
        if (fields is null)
        {
            throw new ArgumentNullException(nameof(fields));
        }

        Fields = fields;
    }

    /// <summary>Gets the tags of the line, in order.</summary>
    public IReadOnlyList<SamHeaderField> Fields { get; }

    /// <summary>Gets the program id from the <c>ID</c> tag, or null when absent.</summary>
    public string? Id
    {
        get
        {
            foreach (var tag in Fields)
            {
                if (tag.Key == "ID")
                {
                    return tag.Value;
                }
            }

            return null;
        }
    }

    /// <summary>Determines whether the two program records hold the same content.</summary>
    /// <param name="other">The program record to compare with.</param>
    /// <returns>True when both program records share the same tags.</returns>
    public bool Equals(SamProgram? other) => other is not null && FieldListsEqual(Fields, other.Fields);

    /// <summary>Determines whether the object equals this program record.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="SamProgram"/> with the same tags.</returns>
    public override bool Equals(object? obj) => Equals(obj as SamProgram);

    /// <summary>Returns a hash code derived from the tags.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            foreach (var field in Fields)
            {
                hash = (hash * 31) + field.GetHashCode();
            }

            return hash;
        }
    }

    private static bool FieldListsEqual(IReadOnlyList<SamHeaderField> a, IReadOnlyList<SamHeaderField> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether two <see cref="SamProgram"/> objects are equal.</summary>
    /// <param name="left">The first program record.</param>
    /// <param name="right">The second program record.</param>
    /// <returns>True when both program records share the same tags.</returns>
    public static bool operator ==(SamProgram? left, SamProgram? right) => ReferenceEquals(left, right) || left is not null && left.Equals(right);

    /// <summary>Determines whether two <see cref="SamProgram"/> objects differ.</summary>
    /// <param name="left">The first program record.</param>
    /// <param name="right">The second program record.</param>
    /// <returns>True when the program records do not share the same tags.</returns>
    public static bool operator !=(SamProgram? left, SamProgram? right) => !(left == right);
}

/// <summary>
/// A SAM text header: the <c>@HD</c> line (version and sort order), the
/// <c>@SQ</c> sequence dictionary, <c>@RG</c> read groups, <c>@PG</c> program
/// records, <c>@CO</c> comments, and any unrecognized <c>@XX</c> lines kept
/// verbatim. Unknown header kinds are preserved rather than rejected.
/// </summary>
public sealed class SamHeader : IEquatable<SamHeader>
{
    /// <summary>
    /// Initializes a new <see cref="SamHeader"/>.
    /// </summary>
    /// <param name="version">The <c>@HD VN</c> version, or null when absent.</param>
    /// <param name="sortOrder">The <c>@HD SO</c> sort order.</param>
    /// <param name="sequences">The <c>@SQ</c> entries, in file order.</param>
    /// <param name="readGroups">The <c>@RG</c> entries, in file order.</param>
    /// <param name="programs">The <c>@PG</c> entries, in file order.</param>
    /// <param name="comments">The <c>@CO</c> comment texts, in file order.</param>
    /// <param name="customLines">The unrecognized <c>@XX</c> header lines, verbatim, in file order.</param>
    /// <exception cref="ArgumentNullException">When any argument is null.</exception>
    public SamHeader(
        SamVersion? version,
        SamSortOrder sortOrder,
        IReadOnlyList<SamSequence> sequences,
        IReadOnlyList<SamReadGroup> readGroups,
        IReadOnlyList<SamProgram> programs,
        IReadOnlyList<string> comments,
        IReadOnlyList<string> customLines)
    {
        if (sequences is null)
        {
            throw new ArgumentNullException(nameof(sequences));
        }

        if (readGroups is null)
        {
            throw new ArgumentNullException(nameof(readGroups));
        }

        if (programs is null)
        {
            throw new ArgumentNullException(nameof(programs));
        }

        if (comments is null)
        {
            throw new ArgumentNullException(nameof(comments));
        }

        if (customLines is null)
        {
            throw new ArgumentNullException(nameof(customLines));
        }

        Version = version;
        SortOrder = sortOrder;
        Sequences = sequences;
        ReadGroups = readGroups;
        Programs = programs;
        Comments = comments;
        CustomLines = customLines;
    }

    /// <summary>Gets the empty header.</summary>
    public static SamHeader Empty { get; } = new(null, SamSortOrder.Unknown, Array.Empty<SamSequence>(), Array.Empty<SamReadGroup>(), Array.Empty<SamProgram>(), Array.Empty<string>(), Array.Empty<string>());

    /// <summary>Gets the <c>@HD VN</c> version, or null when absent.</summary>
    public SamVersion? Version { get; }

    /// <summary>Gets the <c>@HD SO</c> sort order.</summary>
    public SamSortOrder SortOrder { get; }

    /// <summary>Gets the <c>@SQ</c> entries, in file order.</summary>
    public IReadOnlyList<SamSequence> Sequences { get; }

    /// <summary>Gets the <c>@RG</c> entries, in file order.</summary>
    public IReadOnlyList<SamReadGroup> ReadGroups { get; }

    /// <summary>Gets the <c>@PG</c> entries, in file order.</summary>
    public IReadOnlyList<SamProgram> Programs { get; }

    /// <summary>Gets the <c>@CO</c> comment texts, in file order.</summary>
    public IReadOnlyList<string> Comments { get; }

    /// <summary>Gets the unrecognized <c>@XX</c> header lines, verbatim, in file order.</summary>
    public IReadOnlyList<string> CustomLines { get; }

    /// <summary>
    /// Finds the sequence dictionary entry with the given name.
    /// </summary>
    /// <param name="name">The sequence name to look up.</param>
    /// <returns>The matching entry, or null when absent.</returns>
    public SamSequence? FindSequence(string name)
    {
        foreach (var sequence in Sequences)
        {
            if (sequence.Name == name)
            {
                return sequence;
            }
        }

        return null;
    }

    /// <summary>Returns the header block in canonical SAM form, ending with a newline.</summary>
    /// <returns>The header text.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();

        if (Version is not null || SortOrder != SamSortOrder.Unknown)
        {
            sb.Append("@HD");
            if (Version is not null)
            {
                sb.Append("\tVN:").Append(Version);
            }

            if (SortOrder != SamSortOrder.Unknown)
            {
                sb.Append("\tSO:").Append(SortOrderName(SortOrder));
            }

            sb.Append('\n');
        }

        foreach (var sequence in Sequences)
        {
            sb.Append("@SQ").Append("\tSN:").Append(sequence.Name).Append("\tLN:").Append(sequence.Length);
            foreach (var field in sequence.Fields)
            {
                sb.Append('\t').Append(field);
            }

            sb.Append('\n');
        }

        foreach (var group in ReadGroups)
        {
            sb.Append("@RG");
            foreach (var field in group.Fields)
            {
                sb.Append('\t').Append(field);
            }

            sb.Append('\n');
        }

        foreach (var program in Programs)
        {
            sb.Append("@PG");
            foreach (var field in program.Fields)
            {
                sb.Append('\t').Append(field);
            }

            sb.Append('\n');
        }

        foreach (var comment in Comments)
        {
            sb.Append("@CO").Append('\t').Append(comment).Append('\n');
        }

        foreach (var line in CustomLines)
        {
            sb.Append(line).Append('\n');
        }

        return sb.ToString();
    }

    /// <summary>Determines whether the two headers hold the same content.</summary>
    /// <param name="other">The header to compare with.</param>
    /// <returns>True when both headers share the same lines.</returns>
    public bool Equals(SamHeader? other) =>
        other is not null
        && Version == other.Version
        && SortOrder == other.SortOrder
        && SequenceListsEqual(Sequences, other.Sequences)
        && ReadGroupListsEqual(ReadGroups, other.ReadGroups)
        && ProgramListsEqual(Programs, other.Programs)
        && StringListsEqual(Comments, other.Comments)
        && StringListsEqual(CustomLines, other.CustomLines);

    /// <summary>Determines whether the object equals this header.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when <paramref name="obj"/> is a <see cref="SamHeader"/> with the same content.</returns>
    public override bool Equals(object? obj) => Equals(obj as SamHeader);

    /// <summary>Returns a hash code derived from the header content.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + (Version is null ? 0 : Version.GetHashCode());
            hash = (hash * 31) + (int)SortOrder;
            foreach (var sequence in Sequences)
            {
                hash = (hash * 31) + sequence.GetHashCode();
            }

            return hash;
        }
    }

    private static bool StringListsEqual(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    private static bool SequenceListsEqual(IReadOnlyList<SamSequence> a, IReadOnlyList<SamSequence> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    private static bool ReadGroupListsEqual(IReadOnlyList<SamReadGroup> a, IReadOnlyList<SamReadGroup> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    private static bool ProgramListsEqual(IReadOnlyList<SamProgram> a, IReadOnlyList<SamProgram> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }

        return true;
    }

    private static string SortOrderName(SamSortOrder sortOrder) =>
        sortOrder switch
        {
            SamSortOrder.Unsorted => "unsorted",
            SamSortOrder.QueryName => "queryname",
            SamSortOrder.Coordinate => "coordinate",
            _ => "unknown",
        };
}