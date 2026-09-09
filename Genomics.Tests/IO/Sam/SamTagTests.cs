using System;
using Genomics;
using Genomics.IO.Sam;
using Xunit;

public class SamTagTests
{
    [Fact]
    public void ParsesCharacterTag()
    {
        var tag = SamTag.Parse("RI:A:f");

        Assert.Equal("RI", tag.Name);
        Assert.Equal(SamTagType.Character, tag.Type);
        Assert.True(tag.Value.IsCharacter);
        Assert.Equal('f', tag.Value.GetCharacter());
    }

    [Fact]
    public void ParsesIntegerTag()
    {
        var tag = SamTag.Parse("NM:i:0");

        Assert.Equal("NM", tag.Name);
        Assert.Equal(SamTagType.Integer, tag.Type);
        Assert.True(tag.Value.IsInteger);
        Assert.Equal(0, tag.Value.GetInteger());
    }

    [Fact]
    public void ParsesNegativeIntegerTag()
    {
        var tag = SamTag.Parse("NM:i:-3");

        Assert.Equal(-3, tag.Value.GetInteger());
    }

    [Fact]
    public void ParsesFloatTag()
    {
        var tag = SamTag.Parse("AS:f:3.5");

        Assert.Equal(SamTagType.Float, tag.Type);
        Assert.True(tag.Value.IsFloat);
        Assert.Equal(3.5f, tag.Value.GetFloat());
    }

    [Fact]
    public void ParsesStringTag()
    {
        var tag = SamTag.Parse("RG:Z:sample1");

        Assert.Equal(SamTagType.String, tag.Type);
        Assert.True(tag.Value.IsString);
        Assert.Equal("sample1", tag.Value.GetString());
    }

    [Fact]
    public void ParsesHexTag()
    {
        var tag = SamTag.Parse("XX:H:0A1B");

        Assert.Equal(SamTagType.Hex, tag.Type);
        Assert.True(tag.Value.IsHex);
        Assert.Equal("0A1B", tag.Value.GetHex());
    }

    [Fact]
    public void ParsesIntegerByteArrayTag()
    {
        var tag = SamTag.Parse("WW:B:i,10,20");

        Assert.Equal(SamTagType.ByteArray, tag.Type);
        Assert.True(tag.Value.IsByteArray);
        var array = tag.Value.GetByteArray();
        Assert.False(array.IsFloat);
        Assert.Equal('i', array.ElementType);
        Assert.Equal(2, array.Count);
        Assert.Equal(new long[] { 10, 20 }, array.Integers);
    }

    [Theory]
    [InlineData("B:c,1,2,-3")]
    [InlineData("B:C,4")]
    [InlineData("B:s,-1,3000")]
    [InlineData("B:S,5,6")]
    [InlineData("B:i,-7,8")]
    public void ParsesIntegerElementTypes(string value)
    {
        var tag = SamTag.Parse("ZZ:B:" + value[2..]);

        Assert.True(tag.Value.IsByteArray);
        Assert.Equal(value[2], tag.Value.GetByteArray().ElementType);
    }

    [Fact]
    public void ParsesFloatByteArrayTag()
    {
        var tag = SamTag.Parse("VV:B:f,1.5,2.5");

        Assert.True(tag.Value.IsByteArray);
        var array = tag.Value.GetByteArray();
        Assert.True(array.IsFloat);
        Assert.Equal('f', array.ElementType);
        Assert.Equal(new float[] { 1.5f, 2.5f }, array.Floats);
    }

    [Fact]
    public void RendersTagsCanonically()
    {
        Assert.Equal("NM:i:0", SamTag.Parse("NM:i:0").ToString());
        Assert.Equal("AS:f:3.5", SamTag.Parse("AS:f:3.5").ToString());
        Assert.Equal("RG:Z:sample1", SamTag.Parse("RG:Z:sample1").ToString());
        Assert.Equal("XX:H:0A1B", SamTag.Parse("XX:H:0A1B").ToString());
        Assert.Equal("ZZ:B:c,1,2,-3", SamTag.Parse("ZZ:B:c,1,2,-3").ToString());
    }

    [Theory]
    [InlineData("NM:i")]
    [InlineData("N:i:0")]
    [InlineData("NM:i:")]
    [InlineData("NM:x:0")]
    [InlineData("NM:i:1.5")]
    [InlineData("NM:i:0 ")]
    [InlineData("")]
    public void RejectsMalformedTags(string text)
    {
        Assert.Throws<GenomicsValidationException>(() => SamTag.Parse(text));
    }

    [Fact]
    public void RejectsInvalidCharacterValue()
    {
        Assert.Throws<GenomicsValidationException>(() => SamTag.Parse("RI:A:NOPE"));
        Assert.Throws<GenomicsValidationException>(() => SamTagValue.Character('\t'));
    }

    [Fact]
    public void RejectsOddHexDigits()
    {
        Assert.Throws<GenomicsValidationException>(() => SamTag.Parse("XX:H:0A1"));
    }

    [Fact]
    public void RejectsNullTagText()
    {
        Assert.Throws<ArgumentNullException>(() => SamTag.Parse(null!));
    }

    [Fact]
    public void RejectsEmptyByteArray()
    {
        Assert.Throws<GenomicsValidationException>(() => SamTag.Parse("ZZ:B:i,"));
    }

    [Fact]
    public void RejectsInvalidArrayElementType()
    {
        Assert.Throws<GenomicsValidationException>(() => SamTag.Parse("ZZ:B:q,1"));
    }

    [Fact]
    public void TagMustHaveAlphanumericTwoCharacterName()
    {
        Assert.Throws<GenomicsValidationException>(() => new SamTag("N", SamTagType.Integer, SamTagValue.Integer(0)));
        Assert.Throws<GenomicsValidationException>(() => new SamTag("NM-", SamTagType.Integer, SamTagValue.Integer(0)));
        Assert.Throws<GenomicsValidationException>(() => new SamTag("", SamTagType.Integer, SamTagValue.Integer(0)));
    }

    [Fact]
    public void TagValueKindMustMatchType()
    {
        Assert.Throws<GenomicsValidationException>(() => new SamTag("NM", SamTagType.Integer, SamTagValue.String("x")));
    }

    [Fact]
    public void TagsAreEqualByContent()
    {
        var a = SamTag.Parse("NM:i:3");
        var b = SamTag.Parse("NM:i:3");
        var c = SamTag.Parse("NM:i:4");

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void AccessorsThrowForWrongKind()
    {
        var tag = SamTag.Parse("NM:i:0");

        Assert.Throws<InvalidOperationException>(() => tag.Value.GetString());
        Assert.Throws<InvalidOperationException>(() => tag.Value.GetByteArray());
    }
}