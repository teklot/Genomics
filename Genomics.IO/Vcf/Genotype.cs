using System;
using System.Collections.Generic;
using System.Globalization;
using Genomics;

namespace Genomics.IO.Vcf;

/// <summary>
/// A VCF genotype (the <c>GT</c> FORMAT field): the called alleles as indices
/// into the reference-plus-alternates allele list (0 is the reference), with a
/// phasing separator between them. A missing allele is <c>.</c> and is
/// represented by the index <c>-1</c>.
/// </summary>
public sealed class Genotype : IEquatable<Genotype>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Genotype"/> record.
    /// </summary>
    /// <param name="alleleIndices">The called allele indices; <c>-1</c> marks a missing allele.</param>
    /// <param name="isPhased">Whether the alleles are phased (separated by <c>|</c>).</param>
    /// <exception cref="ArgumentNullException">When <paramref name="alleleIndices"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="alleleIndices"/> is empty, or any index is below <c>-1</c>.</exception>
    public Genotype(IReadOnlyList<int> alleleIndices, bool isPhased)
    {
        if (alleleIndices is null)
        {
            throw new ArgumentNullException(nameof(alleleIndices));
        }

        if (alleleIndices.Count == 0)
        {
            throw new GenomicsValidationException("A genotype must contain at least one allele.", nameof(alleleIndices));
        }

        foreach (var index in alleleIndices)
        {
            if (index < -1)
            {
                throw new GenomicsValidationException("A genotype allele index must be -1 (missing) or non-negative.", nameof(alleleIndices));
            }
        }

        AlleleIndices = alleleIndices;
        IsPhased = isPhased;
    }

    /// <summary>Gets the called allele indices; <c>-1</c> marks a missing allele.</summary>
    public IReadOnlyList<int> AlleleIndices { get; }

    /// <summary>Gets a value indicating whether the alleles are phased.</summary>
    public bool IsPhased { get; }

    /// <summary>Gets a value indicating whether this is a haploid genotype (one allele).</summary>
    public bool IsHaploid => AlleleIndices.Count == 1;

    /// <summary>Gets a value indicating whether this is a diploid genotype (two alleles).</summary>
    public bool IsDiploid => AlleleIndices.Count == 2;

    /// <summary>Gets a value indicating whether every called allele is missing (<c>.</c>).</summary>
    public bool IsMissing
    {
        get
        {
            foreach (var index in AlleleIndices)
            {
                if (index != -1)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// Parses a GT string such as <c>0/1</c>, <c>1|0</c>, <c>0</c> or the
    /// missing forms <c>.</c>, <c>./.</c> and <c>.|.</c> into a genotype.
    /// </summary>
    /// <param name="text">The GT value text.</param>
    /// <returns>The parsed genotype.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    /// <exception cref="GenomicsValidationException">When <paramref name="text"/> is not a valid GT value.</exception>
    public static Genotype Parse(string text)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        char? separator = null;
        var indices = new List<int>();

        foreach (var c in text)
        {
            if (c == '/' || c == '|')
            {
                if (separator is not null && separator.Value != c)
                {
                    throw new GenomicsValidationException($"A GT value cannot mix '{separator.Value}' and '{c}' separators: '{text}'.");
                }

                separator = c;
            }
        }

        var tokens = text.Split(separator ?? '/');
        foreach (var token in tokens)
        {
            if (token == ".")
            {
                indices.Add(-1);
                continue;
            }

            if (!int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index < 0)
            {
                throw new GenomicsValidationException($"'{token}' is not a valid GT allele: '{text}'.");
            }

            indices.Add(index);
        }

        return new Genotype(indices, separator == '|');
    }

    /// <summary>
    /// Determines whether this genotype equals another by content: the same
    /// phasing separator and the same allele index sequence.
    /// </summary>
    /// <param name="other">The other genotype.</param>
    /// <returns>True when the genotypes are content-equal.</returns>
    public bool Equals(Genotype? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (other is null || IsPhased != other.IsPhased || AlleleIndices.Count != other.AlleleIndices.Count)
        {
            return false;
        }

        for (var i = 0; i < AlleleIndices.Count; i++)
        {
            if (!AlleleIndices[i].Equals(other.AlleleIndices[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether this genotype equals another object by content.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>True when <paramref name="obj"/> is a content-equal genotype.</returns>
    public override bool Equals(object? obj) => obj is Genotype other && Equals(other);

    /// <summary>Returns a hash code derived from the phasing separator and the allele indices.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = IsPhased ? 17 : 19;
            foreach (var index in AlleleIndices)
            {
                hash = (hash * 31) + index;
            }

            return hash;
        }
    }

    /// <summary>Determines whether two genotypes are content-equal.</summary>
    /// <param name="left">The left genotype.</param>
    /// <param name="right">The right genotype.</param>
    /// <returns>True when both are null or content-equal.</returns>
    public static bool operator ==(Genotype? left, Genotype? right) =>
        Equals(left, right);

    /// <summary>Determines whether two genotypes differ by content.</summary>
    /// <param name="left">The left genotype.</param>
    /// <param name="right">The right genotype.</param>
    /// <returns>True when not both null and content-equal.</returns>
    public static bool operator !=(Genotype? left, Genotype? right) =>
        !(left == right);

    /// <summary>Returns the genotype in GT form.</summary>
    /// <returns>For example <c>0/1</c> or <c>1|0</c>; missing alleles are <c>.</c>.</returns>
    public override string ToString()
    {
        var separator = IsPhased ? "|" : "/";
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < AlleleIndices.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(separator);
            }

            var index = AlleleIndices[i];
            sb.Append(index == -1 ? "." : index.ToString(CultureInfo.InvariantCulture));
        }

        return sb.ToString();
    }
}