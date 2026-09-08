using System;
using Genomics.Sequencing;

public class ReadPairTests
{
    private static Read Mate(string name) => new(name, "ACGT", "IIII");

    [Fact]
    public void ExposesBothMates()
    {
        var mate1 = Mate("m1");
        var mate2 = Mate("m2");
        var pair = new ReadPair(mate1, mate2);
        Assert.Same(mate1, pair.Mate1);
        Assert.Same(mate2, pair.Mate2);
    }

    [Fact]
    public void ThrowsOnNullMate()
    {
        Assert.Throws<ArgumentNullException>(() => new ReadPair(null!, Mate("m2")));
        Assert.Throws<ArgumentNullException>(() => new ReadPair(Mate("m1"), null!));
    }

    [Fact]
    public void EqualityIsContentAndOrderBased()
    {
        var first = new ReadPair(Mate("m1"), Mate("m2"));
        var second = new ReadPair(Mate("m1"), Mate("m2"));
        var swapped = new ReadPair(Mate("m2"), Mate("m1"));
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, swapped);
    }

    [Fact]
    public void ToStringIsBothFastqRecords()
    {
        var pair = new ReadPair(Mate("m1"), Mate("m2"));
        Assert.Equal("@m1\nACGT\n+\nIIII\n@m2\nACGT\n+\nIIII\n", pair.ToString());
    }
}