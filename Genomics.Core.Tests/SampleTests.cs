using Genomics;

public class SampleTests
{
    [Fact]
    public void Constructor_RequiresOnlyId()
    {
        var sample = new Sample("NA12878");
        Assert.Equal("NA12878", sample.Id);
        Assert.Null(sample.Name);
        Assert.Null(sample.Description);
    }

    [Fact]
    public void Constructor_AcceptsOptionalMetadata()
    {
        var sample = new Sample("NA12878", "Daughter", "CEPH trio daughter");
        Assert.Equal("Daughter", sample.Name);
        Assert.Equal("CEPH trio daughter", sample.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ThrowsOnBlankId(string? id) =>
        Assert.Throws<GenomicsValidationException>(() => new Sample(id!));

    [Fact]
    public void IsValid_TrueForValidSample() =>
        Assert.True(new Sample("NA12878").IsValid);

    [Fact]
    public void Equality_ByIdAndMetadata() =>
        Assert.Equal(new Sample("S1", "n1"), new Sample("S1", "n1"));

    [Fact]
    public void Inequality_DifferentId() =>
        Assert.NotEqual(new Sample("S1"), new Sample("S2"));

    [Fact]
    public void ToString_PrefersName()
    {
        Assert.Equal("Daughter", new Sample("NA12878", "Daughter").ToString());
        Assert.Equal("NA12878", new Sample("NA12878").ToString());
    }
}