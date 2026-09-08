using System;

namespace Genomics.Sequences;

/// <summary>
/// The standard genetic code: the mapping from RNA codons (triplets of
/// A, U, G, C) to amino acids, including the start codon and the three
/// stop codons. Codon inputs are case-insensitive.
/// </summary>
public static class GeneticCode
{
    /// <summary>The RNA start codon that codes for methionine: AUG.</summary>
    public const string StartCodon = "AUG";

    /// <summary>
    /// Gets a value indicating whether the given RNA codon is the start
    /// codon AUG.
    /// </summary>
    /// <param name="a">The first base.</param>
    /// <param name="b">The second base.</param>
    /// <param name="c">The third base.</param>
    /// <returns>True when the codon is AUG.</returns>
    public static bool IsStart(char a, char b, char c) =>
        char.ToUpperInvariant(a) == 'A' && char.ToUpperInvariant(b) == 'U' && char.ToUpperInvariant(c) == 'G';

    /// <summary>
    /// Gets a value indicating whether the given RNA codon is one of the
    /// stop codons: UAA, UAG, or UGA.
    /// </summary>
    /// <param name="a">The first base.</param>
    /// <param name="b">The second base.</param>
    /// <param name="c">The third base.</param>
    /// <returns>True when the codon is a stop codon.</returns>
    public static bool IsStop(char a, char b, char c)
    {
        a = char.ToUpperInvariant(a);
        b = char.ToUpperInvariant(b);
        c = char.ToUpperInvariant(c);

        return (a == 'U' && b == 'A' && (c == 'A' || c == 'G'))
            || (a == 'U' && b == 'G' && c == 'A');
    }

    /// <summary>
    /// Attempts to translate an RNA codon into its amino acid.
    /// </summary>
    /// <param name="a">The first base.</param>
    /// <param name="b">The second base.</param>
    /// <param name="c">The third base.</param>
    /// <param name="aminoAcid">When the method returns true, the amino acid single-letter code.</param>
    /// <returns>True when the codon is a valid sense codon; false for stop codons or invalid codons.</returns>
    public static bool TryTranslate(char a, char b, char c, out char aminoAcid)
    {
        a = char.ToUpperInvariant(a);
        b = char.ToUpperInvariant(b);
        c = char.ToUpperInvariant(c);

        switch (a, b, c)
        {
            case ('U', 'U', 'U'):
            case ('U', 'U', 'C'):
                aminoAcid = 'F';
                return true;
            case ('U', 'U', 'A'):
            case ('U', 'U', 'G'):
            case ('C', 'U', 'U'):
            case ('C', 'U', 'C'):
            case ('C', 'U', 'A'):
            case ('C', 'U', 'G'):
                aminoAcid = 'L';
                return true;
            case ('U', 'C', 'U'):
            case ('U', 'C', 'C'):
            case ('U', 'C', 'A'):
            case ('U', 'C', 'G'):
            case ('A', 'G', 'U'):
            case ('A', 'G', 'C'):
                aminoAcid = 'S';
                return true;
            case ('U', 'A', 'U'):
            case ('U', 'A', 'C'):
                aminoAcid = 'Y';
                return true;
            case ('U', 'A', 'A'):
            case ('U', 'A', 'G'):
            case ('U', 'G', 'A'):
                aminoAcid = default;
                return false;
            case ('U', 'G', 'U'):
            case ('U', 'G', 'C'):
                aminoAcid = 'C';
                return true;
            case ('U', 'G', 'G'):
                aminoAcid = 'W';
                return true;
            case ('C', 'C', 'U'):
            case ('C', 'C', 'C'):
            case ('C', 'C', 'A'):
            case ('C', 'C', 'G'):
                aminoAcid = 'P';
                return true;
            case ('C', 'A', 'U'):
            case ('C', 'A', 'C'):
                aminoAcid = 'H';
                return true;
            case ('C', 'A', 'A'):
            case ('C', 'A', 'G'):
                aminoAcid = 'Q';
                return true;
            case ('C', 'G', 'U'):
            case ('C', 'G', 'C'):
            case ('C', 'G', 'A'):
            case ('C', 'G', 'G'):
            case ('A', 'G', 'A'):
            case ('A', 'G', 'G'):
                aminoAcid = 'R';
                return true;
            case ('A', 'U', 'U'):
            case ('A', 'U', 'C'):
            case ('A', 'U', 'A'):
                aminoAcid = 'I';
                return true;
            case ('A', 'U', 'G'):
                aminoAcid = 'M';
                return true;
            case ('A', 'C', 'U'):
            case ('A', 'C', 'C'):
            case ('A', 'C', 'A'):
            case ('A', 'C', 'G'):
                aminoAcid = 'T';
                return true;
            case ('A', 'A', 'U'):
            case ('A', 'A', 'C'):
                aminoAcid = 'N';
                return true;
            case ('A', 'A', 'A'):
            case ('A', 'A', 'G'):
                aminoAcid = 'K';
                return true;
            case ('G', 'U', 'U'):
            case ('G', 'U', 'C'):
            case ('G', 'U', 'A'):
            case ('G', 'U', 'G'):
                aminoAcid = 'V';
                return true;
            case ('G', 'C', 'U'):
            case ('G', 'C', 'C'):
            case ('G', 'C', 'A'):
            case ('G', 'C', 'G'):
                aminoAcid = 'A';
                return true;
            case ('G', 'A', 'U'):
            case ('G', 'A', 'C'):
                aminoAcid = 'D';
                return true;
            case ('G', 'A', 'A'):
            case ('G', 'A', 'G'):
                aminoAcid = 'E';
                return true;
            case ('G', 'G', 'U'):
            case ('G', 'G', 'C'):
            case ('G', 'G', 'A'):
            case ('G', 'G', 'G'):
                aminoAcid = 'G';
                return true;
            default:
                aminoAcid = default;
                return false;
        }
    }
}