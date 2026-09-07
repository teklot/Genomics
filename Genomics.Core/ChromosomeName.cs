using System;

namespace Genomics;
/// <summary>
/// Helpers for comparing chromosome identifiers in a reference-agnostic way.
/// <para>
/// The optional <c>chr</c> prefix is ignored and comparisons are case-insensitive,
/// so <c>"chr1"</c>, <c>"1"</c> and <c>"CHR1"</c> refer to the same chromosome.
/// </para>
/// </summary>
public static class ChromosomeName
{
    /// <summary>
    /// Normalizes a chromosome identifier by stripping an optional leading <c>chr</c> prefix.
    /// </summary>
    /// <param name="name">The raw chromosome identifier.</param>
    /// <returns>The normalized identifier, or null when <paramref name="name"/> is null.</returns>
    public static string? Normalize(string? name)
    {
        if (name != null && name.Length > 3 && name.IndexOf("chr", StringComparison.OrdinalIgnoreCase) == 0)
        {
            return name.Substring(3);
        }

        return name;
    }

    /// <summary>
    /// Determines whether two chromosome identifiers refer to the same chromosome,
    /// ignoring the optional <c>chr</c> prefix and case.
    /// </summary>
    /// <param name="left">The first identifier.</param>
    /// <param name="right">The second identifier.</param>
    /// <returns>True when the two identifiers match.</returns>
    public static bool Equals(string? left, string? right)
        => string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);
}
