using System;
using Genomics.IO.Bam;
using Xunit;

public class BamVirtualOffsetTests
{
    [Fact]
    public void ConstructorPacksValue()
    {
        var vo = new BamVirtualOffset(25, 3);
        Assert.Equal(25, vo.BlockStartOffset);
        Assert.Equal(3, vo.IntraBlockOffset);
        Assert.Equal((25UL << 16) | 3, vo.Value);
    }

    [Fact]
    public void FromValueUnpacks()
    {
        var vo = BamVirtualOffset.FromValue((25UL << 16) | 3);
        Assert.Equal(25, vo.BlockStartOffset);
        Assert.Equal(3, vo.IntraBlockOffset);
    }

    [Theory]
    [InlineData(0UL, 0, 0)]
    [InlineData(0xFFFFUL, 0, 0xFFFF)]
    [InlineData(1UL << 32, 0x10000, 0)]
    public void FromValueEdgeCases(ulong value, long expectedBlock, int expectedIntra)
    {
        var vo = BamVirtualOffset.FromValue(value);
        Assert.Equal(expectedBlock, vo.BlockStartOffset);
        Assert.Equal(expectedIntra, vo.IntraBlockOffset);
        Assert.Equal(value, vo.Value);
    }

    [Fact]
    public void RejectsNegativeBlockStartOffset()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BamVirtualOffset(-1, 0));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0x10000)]
    public void RejectsInvalidIntraBlockOffset(int intraBlockOffset)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BamVirtualOffset(0, intraBlockOffset));
    }
}