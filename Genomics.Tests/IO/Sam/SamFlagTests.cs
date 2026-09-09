using Genomics.IO.Sam;
using Xunit;

public class SamFlagTests
{
    [Fact]
    public void SingleBitFlagsMapToTheSpecifiedPredicates()
    {
        foreach (var value in new[] { 0, 1, 4, 8, 16, 32, 64, 128, 256, 512, 1024, 2048 })
        {
            var flag = (SamFlag)value;

            Assert.Equal(value == 1, flag.IsReadPaired());
            Assert.Equal(value == 2, flag.IsProperPair());
            Assert.Equal(value == 4, flag.IsReadUnmapped());
            Assert.Equal(value == 8, flag.IsMateUnmapped());
            Assert.Equal(value == 16, flag.IsReverseStrand());
            Assert.Equal(value == 32, flag.IsMateReverseStrand());
            Assert.Equal(value == 64, flag.IsFirstOfPair());
            Assert.Equal(value == 128, flag.IsSecondOfPair());
            Assert.Equal(value == 256, flag.IsNotPrimary());
            Assert.Equal(value == 512, flag.IsQualityFail());
            Assert.Equal(value == 1024, flag.IsDuplicate());
            Assert.Equal(value == 2048, flag.IsSupplementary());
        }
    }

    [Fact]
    public void ReservedFlagBitsArePreservedNumerically()
    {
        var flag = (SamFlag)0x8000;

        Assert.Equal((ushort)0x8000, (ushort)flag);
    }

    [Fact]
    public void CombinedFlagsSetMultiplePredicates()
    {
        var flag = (SamFlag)99;

        Assert.True(flag.IsReadPaired());
        Assert.True(flag.IsProperPair());
        Assert.True(flag.IsMateReverseStrand());
        Assert.True(flag.IsFirstOfPair());
        Assert.False(flag.IsReadUnmapped());
        Assert.False(flag.IsMateUnmapped());
        Assert.False(flag.IsReverseStrand());
        Assert.False(flag.IsSecondOfPair());
    }

    [Fact]
    public void PairedEndR1HasExpectedPredicates()
    {
        var flag = (SamFlag)99;

        Assert.True(flag.IsReadPaired());
        Assert.False(flag.IsReverseStrand());
    }

    [Fact]
    public void PairedEndR2ReverseHasExpectedPredicates()
    {
        var flag = (SamFlag)147;

        Assert.True(flag.IsReadPaired());
        Assert.True(flag.IsSecondOfPair());
        Assert.True(flag.IsReverseStrand());
    }

    [Fact]
    public void NoneMeansNoPredicates()
    {
        Assert.Equal(0, (ushort)SamFlag.None);
        Assert.False(SamFlag.None.IsReadPaired());
        Assert.False(SamFlag.None.IsSupplementary());
    }

    [Fact]
    public void FlagBitsAreIndependent()
    {
        Assert.Equal(4095, (ushort)(SamFlag.ReadPaired | SamFlag.ProperPair | SamFlag.ReadUnmapped | SamFlag.MateUnmapped | SamFlag.ReverseStrand | SamFlag.MateReverseStrand | SamFlag.FirstOfPair | SamFlag.SecondOfPair | SamFlag.NotPrimary | SamFlag.QualityFail | SamFlag.Duplicate | SamFlag.Supplementary));
    }
}