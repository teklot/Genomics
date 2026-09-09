using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Genomics;
using Genomics.IO.Sam;
using Genomics.Sequencing;
using Xunit;

public class SamRecordTests
{
    [Fact]
    public async Task ParsesMappedRecord()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);
        var record = records[0];

        Assert.Equal("READ01", record.QName);
        Assert.Equal((SamFlag)99, record.Flag);
        Assert.Equal("chr1", record.RName);
        Assert.Equal(10000, record.Pos);
        Assert.Equal(60, record.MapQ);
        Assert.Equal("10M", record.Cigar?.ToString());
        Assert.Equal("=", record.RNext);
        Assert.Equal(10200, record.PNext);
        Assert.Equal(200, record.TLen);
        Assert.Equal(SamTestData.Sequence10, record.Sequence);
        Assert.Equal(10, record.Quality?.Count);
    }

    [Fact]
    public async Task ParsesDerivedPropertiesOfMappedRecord()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);
        var record = records[0];

        Assert.True(record.IsMapped);
        Assert.False(record.IsReverseStrand);
        Assert.Equal(10, record.ReferenceLength);
        Assert.Equal(10009, record.AlignmentEnd);
        Assert.Equal(10000, record.Region?.OneBasedStart);
        Assert.Equal(10009, record.Region?.OneBasedEndInclusive);
    }

    [Fact]
    public async Task ParsesUnmappedRecord()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);
        var record = records[2];

        Assert.False(record.IsMapped);
        Assert.Equal("*", record.RName);
        Assert.Equal(0, record.Pos);
        Assert.Null(record.Cigar);
        Assert.Null(record.Region);
        Assert.Null(record.AlignmentEnd);
        Assert.Equal(0, record.ReferenceLength);
        Assert.Equal(SamTestData.Sequence10, record.Sequence);
    }

    [Fact]
    public async Task ParsesSecondaryAndSupplementaryFlags()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);

        Assert.True(records[4].Flag.IsNotPrimary());
        Assert.True(records[5].Flag.IsSupplementary());
        Assert.True(records[5].IsReverseStrand);
    }

    [Fact]
    public async Task ComputesClippedRegion()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);
        var record = records[5];

        Assert.Equal("5S5M", record.Cigar?.ToString());
        Assert.Equal(5, record.ReferenceLength);
        Assert.Equal(30000, record.Region?.OneBasedStart);
        Assert.Equal(30004, record.Region?.OneBasedEndInclusive);
    }

    [Fact]
    public async Task ComputesSplicedRegion()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);
        var record = records[6];

        Assert.Equal(30, record.ReferenceLength);
        Assert.Equal(50000, record.Region?.OneBasedStart);
        Assert.Equal(50029, record.Region?.OneBasedEndInclusive);
    }

    [Fact]
    public async Task ParsesAllTagKinds()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);
        var record = records[8];

        Assert.Equal(6, record.Tags.Count);
        Assert.Equal(SamTagValueKind.Integer, record.Tags[0].Value.Kind);
        Assert.Equal(0, record.Tags[0].Value.GetInteger());
        Assert.Equal('R', record.Tags[1].Value.GetCharacter());
        Assert.True(record.Tags[2].Value.IsByteArray);
        Assert.Equal(new long[] { 1, 2, -3 }, record.Tags[2].Value.GetByteArray().Integers);
        Assert.Equal(new long[] { 10, 20 }, record.Tags[3].Value.GetByteArray().Integers);
        Assert.Equal(new float[] { 1.5f, 2.5f }, record.Tags[4].Value.GetByteArray().Floats);
        Assert.Equal("0A1B", record.Tags[5].Value.GetHex());
    }

    [Fact]
    public async Task RendersRecordsCanonically()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);

        Assert.Equal(SamTestData.StandardRecords, string.Concat(records.Select(r => r.ToString())));
    }

    [Fact]
    public async Task ConvertsToRead()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);

        var read = records[0].ToRead();
        Assert.Equal("READ01", read.Name);
        Assert.Equal("ACGTACGTAC", read.Sequence.ToString());
        Assert.Equal(10, read.Quality.Count);
    }

    [Fact]
    public async Task ToReadRejectsMissingSequence()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);

        Assert.Throws<InvalidOperationException>(() => records[7].ToRead());
    }

    [Fact]
    public async Task ConvertsToAlignment()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);

        var alignment = records[0].ToAlignment();
        Assert.Equal("READ01", alignment.Name);
        Assert.Equal("chr1", alignment.ReferenceName);
        Assert.Equal(SamStrand.Forward, alignment.Strand);
        Assert.Equal("10M", alignment.Cigar.ToString());
        Assert.Equal(10000, alignment.Region.OneBasedStart);
        Assert.Equal(10009, alignment.Region.OneBasedEndInclusive);
    }

    [Fact]
    public async Task ToAlignmentUsesReverseStrandFromFlag()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);

        var alignment = records[5].ToAlignment();
        Assert.Equal(SamStrand.Reverse, alignment.Strand);
    }

    [Fact]
    public async Task ToAlignmentRejectsUnmapped()
    {
        var records = await SamTestData.ReadAllAsync(SamTestData.StandardRecords, TestContext.Current.CancellationToken);

        Assert.Throws<InvalidOperationException>(() => records[2].ToAlignment());
    }

    [Fact]
    public async Task RecordsAreEqualByContent()
    {
        var a = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);
        var b = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);

        Assert.Equal(a, b);
        Assert.Equal(a[0].GetHashCode(), b[0].GetHashCode());
    }

    [Fact]
    public async Task RecordsDifferOnTags()
    {
        var a = await SamTestData.ReadAllAsync(SamTestData.StandardSam, TestContext.Current.CancellationToken);
        var bText = SamTestData.StandardSam.Replace("NM:i:0\tRG:Z:sample1", "NM:i:5\tRG:Z:sample1");
        var b = await SamTestData.ReadAllAsync(bText, TestContext.Current.CancellationToken);

        Assert.NotEqual(a[0], b[0]);
    }

    [Fact]
    public void ConstructorRejectsSequenceQualityLengthMismatch()
    {
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(sequence: "ACGT", quality: new("III")));
    }

    [Fact]
    public void ConstructorRejectsCigarSequenceLengthMismatch()
    {
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(sequence: "ACGTACGTAC", quality: new("IIIIIIIIII"), cigar: "10M5I"));
    }

    [Fact]
    public void ConstructorRejectsInvalidCoordinates()
    {
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(pos: -1));
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(mapQ: 256));
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(mapQ: -1));
    }

    [Theory]
    [InlineData("read one")]
    [InlineData("")]
    public void ConstructorRejectsInvalidQName(string qName)
    {
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(qName: qName));
    }

    [Fact]
    public void ConstructorRejectsWhitespaceInRName()
    {
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(rName: "chr 1"));
    }

    [Fact]
    public void ConstructorRejectsInvalidRNext()
    {
        Assert.Throws<GenomicsValidationException>(() => CreateRecord(rNext: "bad name"));
    }

    private static SamRecord CreateRecord(
        string? qName = "READX",
        int pos = 100,
        int mapQ = 60,
        string? cigar = "10M",
        string rName = "chr1",
        string rNext = "*",
        string? sequence = SamTestData.Sequence10,
        QualityScores? quality = null)
    {
        quality ??= new QualityScores(SamTestData.Quality10);
        return new SamRecord(
            qName!,
            SamFlag.None,
            rName,
            pos,
            mapQ,
            cigar is null ? null : Cigar.Parse(cigar),
            rNext,
            0,
            0,
            sequence,
            quality,
            Array.Empty<SamTag>());
    }
}
