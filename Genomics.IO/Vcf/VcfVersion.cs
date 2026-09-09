using System;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// A VCF file-format version parsed from the <c>##fileformat</c> line,
/// for example <c>VCFv4.2</c>. Versions are validated to the
/// <c>VCFv4.N</c> shape used by the VCF v4 specification family.
/// </summary>
public readonly record struct VcfVersion
{
    private readonly int _major;
    private readonly int _minor;

    private VcfVersion(int major, int minor)
    {
        _major = major;
        _minor = minor;
    }

    /// <summary>Gets the major version number (4 for the v4 specification family).</summary>
    public int Major => _major;

    /// <summary>Gets the minor version number.</summary>
    public int Minor => _minor;

    /// <summary>Gets a value indicating whether this is a valid parsed version.</summary>
    public bool IsValid => _major > 0;

    /// <summary>
    /// Creates a version from major and minor numbers.
    /// </summary>
    /// <param name="major">The major version, for example 4.</param>
    /// <param name="minor">The minor version, for example 2.</param>
    /// <returns>The corresponding <see cref="VcfVersion"/>.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="major"/> or <paramref name="minor"/> is not positive.</exception>
    public static VcfVersion Create(int major, int minor)
    {
        if (major <= 0)
        {
            throw new GenomicsValidationException("A VCF file-format major version must be positive.", nameof(major));
        }

        if (minor < 0)
        {
            throw new GenomicsValidationException("A VCF file-format minor version must be non-negative.", nameof(minor));
        }

        return new VcfVersion(major, minor);
    }

    /// <summary>
    /// Parses a <c>##fileformat</c> value into a version.
    /// </summary>
    /// <param name="text">The fileformat value, for example <c>VCFv4.2</c>.</param>
    /// <returns>The parsed version.</returns>
    /// <exception cref="GenomicsValidationException">When <paramref name="text"/> is not of the form <c>VCFvN.N</c>.</exception>
    public static VcfVersion Parse(string text)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        if (!TryParse(text, out var version))
        {
            throw new GenomicsValidationException($"'{text}' is not a valid VCF file-format version; expected the form VCFv4.N.");
        }

        return version;
    }

    /// <summary>
    /// Attempts to parse a <c>VCFv4.N</c> version value.
    /// </summary>
    /// <param name="text">The fileformat value.</param>
    /// <param name="version">The parsed version when successful; the default sentinel otherwise.</param>
    /// <returns>True when <paramref name="text"/> has the form <c>VCFvN.N</c> with positive numbers.</returns>
    public static bool TryParse(string? text, out VcfVersion version)
    {
        version = default;
        if (text is null || text.Length < 3 || !text.StartsWith("VCFv", StringComparison.Ordinal))
        {
            return false;
        }

        var numbers = text.Substring(4);
        var dot = numbers.IndexOf('.');
        if (dot <= 0 || dot == numbers.Length - 1)
        {
            return false;
        }

        if (!int.TryParse(numbers.Substring(0, dot), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var major) ||
            !int.TryParse(numbers.Substring(dot + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var minor))
        {
            return false;
        }

        if (major <= 0 || minor < 0)
        {
            return false;
        }

        version = new VcfVersion(major, minor);
        return true;
    }

    /// <summary>Returns the version in <c>VCFvN.N</c> form.</summary>
    /// <returns>The fileformat value, for example <c>VCFv4.2</c>.</returns>
    public override string ToString() => $"VCFv{_major}.{_minor}";
}