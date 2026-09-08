using System;

namespace Genomics.Sequences;

/// <summary>
/// A single nucleotide or amino acid symbol. Backed by the ASCII code of the
/// symbol character (e.g. 'A' = 65), providing a compact, printable, and
/// cache-friendly cell for sequence storage. The representation is not part of
/// the public contract: <see cref="Symbol"/> and the comparison operators are
/// the stable surface, so a future packed (2-bit) encoding can be introduced
/// behind the same API.
/// </summary>
public readonly struct Nucleotide : IEquatable<Nucleotide>
{
    /// <summary>The DNA base adenine.</summary>
    public static Nucleotide A => new((byte)'A');

    /// <summary>The DNA base cytosine.</summary>
    public static Nucleotide C => new((byte)'C');

    /// <summary>The DNA base guanine.</summary>
    public static Nucleotide G => new((byte)'G');

    /// <summary>The DNA base thymine.</summary>
    public static Nucleotide T => new((byte)'T');

    /// <summary>The RNA base uracil.</summary>
    public static Nucleotide U => new((byte)'U');

    /// <summary>The DNA/RNA base not-a-base sentinel.</summary>
    public static Nucleotide N => new((byte)'N');

    /// <summary>
    /// Initializes a new instance of the <see cref="Nucleotide"/> struct from
    /// its uppercase ASCII symbol code.
    /// </summary>
    /// <param name="value">The ASCII code of the symbol. Should be an uppercase DNA, RNA, or protein symbol.</param>
    private Nucleotide(byte value) => Value = value;

    /// <summary>Gets the ASCII code of the symbol.</summary>
    public byte Value { get; }

    /// <summary>Gets the symbol character.</summary>
    public char Symbol => (char)Value;

    /// <summary>
    /// Creates a <see cref="Nucleotide"/> from the given character. The input
    /// is converted to uppercase; lowercase input is accepted.
    /// </summary>
    /// <param name="symbol">The symbol character.</param>
    public static Nucleotide FromSymbol(char symbol) => new((byte)char.ToUpperInvariant(symbol));

    /// <summary>
    /// Gets a value indicating whether the symbol is a valid DNA base:
    /// A, C, G, T (case-insensitive).
    /// </summary>
    /// <param name="symbol">The symbol character to test.</param>
    /// <returns>True when the symbol is a valid DNA base.</returns>
    public static bool IsDnaSymbol(char symbol)
    {
        switch (char.ToUpperInvariant(symbol))
        {
            case 'A':
            case 'C':
            case 'G':
            case 'T':
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the symbol is a valid RNA base:
    /// A, C, G, U (case-insensitive).
    /// </summary>
    /// <param name="symbol">The symbol character to test.</param>
    /// <returns>True when the symbol is a valid RNA base.</returns>
    public static bool IsRnaSymbol(char symbol)
    {
        switch (char.ToUpperInvariant(symbol))
        {
            case 'A':
            case 'C':
            case 'G':
            case 'U':
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the symbol is a valid protein residue:
    /// one of the 20 standard amino acid letters (case-insensitive).
    /// </summary>
    /// <param name="symbol">The symbol character to test.</param>
    /// <returns>True when the symbol is a valid protein residue.</returns>
    public static bool IsProteinSymbol(char symbol)
    {
        switch (char.ToUpperInvariant(symbol))
        {
            case 'A':
            case 'C':
            case 'D':
            case 'E':
            case 'F':
            case 'G':
            case 'H':
            case 'I':
            case 'K':
            case 'L':
            case 'M':
            case 'N':
            case 'P':
            case 'Q':
            case 'R':
            case 'S':
            case 'T':
            case 'V':
            case 'W':
            case 'Y':
                return true;
            default:
                return false;
        }
    }

    /// <inheritdoc />
    public bool Equals(Nucleotide other) => Value == other.Value;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Nucleotide other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => Value.GetHashCode();

    /// <summary>
    /// Returns the symbol as a string of length one.
    /// </summary>
    /// <returns>The uppercase symbol character.</returns>
    public override string ToString() => Symbol.ToString();

    /// <summary>Determines whether two <see cref="Nucleotide"/> values are equal.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns>True when both values share the same symbol.</returns>
    public static bool operator ==(Nucleotide left, Nucleotide right) => left.Equals(right);

    /// <summary>Determines whether two <see cref="Nucleotide"/> values are not equal.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns>True when both values differ in symbol.</returns>
    public static bool operator !=(Nucleotide left, Nucleotide right) => !left.Equals(right);
}