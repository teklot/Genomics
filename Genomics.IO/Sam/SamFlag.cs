using System;

namespace Genomics.IO.Sam;

/// <summary>
/// The SAM FLAG field as a bit mask of the twelve specification-defined
/// properties. The underlying value is a <see cref="ushort"/>; bits outside the
/// defined set are preserved numerically when parsing so nothing is lost.
/// </summary>
[Flags]
public enum SamFlag : ushort
{
    /// <summary>No flags set.</summary>
    None = 0,

    /// <summary>The read is paired in sequencing.</summary>
    ReadPaired = 1 << 0,

    /// <summary>The read is mapped in a proper pair.</summary>
    ProperPair = 1 << 1,

    /// <summary>The read itself is unmapped.</summary>
    ReadUnmapped = 1 << 2,

    /// <summary>The mate is unmapped.</summary>
    MateUnmapped = 1 << 3,

    /// <summary>The read is on the reverse strand.</summary>
    ReverseStrand = 1 << 4,

    /// <summary>The mate is on the reverse strand.</summary>
    MateReverseStrand = 1 << 5,

    /// <summary>This is the first read of the pair (read 1).</summary>
    FirstOfPair = 1 << 6,

    /// <summary>This is the second read of the pair (read 2).</summary>
    SecondOfPair = 1 << 7,

    /// <summary>The read is not a primary alignment.</summary>
    NotPrimary = 1 << 8,

    /// <summary>The read fails platform or vendor quality checks.</summary>
    QualityFail = 1 << 9,

    /// <summary>The read is a PCR or optical duplicate.</summary>
    Duplicate = 1 << 10,

    /// <summary>The read is a supplementary alignment.</summary>
    Supplementary = 1 << 11,
}

/// <summary>
/// Named predicates over a <see cref="SamFlag"/>, one per defined bit.
/// </summary>
public static class SamFlagExtensions
{
    /// <summary>Gets a value indicating whether the read is paired in sequencing.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the paired bit is set.</returns>
    public static bool IsReadPaired(this SamFlag flag) => (flag & SamFlag.ReadPaired) != 0;

    /// <summary>Gets a value indicating whether the read is mapped in a proper pair.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the proper-pair bit is set.</returns>
    public static bool IsProperPair(this SamFlag flag) => (flag & SamFlag.ProperPair) != 0;

    /// <summary>Gets a value indicating whether the read itself is unmapped.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the unmapped bit is set.</returns>
    public static bool IsReadUnmapped(this SamFlag flag) => (flag & SamFlag.ReadUnmapped) != 0;

    /// <summary>Gets a value indicating whether the mate is unmapped.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the mate-unmapped bit is set.</returns>
    public static bool IsMateUnmapped(this SamFlag flag) => (flag & SamFlag.MateUnmapped) != 0;

    /// <summary>Gets a value indicating whether the read is on the reverse strand.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the reverse-strand bit is set.</returns>
    public static bool IsReverseStrand(this SamFlag flag) => (flag & SamFlag.ReverseStrand) != 0;

    /// <summary>Gets a value indicating whether the mate is on the reverse strand.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the mate-reverse-strand bit is set.</returns>
    public static bool IsMateReverseStrand(this SamFlag flag) => (flag & SamFlag.MateReverseStrand) != 0;

    /// <summary>Gets a value indicating whether the read is the first of its pair.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the first-of-pair bit is set.</returns>
    public static bool IsFirstOfPair(this SamFlag flag) => (flag & SamFlag.FirstOfPair) != 0;

    /// <summary>Gets a value indicating whether the read is the second of its pair.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the second-of-pair bit is set.</returns>
    public static bool IsSecondOfPair(this SamFlag flag) => (flag & SamFlag.SecondOfPair) != 0;

    /// <summary>Gets a value indicating whether the read is not a primary alignment.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the not-primary bit is set.</returns>
    public static bool IsNotPrimary(this SamFlag flag) => (flag & SamFlag.NotPrimary) != 0;

    /// <summary>Gets a value indicating whether the read fails platform or vendor quality checks.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the quality-fail bit is set.</returns>
    public static bool IsQualityFail(this SamFlag flag) => (flag & SamFlag.QualityFail) != 0;

    /// <summary>Gets a value indicating whether the read is a PCR or optical duplicate.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the duplicate bit is set.</returns>
    public static bool IsDuplicate(this SamFlag flag) => (flag & SamFlag.Duplicate) != 0;

    /// <summary>Gets a value indicating whether the read is a supplementary alignment.</summary>
    /// <param name="flag">The flag.</param>
    /// <returns>True when the supplementary bit is set.</returns>
    public static bool IsSupplementary(this SamFlag flag) => (flag & SamFlag.Supplementary) != 0;
}