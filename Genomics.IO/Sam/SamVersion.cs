using System;
using System.Globalization;
using Genomics;

namespace Genomics.IO.Sam;

/// <summary>
/// A SAM file-format version parsed from the <c>@HD VN</c> tag, for example
/// <c>1.6</c>.
/// </summary>
public readonly record struct SamVersion
{
    private readonly int _major;
    private readonly int _minor;

    /// <summary>
    /// Initializes a new <see cref="SamVersion"/>.
    /// </summary>
    /// <param name="major">The major version, for example 1.</param>
    /// <param name="minor">The minor version, for example 6.</param>
    /// <exception cref="GenomicsValidationException">When <paramref name="major"/> is below 1 or <paramref name="minor"/> is negative.</exception>
    public SamVersion(int major, int minor)
    {
        if (major < 1)
        {
            throw new GenomicsValidationException("A SAM file-format major version must be positive.", nameof(major));
        }

        if (minor < 0)
        {
            throw new GenomicsValidationException("A SAM file-format minor version must be non-negative.", nameof(minor));
        }

        _major = major;
        _minor = minor;
    }

    /// <summary>Gets the major version, for example 1.</summary>
    public int Major => _major;

    /// <summary>Gets the minor version, for example 6.</summary>
    public int Minor => _minor;

    /// <summary>
    /// Parses a SAM version value such as <c>1.6</c>.
    /// </summary>
    /// <param name="text">The version text.</param>
    /// <returns>The parsed version.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="text"/> is not of the form <c>N.N</c>.</exception>
    public static SamVersion Parse(string text)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        var dot = text.IndexOf('.');
        if (dot <= 0 || dot == text.Length - 1)
        {
            throw new GenomicsValidationException($"'{text}' is not a valid SAM version; expected the form 1.N.");
        }

        var majorText = text.Substring(0, dot);
        var minorText = text.Substring(dot + 1);
        if (!int.TryParse(majorText, NumberStyles.None, CultureInfo.InvariantCulture, out var major)
            || !int.TryParse(minorText, NumberStyles.None, CultureInfo.InvariantCulture, out var minor))
        {
            throw new GenomicsValidationException($"'{text}' is not a valid SAM version; expected the form 1.N.");
        }

        return new SamVersion(major, minor);
    }

    /// <summary>Returns the version in <c>N.N</c> form.</summary>
    /// <returns>The version text, for example <c>1.6</c>.</returns>
    public override string ToString() => $"{_major}.{_minor}";
}