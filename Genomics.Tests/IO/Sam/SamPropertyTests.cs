using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Genomics.IO.Sam;
using Xunit;

public static class SamArbitraries
{
    private static readonly CigarOperation[] Operations =
    {
        CigarOperation.Match,
        CigarOperation.Insertion,
        CigarOperation.Deletion,
        CigarOperation.SkippedRegion,
        CigarOperation.SoftClip,
        CigarOperation.HardClip,
        CigarOperation.Padding,
        CigarOperation.SequenceMatch,
        CigarOperation.SequenceMismatch,
    };

    private static readonly string[] TagSamples =
    {
        "NM:i:0",
        "NM:i:-3",
        "AS:f:3.5",
        "RG:Z:sample1",
        "XX:H:0A1B",
        "ZZ:B:c,1,2,-3",
        "ZZ:B:f,1.5,2.5",
        "RI:A:R",
    };

    public static Arbitrary<Cigar> Cigar()
    {
        var element = Gen.Choose(1, 100)
            .Zip(Gen.Elements(Operations))
            .Select(pair => pair.Item1.ToString(CultureInfo.InvariantCulture) + (char)pair.Item2);
        return Arb.From(Gen.NonEmptyListOf(element).Select(parts => Genomics.IO.Sam.Cigar.Parse(string.Concat(parts))));
    }

    public static Arbitrary<string> TagText() =>
        Arb.From(Gen.Elements(TagSamples));
}

public class SamPropertyTests
{
    [Property(Arbitrary = new[] { typeof(SamArbitraries) })]
    public void Cigar_RoundTripsThroughItsText(Cigar cigar)
    {
        var parsed = Cigar.Parse(cigar.ToString());

        Assert.Equal(cigar, parsed);
    }

    [Property(Arbitrary = new[] { typeof(SamArbitraries) })]
    public void Cigar_LengthsEqualTheSumOfConsumingOperations(Cigar cigar)
    {
        Assert.Equal(cigar.Sum(op => op.ConsumesRead ? op.Length : 0), cigar.ReadLength);
        Assert.Equal(cigar.Sum(op => op.ConsumesReference ? op.Length : 0), cigar.ReferenceLength);
    }

    [Property]
    public void Flag_DefinedBitsAreOrthogonal(ushort value)
    {
        var flag = (SamFlag)value;
        var bits = 0;
        if (flag.IsReadPaired())
        {
            bits |= 1;
        }

        if (flag.IsProperPair())
        {
            bits |= 2;
        }

        if (flag.IsReadUnmapped())
        {
            bits |= 4;
        }

        if (flag.IsMateUnmapped())
        {
            bits |= 8;
        }

        if (flag.IsReverseStrand())
        {
            bits |= 16;
        }

        if (flag.IsMateReverseStrand())
        {
            bits |= 32;
        }

        if (flag.IsFirstOfPair())
        {
            bits |= 64;
        }

        if (flag.IsSecondOfPair())
        {
            bits |= 128;
        }

        if (flag.IsNotPrimary())
        {
            bits |= 256;
        }

        if (flag.IsQualityFail())
        {
            bits |= 512;
        }

        if (flag.IsDuplicate())
        {
            bits |= 1024;
        }

        if (flag.IsSupplementary())
        {
            bits |= 2048;
        }

        var reconstructed = (SamFlag)bits;
        var reserved = (SamFlag)(value & 0xF000);

        Assert.Equal(flag, reconstructed | reserved);
    }

    [Property(Arbitrary = new[] { typeof(SamArbitraries) })]
    public void Tag_RoundTripsThroughItsText(string tag)
    {
        var parsed = SamTag.Parse(tag);

        Assert.Equal(tag, parsed.ToString());
    }
}